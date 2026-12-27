// Проверка переводов мода без запуска игры. Запуск: node Tools/check_translations.mjs [корень репозитория]
//  1) Keyed: ключи в C# (LumenliskKeys) и в каждом языке совпадают; подстановки {0}… одинаковые; нет пустых строк;
//     в C# нет сырых строк "Lumenlisk.…" вместо констант; у каждого вызова Translate столько аргументов,
//     сколько требует наибольшая подстановка {n} строки.
//  2) DefInjected — формат 1.1+: имя элемента начинается с defName, без префикса типа дефа
//     (<Lumenlisk.label>, а не <PawnKindDef.Lumenlisk.label>). С префиксом игра ищет деф «PawnKindDef»,
//     перевод не применяет и пишет «Found no … named …» в ошибки языка.
//  3) Деф из Defs существует и лежит в папке своего типа; у каждого label, description и lifeStages.N.label
//     дефа мода есть перевод на каждый язык мода; то же у подписей инструментов — tools.<подпись>.label и
//     .labelNoLocation, включая унаследованные от абстрактного родителя. У дефа-материала (есть <stuffProps>) тот же
//     порядок у stuffProps.stuffAdjective — формы материала в названии вещи из него; в английском дефе строки может не быть
//     (в Core так все кожи) — тогда перевод необязателен, а путь считается существующим.
import { existsSync, readdirSync, readFileSync, statSync } from "node:fs";
import { dirname, join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const ROOT = process.argv[2] ? resolve(process.argv[2]) : join(dirname(fileURLToPath(import.meta.url)), "..");
const ENGLISH = "English";
const STUFF_ADJECTIVE = "stuffProps.stuffAdjective";

let problems = 0;
const fail = (message) => { problems++; console.log(`FAIL ${message}`); };
const read = (file) => readFileSync(file, "utf8");
const rel = (file) => relative(ROOT, file).replaceAll("\\", "/");
const placeholders = (text) => [...new Set(text.match(/\{\d+\}/g) ?? [])].sort().join(" ");

// Все файлы с данным расширением в папке и её подпапках.
function filesWithExt(dir, ext)
{
    if (!existsSync(dir)) { return []; }
    return readdirSync(dir).flatMap((entry) =>
    {
        const full = join(dir, entry);
        return statSync(full).isDirectory() ? filesWithExt(full, ext) : entry.endsWith(ext) ? [full] : [];
    });
}

const xmlFiles = (dir) => filesWithExt(dir, ".xml");

// Теги должны быть сбалансированы.
function checkWellFormed(file)
{
    const stack = [];
    for (const token of read(file).matchAll(/<!--[\s\S]*?-->|<[^>]+>/g))
    {
        const tag = token[0];
        if (tag.startsWith("<?") || tag.startsWith("<!")) { continue; }
        if (tag.startsWith("</"))
        {
            if (stack.pop() !== tag.slice(2, -1)) { fail(`${rel(file)}: несбалансированный тег ${tag}`); return; }
        }
        else if (!tag.endsWith("/>"))
        {
            stack.push(tag.slice(1).replace(/[\s>].*$/s, ""));
        }
    }
    if (stack.length) { fail(`${rel(file)}: незакрытые теги ${stack.join(", ")}`); }
}

// Элементы LanguageData: [имя, текст].
function* entries(file)
{
    for (const match of read(file).matchAll(/<([A-Za-z_][\w.]*)(?:\s[^>]*)?>([^<]*)<\/\1>/g))
    {
        if (match[1] !== "LanguageData") { yield [match[1], match[2]]; }
    }
}

// Подписи инструментов дефа — label и labelNoLocation элементов tools. Путь перевода — tools.<подпись>.<поле>,
// где пробелы подписи заменены подчёркиваниями: игра берёт подпись инструмента за дескриптор элемента списка
// (Tool.PostLoad → untranslatedLabel; в Core — Iguana.tools.left_claw.label).
function readToolStrings(body, indent)
{
    const fields = new Map();
    const list = body.match(new RegExp(`^ {${indent}}<tools>([\\s\\S]*?)^ {${indent}}</tools>`, "m"));
    if (!list) { return fields; }
    const items = list[1].match(new RegExp(`^ {${indent + 2}}<li>([\\s\\S]*?)^ {${indent + 2}}</li>`, "gm")) ?? [];
    for (const item of items)
    {
        const label = item.match(new RegExp(`^ {${indent + 4}}<label>([^<]*)</label>`, "m"))?.[1];
        if (!label) { continue; }
        const handle = label.replaceAll(" ", "_");
        for (const [, field, text] of item.matchAll(new RegExp(`^ {${indent + 4}}<(\\w+)>([^<]*)</\\1>`, "gm")))
        {
            if (field === "label" || field === "labelNoLocation") { fields.set(`tools.${handle}.${field}`, text); }
        }
    }
    return fields;
}

// Материал дефа — блок <stuffProps> и прилагательное материала в нём. Название вещи из материала игра собирает из
// StuffProps.stuffAdjective, его перевод идёт путём stuffProps.stuffAdjective: DefInjectionPackage идёт по полям дефа.
// В английском дефе строки может не быть — тогда перевод необязателен, а путь существует.
function readStuffProps(body, indent)
{
    const block = body.match(new RegExp(`^ {${indent}}<stuffProps(?:\\s[^>]*)?>([\\s\\S]*?)^ {${indent}}</stuffProps>`, "m"));
    return { material: block !== null, adjective: block?.[1].match(new RegExp(`^ {${indent + 2}}<stuffAdjective>([^<]*)</stuffAdjective>`, "m"))?.[1] };
}

// Строки дефов мода: «Тип.defName» -> Map «путь после defName» -> английский текст — и набор «Тип.defName» дефов-материалов.
function readDefStrings()
{
    const strings = new Map();
    // «Тип.defName» дефов-материалов — с <stuffProps> своим или унаследованным от абстрактного родителя.
    const stuffDefs = new Set();
    // Подписи инструментов абстрактных дефов — по Name: их наследуют дефы с ParentName (списки при наследовании XML склеиваются).
    const parentTools = new Map();
    // <stuffProps> абстрактных дефов — по Name: наследуется тем же путём.
    const parentStuffs = new Map();
    // Деф — элемент <XxxDef>, прямой потомок <Defs>. Его потомки стоят на отступ глубже.
    for (const file of xmlFiles(join(ROOT, "Defs")))
    {
        for (const match of read(file).matchAll(/^ *<(\w+Def)\b([^>]*)>([\s\S]*?)^ *<\/\1>/gm))
        {
            const [, type, attributes, body] = match;
            const indent = /^ */.exec(match[0])[0].length + 2;
            const ownTools = readToolStrings(body, indent);
            const ownStuff = readStuffProps(body, indent);
            if (/\bAbstract="True"/.test(attributes))
            {
                const parentName = /\bName="([^"]+)"/.exec(attributes)?.[1];
                if (parentName) { parentTools.set(parentName, ownTools); parentStuffs.set(parentName, ownStuff); }
                continue;
            }
            const child = new RegExp(`^ {${indent}}<(\\w+)>([^<]*)</\\1>`, "gm");
            const name = [...body.matchAll(child)].find((m) => m[1] === "defName")?.[2];
            if (!name) { continue; }
            const fields = new Map();
            for (const [, field, text] of body.matchAll(child))
            {
                if (field === "label" || field === "description") { fields.set(field, text); }
            }
            const parentName = /\bParentName="([^"]+)"/.exec(attributes)?.[1];
            for (const [path, text] of parentTools.get(parentName) ?? [])
            {
                fields.set(path, text);
            }
            for (const [path, text] of ownTools)
            {
                fields.set(path, text);
            }
            const inheritedStuff = parentStuffs.get(parentName);
            const stuffAdjective = ownStuff.adjective ?? inheritedStuff?.adjective;
            if (ownStuff.material || inheritedStuff?.material) { stuffDefs.add(`${type}.${name}`); }
            if (stuffAdjective) { fields.set(STUFF_ADJECTIVE, stuffAdjective); }
            // Подписи стадий — lifeStages.N.label, N — номер <li>; <li> без подписи тоже занимает номер.
            const list = body.match(new RegExp(`^ {${indent}}<lifeStages>([\\s\\S]*?)^ {${indent}}</lifeStages>`, "m"));
            if (list)
            {
                const items = list[1].match(new RegExp(`^ {${indent + 2}}<li>([\\s\\S]*?)^ {${indent + 2}}</li>|^ {${indent + 2}}<li\\s*/>`, "gm")) ?? [];
                items.forEach((item, index) =>
                {
                    const label = item.match(new RegExp(`^ {${indent + 4}}<label>([^<]*)</label>`, "m"));
                    if (label) { fields.set(`lifeStages.${index}.label`, label[1]); }
                });
            }
            strings.set(`${type}.${name}`, fields);
        }
    }
    return { strings, stuffDefs };
}

