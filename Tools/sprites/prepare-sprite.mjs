// Готовит боковой спрайт зверя из кадра генератора изображений: вырезает ровный фон, выравнивает корпус
// по горизонтали, уменьшает и ставит по центру текстуры — как ванильные спрайты: центр силуэта совпадает
// с центром клетки, и зверь не прыгает при повороте (запад зеркалит восток). Размер силуэта — как у
// спрайта-образца. Виды спереди и сзади строятся из результата: top-view.mjs.
//   node Tools/sprites/prepare-sprite.mjs <кадр.png> <итог.png> <спрайт-образец.png> [--size 256] [--angle auto|число|0] [--fit width|height] [--key R,G,B]
// Фон кадра — ровный пурпурный (#FF00FF); его цвет — угловой пиксель кадра или --key. --angle auto — наклон по
// главной оси силуэта, число — повернуть на столько градусов (по часовой стрелке на экране — отрицательное),
// 0 — не поворачивать (для кадров, где зверь стоит головой вверх или вниз). --fit width — ширина силуэта как у
// образца, --fit height — высота (для видов сверху). Всё, что не связано с самым крупным пятном кадра
// (водяной знак генератора), отбрасывается.
// Итог одной строкой: prepared <файл>: key #RRGGBB, tilt X° corrected, sprite WxH at (x,y) in SxS; код выхода 0 или 1.
import { writeFileSync } from "node:fs";
import { Canvas, readPng } from "../png.mjs";

const options = { size: 256, angle: "auto", fit: "width", key: null };
const files = [];
for (let i = 2; i < process.argv.length; i++)
{
    const argument = process.argv[i];
    if (argument === "--size") options.size = Number(process.argv[++i]);
    else if (argument === "--angle") options.angle = process.argv[++i];
    else if (argument === "--fit") options.fit = process.argv[++i];
    else if (argument === "--key") options.key = process.argv[++i].split(",").map(Number);
    else files.push(argument);
}
const [sourceFile, targetFile, referenceFile] = files;
if (!sourceFile || !targetFile || !referenceFile || (options.fit !== "width" && options.fit !== "height"))
{
    console.log("usage: node Tools/sprites/prepare-sprite.mjs <frame.png> <out.png> <reference sprite.png> [--size 256] [--angle auto|degrees|0] [--fit width|height] [--key R,G,B]");
    process.exit(2);
}

// Оставляет только самое крупное связное пятно: водяной знак генератора в углу кадра со зверем не связан.
function keepLargest(sprite)
{
    const { width, height, data } = sprite;
    const label = new Int32Array(width * height);
    const stack = new Int32Array(width * height);
    let best = 0, bestSize = 0, current = 0;
    for (let start = 0; start < width * height; start++)
    {
        if (data[start * 4 + 3] === 0 || label[start]) continue;
        current++;
        let top = 0, size = 0;
        stack[top++] = start;
        label[start] = current;
        while (top > 0)
        {
            const i = stack[--top];
            size++;
            const x = i % width, y = (i - x) / width;
            for (let dy = -1; dy <= 1; dy++)
            {
                for (let dx = -1; dx <= 1; dx++)
                {
                    const nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    const n = ny * width + nx;
                    if (data[n * 4 + 3] > 0 && !label[n])
                    {
                        label[n] = current;
                        stack[top++] = n;
                    }
                }
            }
        }
        if (size > bestSize)
        {
            bestSize = size;
            best = current;
        }
    }
    for (let i = 0; i < width * height; i++)
    {
        if (data[i * 4 + 3] > 0 && label[i] !== best) data[i * 4] = data[i * 4 + 1] = data[i * 4 + 2] = data[i * 4 + 3] = 0;
    }
}

// Границы пикселей с прозрачностью не ниже threshold.
function bounds(sprite, threshold)
{
    let x0 = sprite.width, y0 = sprite.height, x1 = -1, y1 = -1;
    for (let y = 0; y < sprite.height; y++)
    {
        for (let x = 0; x < sprite.width; x++)
        {
            if (sprite.data[(y * sprite.width + x) * 4 + 3] < threshold) continue;
            x0 = Math.min(x0, x);
            y0 = Math.min(y0, y);
            x1 = Math.max(x1, x);
            y1 = Math.max(y1, y);
        }
    }
    return { x0, y0, x1, y1, w: x1 - x0 + 1, h: y1 - y0 + 1 };
}

const round = (value) => Math.round(value * 10) / 10;

