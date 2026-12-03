// Минимальный кодировщик PNG (RGBA, 8 бит, без фильтров) — без внешних зависимостей.
import { deflateSync, crc32 } from "node:zlib";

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

    set(x, y, color)
    {
        if (x < 0 || y < 0 || x >= this.width || y >= this.height || color[3] === 0)
        {
            return;
        }
        const i = (y * this.width + x) * 4;
        const d = this.data;
        const a = color[3] / 255;
        for (let c = 0; c < 3; c++)
        {
            d[i + c] = color[c] * a + d[i + c] * (1 - a);
        }
        d[i + 3] = Math.min(255, color[3] + d[i + 3] * (1 - a));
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
