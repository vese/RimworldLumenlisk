// Перекрашивает готовый спрайт зверя в другой окрас, сохраняя тени и контур: тон пикселя (его яркость в долях
// яркости тела) задаёт цвет по шкале варианта, голубые прожилки заменяются цветом прожилок варианта.
//   node Tools/sprites/recolor-sprite.mjs <исходный.png> <итог.png> <wild --like <образец.png>|domestic|dessicated|domestic-dessicated>
// wild --like — шкала берётся из спрайта-образца: цвета его тела от теней к брюху, его контур и прожилки. Так кадры
// разных генераторов получают палитру бокового вида. Остальные варианты — окрасы прежней заглушки генератора текстур.
// Итог одной строкой: recolored <файл>: <вариант>, body luminance X; код выхода 0 или 1.
import { writeFileSync } from "node:fs";
import { Canvas, readPng } from "../png.mjs";

// Шкалы — окрасы прежней заглушки генератора текстур (домашний, иссохший, иссохший домашний): светлее к брюху,
// самый тёмный — контур. Тона — в яркости дикого окраса заглушки, в долях яркости тела.
const VARIANTS = {
    domestic: { outline: "#0a1a18", bottom: "#1f5652", body: "#2f7a74", top: "#3f9a96", belly: "#b0e9dc", vein: "#a6fff0" },
    dessicated: { outline: "#2a2a22", bottom: "#6d6d5e", body: "#8f8f7c", top: "#a8a896", belly: "#c2c2ab", vein: "#7d7d6c" },
    "domestic-dessicated": { outline: "#252d28", bottom: "#676f68", body: "#89928a", top: "#a3aaa2", belly: "#bcc6bd", vein: "#747d76" },
};
const TONES = [0, 0.65, 1, 1.31, 1.98];

const files = [];
let like = null;
for (let i = 2; i < process.argv.length; i++)
{
    if (process.argv[i] === "--like") like = process.argv[++i];
    else files.push(process.argv[i]);
}
const [sourceFile, targetFile, variantName] = files;
const variant = VARIANTS[variantName];
if (!sourceFile || !targetFile || (variantName === "wild" ? !like : !variant))
{
    console.log("usage: node Tools/sprites/recolor-sprite.mjs <src.png> <out.png> <wild --like <reference sprite.png>|domestic|dessicated|domestic-dessicated>");
    process.exit(2);
}

const clamp = (value, low, high) => Math.max(low, Math.min(high, value));
const rgb = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16));
const luminance = (color) => 0.2126 * color[0] + 0.7152 * color[1] + 0.0722 * color[2];

// Шкала из спрайта-образца: контур — средний цвет тёмных пикселей, тело — четыре точки по яркости (10, 50, 90 и 98-я
// процентили: тень, тело, спина, брюхо), тона — те же яркости в долях медианы, прожилка — средний цвет голубых пикселей.
function referenceScale(file)
{
    const { data } = readPng(file);
    const body = [], dark = [0, 0, 0], veinSum = [0, 0, 0];
    let darkCount = 0, veinCount = 0;
    for (let i = 0; i < data.length; i += 4)
    {
        if (data[i + 3] < 250) continue;
        const color = [data[i], data[i + 1], data[i + 2]];
        if (Math.min(color[1] - color[0], color[2] - color[0]) > 40)
        {
            for (let c = 0; c < 3; c++) veinSum[c] += color[c];
            veinCount++;
        }
        else if (Math.max(...color) < 70)
        {
            for (let c = 0; c < 3; c++) dark[c] += color[c];
            darkCount++;
        }
        else body.push([luminance(color), ...color]);
    }
    if (body.length < 50) throw new Error(`reference ${file.split(/[\\/]/).pop()} has no body pixels`);
    body.sort((a, b) => a[0] - b[0]);
    const point = (quantile) =>
    {
        const low = Math.max(0, Math.floor((quantile - 0.02) * body.length));
        const high = Math.min(body.length, Math.max(low + 1, Math.ceil((quantile + 0.02) * body.length)));
        const color = [0, 0, 0];
        for (let i = low; i < high; i++)
        {
            for (let c = 0; c < 3; c++) color[c] += body[i][c + 1];
        }
        return [body[Math.min(body.length - 1, Math.floor(quantile * body.length))][0], color.map((value) => value / (high - low))];
    };
    const median = body[body.length >> 1][0];
    const points = [point(0.1), point(0.5), point(0.9), point(0.98)];
    return {
        tones: [0, ...points.map((item) => item[0] / median)],
        colors: [darkCount ? dark.map((value) => value / darkCount) : [0, 0, 0], ...points.map((item) => item[1])],
        vein: veinCount ? veinSum.map((value) => value / veinCount) : null,
    };
}

const scale = variantName === "wild" ? referenceScale(like)
    : { tones: TONES, colors: ["outline", "bottom", "body", "top", "belly"].map((name) => rgb(variant[name])), vein: rgb(variant.vein) };

try
{
    const source = readPng(sourceFile);
    const { width, height, data } = source;

    // Яркость тела — медиана непрозрачных пикселей без контура и прожилок; тон остальных считается от неё.
    const body = [];
    for (let i = 0; i < data.length; i += 4)
    {
        if (data[i + 3] < 250 || Math.max(data[i], data[i + 1], data[i + 2]) < 70) continue;
        if (Math.min(data[i + 1] - data[i], data[i + 2] - data[i]) > 40) continue;
        body.push(luminance([data[i], data[i + 1], data[i + 2]]));
    }
    if (body.length < 50) throw new Error("sprite has no body pixels");
    body.sort((a, b) => a - b);
    const bodyLuminance = body[body.length >> 1];

    const target = new Canvas(width, height);
    for (let i = 0; i < data.length; i += 4)
    {
        target.data[i + 3] = data[i + 3];
        if (data[i + 3] === 0) continue;
        const tone = luminance([data[i], data[i + 1], data[i + 2]]) / bodyLuminance;
        const veinPart = scale.vein ? clamp(Math.min(data[i + 1] - data[i], data[i + 2] - data[i]) / 110, 0, 1) : 0;
        let j = 0;
        while (j < scale.tones.length - 2 && tone > scale.tones[j + 1]) j++;
        const f = clamp((tone - scale.tones[j]) / (scale.tones[j + 1] - scale.tones[j]), 0, 1);
        for (let c = 0; c < 3; c++)
        {
            const color = scale.colors[j][c] + (scale.colors[j + 1][c] - scale.colors[j][c]) * f;
            target.data[i + c] = Math.round(scale.vein ? color + (scale.vein[c] - color) * veinPart : color);
        }
    }
    writeFileSync(targetFile, target.toPNG());
    console.log(`recolored ${targetFile.split(/[\\/]/).pop()}: ${variantName}${like ? ` like ${like.split(/[\\/]/).pop()}` : ""}, body luminance ${(bodyLuminance / 255).toFixed(3)}`);
}
catch (error)
{
    console.log(`FAIL recolor-sprite: ${error.message}`);
    process.exit(1);
}
