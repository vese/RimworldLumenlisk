// Перекрашивает готовый спрайт зверя в другой окрас, сохраняя тени и контур: тон пикселя (его яркость в долях
// яркости тела) задаёт цвет по шкале варианта, голубые прожилки заменяются цветом прожилок варианта.
//   node Tools/sprites/recolor-sprite.mjs <исходный.png> <итог.png> <domestic|dessicated|domestic-dessicated>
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

const [sourceFile, targetFile, variantName] = process.argv.slice(2);
const variant = VARIANTS[variantName];
if (!sourceFile || !targetFile || !variant)
{
    console.log(`usage: node Tools/sprites/recolor-sprite.mjs <src.png> <out.png> <${Object.keys(VARIANTS).join("|")}>`);
    process.exit(2);
}

const clamp = (value, low, high) => Math.max(low, Math.min(high, value));
const rgb = (hex) => [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16));
const luminance = (color) => 0.2126 * color[0] + 0.7152 * color[1] + 0.0722 * color[2];
const ramp = ["outline", "bottom", "body", "top", "belly"].map((name) => rgb(variant[name]));
const vein = rgb(variant.vein);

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
        const veinPart = clamp(Math.min(data[i + 1] - data[i], data[i + 2] - data[i]) / 110, 0, 1);
        let j = 0;
        while (j < TONES.length - 2 && tone > TONES[j + 1]) j++;
        const f = clamp((tone - TONES[j]) / (TONES[j + 1] - TONES[j]), 0, 1);
        for (let c = 0; c < 3; c++)
        {
            const scale = ramp[j][c] + (ramp[j + 1][c] - ramp[j][c]) * f;
            target.data[i + c] = Math.round(scale + (vein[c] - scale) * veinPart);
        }
    }
    writeFileSync(targetFile, target.toPNG());
    console.log(`recolored ${targetFile.split(/[\\/]/).pop()}: ${variantName}, body luminance ${(bodyLuminance / 255).toFixed(3)}`);
}
catch (error)
{
    console.log(`FAIL recolor-sprite: ${error.message}`);
    process.exit(1);
}