const { strings: defStrings, stuffDefs } = readDefStrings();

// 1. Keyed.
const keyedInCode = [...read(join(ROOT, "Source", "Lumenlisk", "Translations", "LumenliskKeys.cs")).matchAll(/= "([^"]+)"/g)].map((m) => m[1]);
const english = new Map();
for (const file of xmlFiles(join(ROOT, "Languages", ENGLISH, "Keyed")))
{
    checkWellFormed(file);
    for (const [key, text] of entries(file))
    {
        if (english.has(key)) { fail(`${rel(file)}: повтор ключа ${key}`); }
        english.set(key, text);
    }
}
for (const key of keyedInCode) if (!english.has(key)) fail(`${ENGLISH} Keyed lacks ${key}`);
for (const key of english.keys()) if (!keyedInCode.includes(key)) fail(`${ENGLISH} Keyed has extra ${key} (no constant in LumenliskKeys)`);
for (const file of filesWithExt(join(ROOT, "Source"), ".cs"))
{
    if (file.endsWith("LumenliskKeys.cs")) { continue; }
    for (const match of read(file).matchAll(/"Lumenlisk\.[A-Za-z]+(?:\.[A-Za-z]+)*"/g)) fail(`${rel(file)}: сырой ключ ${match[0]} — использовать константу LumenliskKeys`);
}

