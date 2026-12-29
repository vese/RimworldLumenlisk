// Минимальный кодек PNG (RGBA, 8 бит, без фильтров) — без внешних зависимостей.
import { readFileSync } from "node:fs";
import { deflateSync, inflateSync, crc32 } from "node:zlib";

export class Canvas
{
    constructor(width, height)
    {
        this.width = width;
        this.height = height;
        this.data = new Uint8Array(width * height * 4);
    }

    static color(hex, alpha = 255)
    {
        const value = parseInt(hex.slice(1), 16);
        return [(value >> 16) & 255, (value >> 8) & 255, value & 255, alpha];
    }

    get(x, y)
    {
        if (x < 0 || y < 0 || x >= this.width || y >= this.height)
        {
            return [0, 0, 0, 0];
        }
        const i = (y * this.width + x) * 4;
        return [...this.data.slice(i, i + 4)];
    }

    // Кладёт цвет поверх уже лежащего — с прямой альфой: итоговая альфа a + b × (1 − a), цвет — взвешенная сумма,
    // делённая на итоговую альфу. Без деления в буфер попадал бы предварительно умноженный цвет — края темнели.
    // Каналы округляются, как и альфа: усечение писало 232 вместо 233 там, где значение выходит ровным.
    set(x, y, color)
    {
        if (x < 0 || y < 0 || x >= this.width || y >= this.height || color[3] === 0)
        {
            return;
        }
        const i = (y * this.width + x) * 4;
        const d = this.data;
        const a = (color[3] ?? 255) / 255;
        const b = d[i + 3] / 255;
        const out = a + b * (1 - a);
        if (out === 0)
        {
            return;
        }
        for (let c = 0; c < 3; c++)
        {
            d[i + c] = Math.round((color[c] * a + d[i + c] * b * (1 - a)) / out);
        }
        d[i + 3] = Math.round(out * 255);
    }

    // Заполняет пиксели, чей центр попадает в эллипс; colorAt(x, y) может вернуть цвет или null.
    fillEllipse(cx, cy, rx, ry, color, colorAt = null)
    {
        for (let y = Math.floor(cy - ry); y <= Math.ceil(cy + ry); y++)
        {
            for (let x = Math.floor(cx - rx); x <= Math.ceil(cx + rx); x++)
            {
                const dx = (x + 0.5 - cx) / rx;
                const dy = (y + 0.5 - cy) / ry;
                if (dx * dx + dy * dy <= 1)
                {
                    this.set(x, y, colorAt ? colorAt(x, y) : color);
                }
            }
        }
    }

    // Заполняет выпуклый или невыпуклый многоугольник (crossing number).
    fillPolygon(points, color, colorAt = null)
    {
        const ys = points.map((p) => p[1]);
        const xs = points.map((p) => p[0]);
        for (let y = Math.floor(Math.min(...ys)); y <= Math.ceil(Math.max(...ys)); y++)
        {
            for (let x = Math.floor(Math.min(...xs)); x <= Math.ceil(Math.max(...xs)); x++)
            {
                if (this.pointInPolygon(x + 0.5, y + 0.5, points))
                {
                    this.set(x, y, colorAt ? colorAt(x, y) : color);
                }
            }
        }
    }

