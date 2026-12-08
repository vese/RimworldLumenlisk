// Собирает спрайты в один лист для просмотра глазами: сетка, целочисленный масштаб (ближайший сосед), серый фон.
//   node Tools/sprites/sprite-sheet.mjs <итог.png> <колонок> <масштаб> <файл…>
// Итог одной строкой: sheet <файл>: WxH, N sprites; код выхода 0 или 1.
import { writeFileSync } from "node:fs";
import { Canvas, readPng } from "../png.mjs";

const [targetFile, columnsArgument, scaleArgument, ...files] = process.argv.slice(2);
const columns = Number(columnsArgument), scale = Number(scaleArgument);
if (!targetFile || !(columns > 0) || !(scale > 0) || !files.length)
{
    console.log("usage: node Tools/sprites/sprite-sheet.mjs <out.png> <columns> <scale> <sprite.png>...");
    process.exit(2);
}

try
{
    const sprites = files.map((file) => readPng(file));
    const cellWidth = Math.max(...sprites.map((sprite) => sprite.width));
    const cellHeight = Math.max(...sprites.map((sprite) => sprite.height));
    const gap = 8;
    const sheet = new Canvas(columns * (cellWidth * scale + gap) + gap, Math.ceil(sprites.length / columns) * (cellHeight * scale + gap) + gap);
    for (let i = 0; i < sheet.width * sheet.height; i++)
    {
        sheet.data[i * 4] = 96;
        sheet.data[i * 4 + 1] = 96;
        sheet.data[i * 4 + 2] = 96;
        sheet.data[i * 4 + 3] = 255;
    }
    sprites.forEach((sprite, n) =>
    {
        const offsetX = gap + (n % columns) * (cellWidth * scale + gap);
        const offsetY = gap + Math.floor(n / columns) * (cellHeight * scale + gap);
        for (let y = 0; y < sprite.height * scale; y++)
        {
            for (let x = 0; x < sprite.width * scale; x++)
            {
                const i = (Math.floor(y / scale) * sprite.width + Math.floor(x / scale)) * 4;
                const cover = sprite.data[i + 3] / 255, target = ((offsetY + y) * sheet.width + offsetX + x) * 4;
                for (let c = 0; c < 3; c++) sheet.data[target + c] = Math.round(sprite.data[i + c] * cover + 96 * (1 - cover));
            }
        }
    });
    writeFileSync(targetFile, sheet.toPNG());
    console.log(`sheet ${targetFile.split(/[\\/]/).pop()}: ${sheet.width}x${sheet.height}, ${sprites.length} sprites`);
}
catch (error)
{
    console.log(`FAIL sprite-sheet: ${error.message}`);
    process.exit(1);
}