try
{
    const sprite = readPng(sourceFile);
    const reference = readPng(referenceFile);
    sprite.data = Float32Array.from(sprite.data); // дальше доли и поворот — нужны дробные значения
    let data = sprite.data;
    const key = options.key || [data[0], data[1], data[2]];
    // Прозрачность — «пурпурность» пикселя: min(R, B) − G. Она линейна в доле фона, а у зелёного, тёмного и
    // бирюзового зверя отрицательна или около нуля. Смешанные пиксели краёв очищаются от примеси фона.
    const magenta = Math.min(key[0], key[2]) - key[1];
    const hex = key.map((value) => Math.round(value).toString(16).padStart(2, "0")).join("");
    if (magenta < 60) throw new Error(`background is not magenta-like: #${hex}`);
    let opaque = 0;
    for (let i = 0; i < data.length; i += 4)
    {
        const m = Math.min(data[i], data[i + 2]) - data[i + 1];
        const a = Math.max(0, Math.min(1, 1 - m / magenta));
        // Цвет — минус доля фона, без деления на прозрачность (деление усилило бы шум края). Хранится умноженным
        // на прозрачность, чтобы его можно было смешивать и усреднять. Менее 0.1 — шум фона, а не край силуэта.
        if (a < 0.1)
        {
            data[i] = data[i + 1] = data[i + 2] = data[i + 3] = 0;
            continue;
        }
        for (let c = 0; c < 3; c++) data[i + c] = Math.max(0, Math.min(255 * a, data[i + c] - (1 - a) * key[c]));
        data[i + 3] = a * 255;
        if (a > 0.5) opaque++;
    }
    if (opaque < sprite.width * sprite.height * 0.005) throw new Error("keyed sprite is empty: background colour matches the creature");
    keepLargest(sprite);

    let tilt = 0;
    if (options.angle !== "0")
    {
        // Наклон главной оси силуэта (в координатах картинки, y вниз) — и поворот, который делает её горизонтальной.
        const b = bounds(sprite, 128);
        const cx = (b.x0 + b.x1) / 2, cy = (b.y0 + b.y1) / 2;
        let sxx = 0, syy = 0, sxy = 0;
        for (let y = b.y0; y <= b.y1; y++)
        {
            for (let x = b.x0; x <= b.x1; x++)
            {
                if (data[(y * sprite.width + x) * 4 + 3] < 128) continue;
                const dx = x - cx, dy = y - cy;
                sxx += dx * dx;
                syy += dy * dy;
                sxy += dx * dy;
            }
        }
        const axis = 0.5 * Math.atan2(2 * sxy, sxx - syy);
        tilt = options.angle === "auto" ? -axis * 180 / Math.PI : Number(options.angle);
        if (Math.abs(tilt) > 0.2)
        {
            const phi = tilt * Math.PI / 180, cos = Math.cos(phi), sin = Math.sin(phi);
            const rotated = new Float32Array(sprite.width * sprite.height * 4);
            for (let y = 0; y < sprite.height; y++)
            {
                for (let x = 0; x < sprite.width; x++)
                {
                    // Обратное отображение: sx = cx + dx*cos + dy*sin; sy = cy − dx*sin + dy*cos.
                    const dx = x - cx, dy = y - cy;
                    const sx = cx + dx * cos + dy * sin, sy = cy - dx * sin + dy * cos;
                    const x0 = Math.floor(sx), y0 = Math.floor(sy);
                    if (x0 < 0 || y0 < 0 || x0 + 1 >= sprite.width || y0 + 1 >= sprite.height) continue;
                    const fx = sx - x0, fy = sy - y0, o = (y * sprite.width + x) * 4;
                    for (let c = 0; c < 4; c++)
                    {
                        const p00 = data[(y0 * sprite.width + x0) * 4 + c], p10 = data[(y0 * sprite.width + x0 + 1) * 4 + c];
                        const p01 = data[((y0 + 1) * sprite.width + x0) * 4 + c], p11 = data[((y0 + 1) * sprite.width + x0 + 1) * 4 + c];
                        rotated[o + c] = (p00 * (1 - fx) + p10 * fx) * (1 - fy) + (p01 * (1 - fx) + p11 * fx) * fy;
                    }
                }
            }
            data = sprite.data = rotated;
        }
        else tilt = 0;
    }

    // Масштаб — как у спрайта-образца (ширина силуэта, для видов сверху — высота), положение — по центру
    // текстуры, как у ванильных спрайтов: центр силуэта в центре клетки.
    // Пиксель итога — среднее по всем пикселям кадра, которые в него попали, включая прозрачные.
    const size = options.size;
    const rb = bounds(reference, 32);
    const nb = bounds(sprite, 128);
    const s = (options.fit === "height" ? rb.h / nb.h : rb.w / nb.w);
    const ox = size / 2 - (nb.x0 + nb.x1 + 1) / 2 * s, oy = size / 2 - (nb.y0 + nb.y1 + 1) / 2 * s;
    const sum = new Float64Array(size * size * 4);
    const pixels = new Uint8Array(size * size * 4);
    for (let Y = 0; Y < size; Y++)
    {
        const ya = Math.max(0, Math.ceil((Y - oy) / s)), yb = Math.min(sprite.height, Math.ceil((Y + 1 - oy) / s));
        for (let X = 0; X < size; X++)
        {
            const xa = Math.max(0, Math.ceil((X - ox) / s)), xb = Math.min(sprite.width, Math.ceil((X + 1 - ox) / s));
            const n = (yb - ya) * (xb - xa);
            if (n <= 0) continue;
            const o = (Y * size + X) * 4;
            for (let y = ya; y < yb; y++)
            {
                for (let x = xa; x < xb; x++)
                {
                    const i = (y * sprite.width + x) * 4, a = data[i + 3] / 255;
                    if (a <= 0) continue;
                    sum[o] += data[i];
                    sum[o + 1] += data[i + 1];
                    sum[o + 2] += data[i + 2];
                    sum[o + 3] += a;
                }
            }
            if (sum[o + 3] <= 0) continue;
            for (let c = 0; c < 3; c++) pixels[o + c] = Math.round(Math.min(255, sum[o + c] / sum[o + 3]));
            pixels[o + 3] = Math.round(Math.min(1, sum[o + 3] / n) * 255);
        }
    }
    const result = new Canvas(size, size);
    result.data.set(pixels);
    writeFileSync(targetFile, result.toPNG());
    const fb = bounds(result, 32);
    console.log(`prepared ${targetFile.split(/[\\/]/).pop()}: key #${hex}, tilt ${round(tilt)}° corrected, sprite ${fb.w}x${fb.h} at (${fb.x0},${fb.y0}) in ${size}x${size}, reference ${rb.w}x${rb.h} at (${rb.x0},${rb.y0})`);
    if (fb.x0 === 0 || fb.y0 === 0 || fb.x1 === size - 1 || fb.y1 === size - 1) throw new Error("sprite touches the canvas edge");
}
catch (error)
{
    console.log(`FAIL prepare-sprite: ${error.message}`);
    process.exit(1);
}