// Каждому вызову Translate — столько аргументов, сколько требует наибольшая подстановка строки: иначе игрок
// увидит в тексте «{1}». Аргументы считаются по запятым вне скобок и кавычек.
for (const file of filesWithExt(join(ROOT, "Source"), ".cs"))
{
    if (file.endsWith("LumenliskKeys.cs")) { continue; }
    const code = read(file);
    for (const call of code.matchAll(/LumenliskKeys\.(\w+)\.Translate\(/g))
    {
        const start = call.index + call[0].length;
        let end = start;
        for (let depth = 1; depth > 0 && end < code.length; end++)
        {
            if (code[end] === "(") { depth++; } else if (code[end] === ")") { depth--; }
        }
        const args = code.slice(start, end - 1).trim();
        let count = args ? 1 : 0;
        for (let i = 0, level = 0, quote = null; i < args.length; i++)
        {
            const ch = args[i];
            if (quote) { if (ch === "\\") { i++; } else if (ch === quote) { quote = null; } }
            else if (ch === '"' || ch === "'") { quote = ch; }
            else if (ch === "(" || ch === "[") { level++; }
            else if (ch === ")" || ch === "]") { level--; }
            else if (ch === "," && level === 0) { count++; }
        }
        const text = english.get(`Lumenlisk.${call[1]}`) ?? "";
        const needed = Math.max(-1, ...[...text.matchAll(/\{(\d+)\}/g)].map((m) => Number(m[1]))) + 1;
        // Лишний аргумент безвреден — игра его не показывает; нехватка осталась бы в тексте как «{1}».
        if (count < needed)
        {
            const line = code.slice(0, call.index).split("\n").length;
            fail(`${rel(file)}:${line}: ${call[1]}.Translate передано ${count}, нужно ${needed} (подстановки: ${placeholders(text) || "нет"})`);
        }
    }
}

const languages = readdirSync(join(ROOT, "Languages")).filter((entry) => statSync(join(ROOT, "Languages", entry)).isDirectory());
for (const lang of languages)
{
    const keyed = new Map();
    for (const file of xmlFiles(join(ROOT, "Languages", lang, "Keyed")))
    {
        checkWellFormed(file);
        for (const [key, text] of entries(file))
        {
            if (keyed.has(key)) { fail(`${rel(file)}: повтор ключа ${key}`); }
            keyed.set(key, text);
            if (!text.trim()) fail(`${rel(file)}: пустой перевод ${key}`);
            if (english.has(key) && placeholders(text) !== placeholders(english.get(key)))
            {
                fail(`${rel(file)}: подстановки ${key} отличаются от английского (${placeholders(text)} vs ${placeholders(english.get(key))})`);
            }
        }
    }
    for (const key of english.keys()) if (!keyed.has(key)) fail(`${lang} Keyed lacks ${key}`);
    for (const key of keyed.keys()) if (!english.has(key)) fail(`${lang} Keyed has extra ${key}`);

    // 2 и 3. DefInjected.
    // Строки дефов уже на английском — английскому языку DefInjected не нужен. У другого языка папки нет —
    // значит, не переведено всё; проверки ниже пройдутся с пустым набором переводов.
    if (lang === ENGLISH) { continue; }
    const dir = join(ROOT, "Languages", lang, "DefInjected");
    // Одинаковое имя у дефов разных типов (ThingDef и PawnKindDef Lumenlisk) — это разные ключи.
    const translated = new Set();
    for (const type of existsSync(dir) ? readdirSync(dir) : [])
    {
        const typeDir = join(dir, type);
        if (!statSync(typeDir).isDirectory()) { fail(`${rel(typeDir)}: файл лежит в DefInjected вне папки типа дефа`); continue; }
        for (const file of xmlFiles(typeDir))
        {
            checkWellFormed(file);
            for (const [key, text] of entries(file))
            {
                if (!text.trim()) fail(`${rel(file)}: пустой перевод ${key}`);
                if (key.startsWith(`${type}.`))
                {
                    fail(`${rel(file)}: «${key}» — префикс типа дефа (формат 1.0), игра такой перевод не применяет; нужно «${key.slice(type.length + 1)}»`);
                    continue;
                }
                const defName = key.split(".")[0];
                const elsewhere = [...defStrings.keys()].filter((id) => id.endsWith(`.${defName}`));
                if (!defStrings.has(`${type}.${defName}`))
                {
                    fail(`${rel(file)}: «${key}» — деф ${defName} ${elsewhere.length ? `не типа ${type}, а ${elsewhere.join(", ")}` : "не найден в Defs"}`);
                    continue;
                }
                const path = key.slice(defName.length + 1);
                // stuffProps.stuffAdjective у материала — существующий путь и без строки в английском дефе.
                const knownPath = defStrings.get(`${type}.${defName}`).has(path) || (path === STUFF_ADJECTIVE && stuffDefs.has(`${type}.${defName}`));
                if (!knownPath) fail(`${rel(file)}: «${key}» — у дефа нет строки «${path}»`);
                if (translated.has(`${type}/${key}`)) fail(`${rel(file)}: повтор перевода ${key}`);
                translated.add(`${type}/${key}`);
            }
        }
    }
    if (lang !== ENGLISH)
    {
        for (const [id, fields] of defStrings)
        {
            for (const path of fields.keys())
            {
                if (!translated.has(`${id.split(".")[0]}/${id.split(".").pop()}.${path}`)) fail(`${lang}: не переведено ${id}.${path} («${fields.get(path)}»)`);
            }
        }
    }
}

const defCount = [...defStrings.values()].reduce((sum, fields) => sum + fields.size, 0);
console.log(`languages: ${languages.join(", ")}; keyed keys: ${english.size}; def strings: ${defCount}`);
console.log(problems ? `${problems} problem(s)` : "translations consistent");
process.exit(problems ? 1 : 0);
