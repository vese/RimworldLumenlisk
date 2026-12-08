// Строит виды сзади (north) и спереди (south) из бокового спрайта: зверь показан сверху — вдоль позвоночника,
// с изогнутым хвостом, глазами по бокам головы и светящейся линией посередине спины. Ширина тела в каждом сечении,
// окрас, контур и тени берутся из бокового вида, поэтому все три ракурса выходят одного стиля.
// Зверь стоит по центру текстуры, как ванильные спрайты.
//   node Tools/sprites/top-view.mjs <east.png> <north.png> <south.png> [--length 0.82] [--width 1.25] [--head 1.8] [--bend 36]
// --length — длина тела в долях длины бокового вида (по умолчанию 0,82 — как у ванильной игуаны), --width — ширина
// корпуса в долях высоты бокового вида, --head — то же для головы, --bend — отход кончика хвоста вбок, в пикселях
// спрайта 256×256. Глаз и
// боковую линию бокового вида скрипт стирает. Итог одной строкой: views north: WxH at (x,y); south: WxH at (x,y) (…);
// код выхода 0 или 1.
import { writeFileSync } from "node:fs";
import { Canvas, readPng } from "../png.mjs";

const options = { length: 0.82, width: 1.25, head: 1.8, bend: 36 };
const files = [];
for (let i = 2; i < process.argv.length; i++)
{
    const argument = process.argv[i];
    if (["--length", "--width", "--head", "--bend"].includes(argument)) options[argument.slice(2)] = Number(process.argv[++i]);
    else files.push(argument);
}
const [eastFile, northFile, southFile] = files;
if (!northFile || !southFile)
{
    console.log("usage: node Tools/sprites/top-view.mjs <east.png> <north.png> <south.png> [--length 0.82] [--width 1.25] [--head 1.8] [--bend 36]");
    process.exit(2);
}

const clamp = (value, low, high) => Math.max(low, Math.min(high, value));
const smooth = (a, b, value) =>
{
    const t = clamp((value - a) / (b - a), 0, 1);
    return t * t * (3 - 2 * t);
};