    pointInPolygon(px, py, points)
    {
        let inside = false;
        for (let i = 0, j = points.length - 1; i < points.length; j = i++)
        {
            const [xi, yi] = points[i];
            const [xj, yj] = points[j];
            if (yi > py !== yj > py && px < ((xj - xi) * (py - yi)) / (yj - yi) + xi)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    // Капсула вокруг отрезка — лапы, пальцы, сегменты хвоста.
    fillCapsule(x0, y0, x1, y1, width, color, colorAt = null)
    {
        const r = width / 2;
        const minX = Math.floor(Math.min(x0, x1) - r);
        const maxX = Math.ceil(Math.max(x0, x1) + r);
        const minY = Math.floor(Math.min(y0, y1) - r);
        const maxY = Math.ceil(Math.max(y0, y1) + r);
        for (let y = minY; y <= maxY; y++)
        {
            for (let x = minX; x <= maxX; x++)
            {
                if (this.distanceToSegment(x + 0.5, y + 0.5, x0, y0, x1, y1) <= r)
                {
                    this.set(x, y, colorAt ? colorAt(x, y) : color);
                }
            }
        }
    }

    distanceToSegment(px, py, x0, y0, x1, y1)
    {
        const dx = x1 - x0;
        const dy = y1 - y0;
        const lengthSquared = dx * dx + dy * dy;
        const t = lengthSquared === 0 ? 0 : Math.max(0, Math.min(1, ((px - x0) * dx + (py - y0) * dy) / lengthSquared));
        return Math.hypot(px - (x0 + t * dx), py - (y0 + t * dy));
    }

    // Обводка вокруг пикселей с альфой не ниже minAlpha — там, где пиксель прозрачен.
    outline(color, diagonal = false, minAlpha = 1)
    {
        const copy = new Uint8Array(this.data);
        const alphaAt = (x, y) =>
        {
            if (x < 0 || y < 0 || x >= this.width || y >= this.height)
            {
                return 0;
            }
            const alpha = copy[(y * this.width + x) * 4 + 3];
            return alpha >= minAlpha ? alpha : 0;
        };
        const sides = diagonal
            ? [[-1, 0], [1, 0], [0, -1], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]]
            : [[-1, 0], [1, 0], [0, -1], [0, 1]];
        for (let y = 0; y < this.height; y++)
        {
            for (let x = 0; x < this.width; x++)
            {
                if (alphaAt(x, y) !== 0)
                {
                    continue;
                }
                if (sides.some(([dx, dy]) => alphaAt(x + dx, y + dy) > 0))
                {
                    this.set(x, y, color);
                }
            }
        }
    }

    // Постобработка каждого пикселя: callback получает [r, g, b, a] и возвращает новый цвет.
    shade(callback)
    {
        for (let i = 0; i < this.data.length; i += 4)
        {
            if (this.data[i + 3] === 0)
            {
                continue;
            }
            const color = callback([...this.data.slice(i, i + 4)], (i / 4) % this.width, Math.floor(i / 4 / this.width));
            this.data.set(color, i);
        }
    }

    // Уменьшение в целое число раз: блок factor×factor усредняется с весом альфы, чтобы края не темнели.
    downsample(factor)
    {
        if (factor === 1)
        {
            return this;
        }
        const result = new Canvas(this.width / factor, this.height / factor);
        for (let y = 0; y < result.height; y++)
        {
            for (let x = 0; x < result.width; x++)
            {
                let r = 0, g = 0, b = 0, a = 0;
                for (let dy = 0; dy < factor; dy++)
                {
                    for (let dx = 0; dx < factor; dx++)
                    {
                        const i = ((y * factor + dy) * this.width + x * factor + dx) * 4;
                        const alpha = this.data[i + 3];
                        r += this.data[i] * alpha;
                        g += this.data[i + 1] * alpha;
                        b += this.data[i + 2] * alpha;
                        a += alpha;
                    }
                }
                const o = (y * result.width + x) * 4;
                if (a > 0)
                {
                    result.data[o] = Math.round(r / a);
                    result.data[o + 1] = Math.round(g / a);
                    result.data[o + 2] = Math.round(b / a);
                    result.data[o + 3] = Math.round(a / (factor * factor));
                }
            }
        }
        return result;
    }

    // Мягкая обводка толщиной в пиксель вокруг непрозрачных пикселей: плотность соседей задаёт альфу.
    outlineSmooth(color, minAlpha = 96)
    {
        const copy = new Uint8Array(this.data);
        const alphaAt = (x, y) => (x < 0 || y < 0 || x >= this.width || y >= this.height ? 0 : copy[(y * this.width + x) * 4 + 3]);
        for (let y = 0; y < this.height; y++)
        {
            for (let x = 0; x < this.width; x++)
            {
                if (alphaAt(x, y) >= minAlpha / 2)
                {
                    continue;
                }
                let straight = 0, diagonal = 0;
                for (let dy = -1; dy <= 1; dy++)
                {
                    for (let dx = -1; dx <= 1; dx++)
                    {
                        if (dx === 0 && dy === 0) continue;
                        if (alphaAt(x + dx, y + dy) >= minAlpha) (dx === 0 || dy === 0 ? straight++ : diagonal++);
                    }
                }
                if (straight + diagonal >= 2 || straight >= 1)
                {
                    this.set(x, y, [color[0], color[1], color[2], straight >= 1 ? 255 : 170]);
                }
            }
        }
    }

    // Точка со свечением: яркая сердцевина и мягкий ореол, складывается с тем, что уже нарисовано.
    glowDot(x, y, radius, core, halo)
    {
        const reach = radius * 3;
        for (let py = Math.floor(y - reach); py <= Math.ceil(y + reach); py++)
        {
            for (let px = Math.floor(x - reach); px <= Math.ceil(x + reach); px++)
            {
                const d = Math.hypot(px + 0.5 - x, py + 0.5 - y);
                if (d > reach) continue;
                const coreT = Math.max(0, 1 - d / radius);
                const haloT = Math.max(0, 1 - d / reach);
                this.set(px, py, [halo[0], halo[1], halo[2], Math.round(halo[3] * haloT * haloT)]);
                if (coreT > 0) this.set(px, py, [core[0], core[1], core[2], Math.round(255 * Math.min(1, coreT * 1.6))]);
            }
        }
    }

    // Копирует другой холст поверх (с учётом альфы), смещая на (dx, dy).
    blit(source, dx, dy)
    {
        for (let y = 0; y < source.height; y++)
        {
            for (let x = 0; x < source.width; x++)
            {
                const i = (y * source.width + x) * 4;
                if (source.data[i + 3] > 0) this.set(x + dx, y + dy, [...source.data.slice(i, i + 4)]);
            }
        }
    }

    // Копирует PNG-картинку (width, height, data — RGBA) поверх с масштабом; её центр встаёт в (cx, cy).
    // Каждый пиксель холста усредняет 16 замеров картинки — край остаётся гладким и при уменьшении.
    blitScaled(source, scale, cx, cy)
    {
        const width = source.width * scale, height = source.height * scale;
        const left = cx - width / 2, top = cy - height / 2;
        const x0 = Math.max(0, Math.floor(left)), y0 = Math.max(0, Math.floor(top));
        const x1 = Math.min(this.width - 1, Math.ceil(left + width)), y1 = Math.min(this.height - 1, Math.ceil(top + height));
        for (let y = y0; y <= y1; y++)
        {
            for (let x = x0; x <= x1; x++)
            {
                let red = 0, green = 0, blue = 0, alpha = 0;
                for (let sy = 0; sy < 4; sy++)
                {
                    for (let sx = 0; sx < 4; sx++)
                    {
                        const u = Math.floor((x + (sx + 0.5) / 4 - left) / scale);
                        const v = Math.floor((y + (sy + 0.5) / 4 - top) / scale);
                        if (u < 0 || v < 0 || u >= source.width || v >= source.height) continue;
                        const i = (v * source.width + u) * 4, cover = source.data[i + 3] / 255;
                        red += source.data[i] * cover;
                        green += source.data[i + 1] * cover;
                        blue += source.data[i + 2] * cover;
                        alpha += cover;
                    }
                }
                if (alpha > 0)
                {
                    this.set(x, y, [red / alpha, green / alpha, blue / alpha, Math.min(255, alpha / 16 * 255)]);
                }
            }
        }
    }

    toPNG()
    {
        const rowLength = this.width * 4 + 1;
        const raw = Buffer.alloc(rowLength * this.height);
        for (let y = 0; y < this.height; y++)
        {
            raw[y * rowLength] = 0;
            Buffer.from(this.data.buffer, y * this.width * 4, this.width * 4).copy(raw, y * rowLength + 1);
        }
        const chunk = (type, data) =>
        {
            const length = Buffer.alloc(4);
            length.writeUInt32BE(data.length);
            const typeAndData = Buffer.concat([Buffer.from(type, "ascii"), data]);
            const crc = Buffer.alloc(4);
            crc.writeUInt32BE(crc32(typeAndData) >>> 0);
            return Buffer.concat([length, typeAndData, crc]);
        };
        const header = Buffer.alloc(13);
        header.writeUInt32BE(this.width, 0);
        header.writeUInt32BE(this.height, 4);
        header[8] = 8;
        header[9] = 6;
        return Buffer.concat([
            Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
            chunk("IHDR", header),
            chunk("IDAT", deflateSync(raw, { level: 9 })),
            chunk("IEND", Buffer.alloc(0)),
        ]);
    }
}

// Читает PNG-файл: 8 бит на канал, RGB или RGBA, без чересстрочности — иначе исключение.
export function readPng(file)
{
    const bytes = readFileSync(file);
    const signature = [137, 80, 78, 71, 13, 10, 26, 10];
    if (!signature.every((value, i) => bytes[i] === value)) throw new Error(`${file}: not a PNG file`);
    let width = 0, height = 0, depth = 0, colorType = 0, interlace = 0;
    const blocks = [];
    for (let position = 8; position + 12 <= bytes.length;)
    {
        const length = bytes.readUInt32BE(position);
        const type = bytes.toString("latin1", position + 4, position + 8);
        if (type === "IHDR")
        {
            width = bytes.readUInt32BE(position + 8);
            height = bytes.readUInt32BE(position + 12);
            depth = bytes[position + 16];
            colorType = bytes[position + 17];
            interlace = bytes[position + 20];
        }
        else if (type === "IDAT") blocks.push(bytes.subarray(position + 8, position + 8 + length));
        position += length + 12;
    }
    if (depth !== 8 || interlace !== 0 || (colorType !== 2 && colorType !== 6))
    {
        throw new Error(`${file}: unsupported PNG (depth ${depth}, colour type ${colorType}, interlace ${interlace})`);
    }
    const channels = colorType === 6 ? 4 : 3;
    const stride = width * channels;
    const raw = inflateSync(Buffer.concat(blocks));
    const canvas = new Canvas(width, height);
    let previous = Buffer.alloc(stride);
    for (let y = 0; y < height; y++)
    {
        const filter = raw[y * (stride + 1)];
        const line = Buffer.from(raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1)));
        for (let i = 0; i < stride; i++)
        {
            const left = i >= channels ? line[i - channels] : 0;
            const up = previous[i];
            const upperLeft = i >= channels ? previous[i - channels] : 0;
            let value = line[i];
            if (filter === 1) value += left;
            else if (filter === 2) value += up;
            else if (filter === 3) value += (left + up) >> 1;
            else if (filter === 4)
            {
                const toLeft = Math.abs(up - upperLeft), toUp = Math.abs(left - upperLeft);
                const toUpperLeft = Math.abs(left + up - 2 * upperLeft);
                value += toLeft <= toUp && toLeft <= toUpperLeft ? left : toUp <= toUpperLeft ? up : upperLeft;
            }
            else if (filter !== 0) throw new Error(`${file}: unknown row filter ${filter}`);
            line[i] = value & 255;
        }
        for (let x = 0; x < width; x++)
        {
            const target = (y * width + x) * 4, source = x * channels;
            canvas.data[target] = line[source];
            canvas.data[target + 1] = line[source + 1];
            canvas.data[target + 2] = line[source + 2];
            canvas.data[target + 3] = channels === 4 ? line[source + 3] : 255;
        }
        previous = line;
    }
    return canvas;
}

// Детерминированный генератор — одинаковые спрайты при каждом запуске.
export function seededRandom(seed)
{
    let state = seed >>> 0;
    return () =>
    {
        state = (state * 1664525 + 1013904223) >>> 0;
        return state / 4294967296;
    };
}

export function mix(a, b, t)
{
    return a.map((value, i) => value + (b[i] - value) * t);
}
