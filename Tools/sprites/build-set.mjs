// Собирает весь набор спрайтов зверя из папки кадров генератора изображений (ровный пурпурный фон) и кладёт его
// в Textures/Things/Pawn/Lumenlisk репозитория. Кадры в папке называются:
//   east.png               — зверь сбоку, головой вправо; нет — боковой спрайт остаётся прежним;
//   north.png, south.png   — зверь сверху, головой вверх / вниз; нет обоих — виды сверху строятся из бокового;
//   skeleton_<ракурс>.png  — скелет в том же ракурсе; нет — иссохший перекрашивается, как заглушка.
// Виды сверху перекрашиваются в палитру бокового спрайта, домашний вид — перекраска дикого, скелет — один на оба
// вида. Затем пересобирается иконка мода, а рядом с кадрами ложится лист спрайтов для просмотра (_sheet.png).
//   node Tools/sprites/build-set.mjs <папка кадров> <корень репозитория>
// Итог: по строке на каждый шаг и set: 12 sprites in <папка>; при ошибке — FAIL build-set и код выхода 1.
import { spawnSync } from "node:child_process";
import { copyFileSync, existsSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const [frames, root] = process.argv.slice(2);
if (!frames || !root)
{
    console.log("usage: node Tools/sprites/build-set.mjs <frames dir> <repository root>");
    process.exit(2);
}

const here = dirname(fileURLToPath(import.meta.url));
const target = join(root, "Textures", "Things", "Pawn", "Lumenlisk");
const FILE = {
    wild: (direction) => `Lumenlisk_3b7817_${direction}.png`,
    domestic: (direction) => `Lumenlisk_Domestic_3b7817_${direction}.png`,
    skeleton: (direction) => `Dessicated_Lumenlisk_3b7817_${direction}.png`,
    "skeleton-domestic": (direction) => `Dessicated_Lumenlisk_Domestic_3b7817_${direction}.png`,
};
const DIRECTIONS = ["east", "north", "south"];
const frame = (name) => join(frames, name);
const has = (name) => existsSync(frame(name));
const sprite = (kind, direction) => join(target, FILE[kind](direction));

// Запускает скрипт набора и печатает его итоговую строку; неудача останавливает сборку.
function run(script, args, cwd)
{
    const result = spawnSync(process.execPath, [join(here, script), ...args], { cwd, encoding: "utf8" });
    if (result.status !== 0)
    {
        console.log(`${result.stdout || ""}${result.stderr || ""}FAIL build-set: ${script}`.trim());
        process.exit(1);
    }
    if (result.stdout.trim()) console.log(result.stdout.trim());
}

const sideFit = (direction) => (direction === "east" ? [] : ["--fit", "height", "--angle", "0"]);

if (has("east.png")) run("prepare-sprite.mjs", [frame("east.png"), sprite("wild", "east"), sprite("wild", "east")]);

if (has("north.png") && has("south.png"))
{
    for (const direction of ["north", "south"])
    {
        run("prepare-sprite.mjs", [frame(`${direction}.png`), sprite("wild", direction), sprite("wild", direction), ...sideFit(direction)]);
        run("recolor-sprite.mjs", [sprite("wild", direction), sprite("wild", direction), "wild", "--like", sprite("wild", "east")]);
    }
}
else if (has("east.png")) run("top-view.mjs", DIRECTIONS.map((direction) => sprite("wild", direction)));

for (const direction of DIRECTIONS)
{
    run("recolor-sprite.mjs", [sprite("wild", direction), sprite("domestic", direction), "domestic"]);
    if (has(`skeleton_${direction}.png`))
    {
        run("prepare-sprite.mjs", [frame(`skeleton_${direction}.png`), sprite("skeleton", direction), sprite("wild", direction), ...sideFit(direction)]);
        copyFileSync(sprite("skeleton", direction), sprite("skeleton-domestic", direction));
    }
    else
    {
        run("recolor-sprite.mjs", [sprite("wild", direction), sprite("skeleton", direction), "dessicated"]);
        run("recolor-sprite.mjs", [sprite("wild", direction), sprite("skeleton-domestic", direction), "domestic-dessicated"]);
    }
}

const generator = spawnSync(process.execPath, [join(here, "..", "generate_textures.mjs")], { cwd: root, stdio: "ignore" });
if (generator.status !== 0)
{
    console.log("FAIL build-set: ../generate_textures.mjs");
    process.exit(1);
}
run("sprite-sheet.mjs", [join(frames, "_sheet.png"), "3", "2", ...["wild", "domestic", "skeleton", "skeleton-domestic"].flatMap((kind) => DIRECTIONS.map((direction) => sprite(kind, direction)))]);
console.log(`set: 12 sprites in ${target}`);