try
{
    const east = readPng(eastFile);
    const w = east.width, h = east.height, px = east.data;
    const unit = w / 256; // единица длины — пиксель спрайта 256×256

    // Силуэт бокового вида по столбцам: верх, низ и середина каждого сечения.
    const top = new Float64Array(w).fill(NaN), bottom = new Float64Array(w).fill(NaN);
    let ey0 = h, ey1 = -1;
    for (let y = 0; y < h; y++)
    {
        for (let x = 0; x < w; x++)
        {
            if (px[(y * w + x) * 4 + 3] < 128) continue;
            if (isNaN(top[x])) top[x] = y;
            bottom[x] = y;
            ey0 = Math.min(ey0, y);
            ey1 = Math.max(ey1, y);
        }
    }
    if (ey1 < 0) throw new Error("east sprite is empty");
    let ex0 = 0, ex1 = w - 1;
    while (isNaN(top[ex0])) ex0++;
    while (isNaN(top[ex1])) ex1--;
    for (let x = ex0 + 1; x < ex1; x++) // разрыв силуэта заполняется по соседним столбцам
    {
        if (!isNaN(top[x])) continue;
        let xn = x + 1;
        while (isNaN(top[xn])) xn++;
        const f = 1 / (xn - x + 1);
        top[x] = top[x - 1] + (top[xn] - top[x - 1]) * f;
        bottom[x] = bottom[x - 1] + (bottom[xn] - bottom[x - 1]) * f;
    }
    const center = new Float64Array(w), half = new Float64Array(w);
    let widest = 0;
    for (let x = 0; x < w; x++)
    {
        center[x] = (top[x] + bottom[x]) / 2;
        half[x] = (bottom[x] - top[x] + 1) / 2;
        if (!isNaN(top[x])) widest = Math.max(widest, half[x]);
    }
    const halfSmooth = new Float64Array(w); // сглаженная полуширина: бугорки брюха не идут бахромой по бокам
    for (let x = ex0; x <= ex1; x++)
    {
        const r = Math.round(Math.min(7 * unit, x - ex0, ex1 - x));
        let sum = 0;
        for (let dx = -r; dx <= r; dx++) sum += half[x + dx];
        halfSmooth[x] = sum / (2 * r + 1);
    }

    // Глаз и боковую линию бокового вида стираем — цветом соседей: сверху глаза будут по бокам головы,
    // линия — посередине спины.
    const bad = new Uint8Array(w * h);
    const veinSum = [0, 0, 0];
    let veinCount = 0;
    for (let x = ex0 + 2; x <= ex1 - 2; x++)
    {
        for (let y = Math.ceil(top[x] + 3 * unit); y <= bottom[x] - 3 * unit; y++)
        {
            const i = (y * w + x) * 4;
            if (px[i + 3] < 250) continue;
            const cyan = px[i + 1] - px[i] > 90 && px[i + 2] - px[i] > 60;
            if (cyan)
            {
                veinSum[0] += px[i];
                veinSum[1] += px[i + 1];
                veinSum[2] += px[i + 2];
                veinCount++;
            }
            if (cyan || Math.max(px[i], px[i + 1], px[i + 2]) < 70) bad[y * w + x] = 1;
        }
    }
    const vein = veinCount ? veinSum.map((value) => value / veinCount) : [141, 240, 255];
    const clean = new Float32Array(px);
    const pending = new Uint8Array(w * h);
    for (let y = 1; y < h - 1; y++)
    {
        for (let x = 1; x < w - 1; x++)
        {
            if (!bad[y * w + x]) continue;
            for (let dy = -1; dy <= 1; dy++)
            {
                for (let dx = -1; dx <= 1; dx++) pending[(y + dy) * w + x + dx] = 1;
            }
        }
    }
    for (let pass = 0; pass < 40; pass++)
    {
        const fill = [];
        for (let y = 1; y < h - 1; y++)
        {
            for (let x = 1; x < w - 1; x++)
            {
                if (!pending[y * w + x]) continue;
                let red = 0, green = 0, blue = 0, count = 0;
                for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]])
                {
                    if (pending[(y + dy) * w + x + dx]) continue;
                    const i = ((y + dy) * w + x + dx) * 4;
                    red += clean[i];
                    green += clean[i + 1];
                    blue += clean[i + 2];
                    count++;
                }
                if (count) fill.push([(y * w + x) * 4, red / count, green / count, blue / count]);
            }
        }
        for (const [i, red, green, blue] of fill)
        {
            clean[i] = red;
            clean[i + 1] = green;
            clean[i + 2] = blue;
            pending[i / 4] = 0;
        }
        if (!fill.length) break;
    }
    for (let i = 0; i < clean.length; i += 4)
    {
        for (let c = 0; c < 3; c++) clean[i + c] *= clean[i + 3] / 255; // цвет × прозрачность
    }

    const tex = new Float64Array(4);
    function sample(x, y) // цвет, умноженный на прозрачность
    {
        tex[0] = tex[1] = tex[2] = tex[3] = 0;
        const x0 = Math.floor(x), y0 = Math.floor(y);
        if (x0 < 0 || y0 < 0 || x0 + 1 >= w || y0 + 1 >= h) return tex;
        const fx = x - x0, fy = y - y0;
        for (let dy = 0; dy <= 1; dy++)
        {
            for (let dx = 0; dx <= 1; dx++)
            {
                const i = ((y0 + dy) * w + x0 + dx) * 4, weight = (dx ? fx : 1 - fx) * (dy ? fy : 1 - fy);
                for (let c = 0; c < 4; c++) tex[c] += clean[i + c] * weight;
            }
        }
        return tex;
    }
    const at = (array, x) =>
    {
        const i = clamp(Math.floor(x), 0, w - 1);
        return array[i] + (array[Math.min(i + 1, w - 1)] - array[i]) * (x - i);
    };

    const length = Math.round(options.length * (ex1 - ex0 + 1));
    const yc = (h - 1) / 2, xh = (w - 1) / 2;
    const bend = options.bend * unit, headExtra = options.head / options.width - 1;
    const steps = 400, eyeAt = 0.885; // eyeAt — где на теле глаза (0 — хвост, 1 — нос)
    const acc = new Float64Array(4);
    const report = [];

    // direction = 1 — головой вниз (south), −1 — головой вверх (north).
    for (const [direction, file, view] of [[1, southFile, "south"], [-1, northFile, "north"]])
    {
        const yTail = yc - direction * 0.5 * length; // поровну в обе стороны от центра клетки
        const perspective = 0.16 * direction; // ближняя часть тела чуть шире
        const spine = [];
        for (let i = 0; i <= steps; i++)
        {
            const q = i / steps;
            spine.push([xh + bend * Math.pow(1 - q, 3) * Math.cos(0.9 * Math.PI * q), yTail + direction * q * length]);
        }
        const widthAt = (q) => options.width * (1 + perspective * (q - 0.5))
            * (1 + headExtra * smooth(0.72, 0.86, q) * (1 - smooth(0.95, 1, q)))
            * (1 - 0.08 * smooth(0.6, 0.68, q) * (1 - smooth(0.7, 0.8, q))); // перехват шеи
        const eyeOffset = 0.52 * widthAt(eyeAt) * at(halfSmooth, ex0 + eyeAt * (ex1 - ex0));
        const pad = Math.ceil(widest * options.head * 1.1 + 5 * unit);
        const bx0 = Math.max(0, Math.floor(xh - pad)), bx1 = Math.min(w - 1, Math.ceil(xh + bend + pad));
        const by0 = Math.max(0, Math.floor(yc - 0.5 * length - pad)), by1 = Math.min(h - 1, Math.ceil(yc + 0.5 * length + pad));
        const pixels = new Uint8Array(w * h * 4);

        // Цвет одного замера: сечение бокового вида, взятое поперёк позвоночника.
        function shade(RX, RY)
        {
            const j0 = clamp(Math.round(direction * (RY - yTail) / length * steps), 0, steps);
            let best = Infinity, jb = j0;
            for (let j = Math.max(0, j0 - 24); j <= Math.min(steps, j0 + 24); j++) // ближайшая точка позвоночника
            {
                const dx = RX - spine[j][0], dy = RY - spine[j][1], d2 = dx * dx + dy * dy;
                if (d2 < best)
                {
                    best = d2;
                    jb = j;
                }
            }
            const jm = Math.max(0, jb - 1), jp = Math.min(steps, jb + 1);
            const tx = spine[jp][0] - spine[jm][0], ty = spine[jp][1] - spine[jm][1], tn2 = tx * tx + ty * ty || 1, tn = Math.sqrt(tn2);
            const rx = RX - spine[jb][0], ry = RY - spine[jb][1];
            const projection = (rx * tx + ry * ty) / tn2 * ((jp - jm) / steps);
            // Вдоль тела: 0 — хвост, 1 — нос; за концами — меньше 0 и больше 1.
            const q = jb / steps + (jb === 0 || jb === steps ? projection : clamp(projection, -0.5 / steps, 0.5 / steps));
            if (q < -0.004 || q > 1.004) return;
            const qc = clamp(q, 0, 1);
            const d = (rx * ty - ry * tx) / tn; // расстояние от позвоночника поперёк
            const xs = ex0 + qc * (ex1 - ex0);
            // Сечение бокового вида растянуто на ширину вида сверху.
            const t = sample(ex0 + q * (ex1 - ex0), at(center, xs) + (d / (widthAt(qc) * at(halfSmooth, xs))) * at(half, xs));
            if (!(t[3] > 0)) return;
            let red = t[0], green = t[1], blue = t[2];
            const fade = smooth(0.06, 0.25, qc) * (1 - smooth(0.86, 0.96, qc));
            if (fade > 0) // линия спины
            {
                const cover = clamp(1.1 * unit * fade + 0.5 - Math.abs(d), 0, 1);
                red += (vein[0] * t[3] / 255 - red) * cover;
                green += (vein[1] * t[3] / 255 - green) * cover;
                blue += (vein[2] * t[3] / 255 - blue) * cover;
            }
            const along = (q - eyeAt) * length;
            for (const side of [-1, 1]) // глаза
            {
                const across = (d - side * eyeOffset) / (1.8 * unit);
                const cover = 1 - smooth(0.7, 1.2, Math.hypot(across, along / (2.8 * unit)));
                if (cover <= 0) continue;
                red *= 1 - cover;
                green *= 1 - cover;
                blue *= 1 - cover;
            }
            acc[0] += red;
            acc[1] += green;
            acc[2] += blue;
            acc[3] += t[3];
        }

        for (let Y = by0; Y <= by1; Y++)
        {
            for (let X = bx0; X <= bx1; X++)
            {
                acc[0] = acc[1] = acc[2] = acc[3] = 0;
                for (let sy = 0; sy < 4; sy++)
                {
                    for (let sx = 0; sx < 4; sx++) shade(X + (sx + 0.5) / 4, Y + (sy + 0.5) / 4);
                }
                if (!(acc[3] > 0)) continue;
                const o = (Y * w + X) * 4;
                for (let c = 0; c < 3; c++) pixels[o + c] = Math.round(Math.min(255, acc[c] * 255 / acc[3]));
                pixels[o + 3] = Math.round(Math.min(255, acc[3] / 16));
            }
        }
        const result = new Canvas(w, h);
        result.data.set(pixels);
        writeFileSync(file, result.toPNG());

        let x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (let y = by0; y <= by1; y++)
        {
            for (let x = bx0; x <= bx1; x++)
            {
                if (pixels[(y * w + x) * 4 + 3] < 32) continue;
                x0 = Math.min(x0, x);
                y0 = Math.min(y0, y);
                x1 = Math.max(x1, x);
                y1 = Math.max(y1, y);
            }
        }
        report.push(`${view}: ${x1 - x0 + 1}x${y1 - y0 + 1} at (${x0},${y0})`);
    }
    console.log(`views ${report.join("; ")} (side sprite ${ex1 - ex0 + 1}x${ey1 - ey0 + 1}, body length ${length}, centre y ${yc})`);
}
catch (error)
{
    console.log(`FAIL top-view: ${error.message}`);
    process.exit(1);
}
