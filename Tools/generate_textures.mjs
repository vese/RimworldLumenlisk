// Генератор временных спрайтов мода (плейсхолдеры до художественных текстур).
// Запуск: node Tools/generate_textures.mjs — пишет PNG в Textures/ относительно корня репозитория.
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { Canvas, mix, seededRandom } from "./png.mjs";

const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..");

const PALETTES = {
    normal: {
        top: "#44885a",
        body: "#2f5c3c",
        bottom: "#1e3a27",
        belly: "#6aa87c",
        down: "#b7cdb9",
        far: "#1a3322",
        plate: "#9fd6cc",
        vein: "#74e9ff",
        glow: "#48c4f0",
        outline: "#0c1710",
    },
    dessicated: {
        top: "#adad98",
        body: "#8f8f7b",
        bottom: "#6a6a5d",
        belly: "#bdbda7",
        down: "#d2cebd",
        far: "#5a5a4e",
        plate: "#dedecb",
        vein: "#8f8f7b",
        glow: "#8f8f7b",
        outline: "#2c2c24",
    },
};

// Чешуя: вертикальный градиент сверху вниз, снизу светлее (брюхо), плюс рябь.
function scaleColor(palette, cx, cy, ry)
{
    const top = Canvas.color(palette.top).slice(0, 3);
    const body = Canvas.color(palette.body).slice(0, 3);
    const bottom = Canvas.color(palette.bottom).slice(0, 3);
    const belly = Canvas.color(palette.belly).slice(0, 3);
    return (x, y) =>
    {
        const t = Math.max(0, Math.min(1, (y + 0.5 - (cy - ry)) / (2 * ry)));
        let rgb = t < 0.4 ? mix(top, body, t / 0.4) : mix(body, bottom, (t - 0.4) / 0.6);
        if (t > 0.78)
        {
            rgb = mix(rgb, belly, ((t - 0.78) / 0.22) * 0.6);
        }
        const ripple = (Math.sin(x * 1.9) + Math.cos(y * 2.9 + x * 0.5)) * 5;
        return [rgb[0] + ripple, rgb[1] + ripple, rgb[2] + ripple, 255];
    };
}

// Прожилки вдоль отрезка: точки через шаг и слабое свечение вокруг них.
function drawVeins(canvas, [x0, y0], [x1, y1], palette, spacing, radius)
{
    const vein = Canvas.color(palette.vein);
    const glow = Canvas.color(palette.glow, 80);
    const count = Math.max(1, Math.round(Math.hypot(x1 - x0, y1 - y0) / spacing));
    for (let k = 0; k <= count; k++)
    {
        const t = k / count;
        const x = x0 + (x1 - x0) * t;
        const y = y0 + (y1 - y0) * t;
        canvas.fillEllipse(x, y, radius * 2.3, radius * 2.3, glow);
        canvas.fillEllipse(x, y, radius, radius, vein);
    }
}

// Профиль, морда вправо.
function drawEast(canvas, ox, oy, s, palette, random)
{
    const b = makeBrush(canvas, ox, oy, s, palette);
    const body = b.color("body");
    const far = b.color("far");
    const scale = scaleColor(palette, ...b.at(29, 35), 5.6 * s);
    const head = scaleColor(palette, ...b.at(46.5, 29.5), 3.6 * s);

    b.chain([[17.5, 35], [11, 32.5], [6, 32.5], [3, 34.5]], 1.9, 1.3, body);
    b.ellipse(3.2, 34.8, 1.8, 1.1, body);

    b.capsule([17, 38.5], [17, 43], 2.4, far);
    b.capsule([35.5, 38], [35.5, 42.5], 2.4, far);

    b.ellipse(29, 35, 12.5, 5.6, scale);

    b.leg(22.5, 39, 5.5, 2.6, scale);
    b.leg(40, 38.5, 5.5, 2.6, scale);

    b.capsule([38.5, 33.5], [43, 30.5], 4.6, scale);
    b.ellipse(46.5, 29.5, 5, 3.6, head);
    b.polygon([[48.5, 27.2], [53.5, 29.8], [48.5, 31.8]], head);

    b.down([36.5, 35.6], [42, 33.4], random, 6);

    b.plate(46.2, 28.3, 0.9, 1.2);
    b.mouth([49, 31.3], [52.2, 31.5]);

    b.veins([20.5, 30.5], [38.5, 30.2], 2.6, 0.75);
    b.veins([9, 31.9], [14, 32.4], 2.4, 0.6);
}

// Вид сзади: голова вверху, хвост к зрителю.
function drawNorth(canvas, ox, oy, s, palette, random)
{
    const b = makeBrush(canvas, ox, oy, s, palette);
    const body = b.color("body");
    const far = b.color("far");
    const scale = scaleColor(palette, ...b.at(32, 34), 10.5 * s);

    b.chain([[32, 43.5], [33.5, 50], [31, 55.5], [32.5, 59]], 1.9, 1.3, body);
    b.ellipse(32.7, 59.3, 1.7, 1, body);

    b.capsule([24, 25], [22.5, 29], 2.4, far);
    b.capsule([40, 25], [41.5, 29], 2.4, far);

    b.ellipse(32, 34, 8, 10.5, scale);

    b.leg(23.5, 37, 5.5, 2.8, scale);
    b.leg(40.5, 37, 5.5, 2.8, scale);

    b.capsule([32, 24.5], [32, 21], 5.2, scale);
    b.ellipse(32, 18, 4.8, 4.4, scaleColor(palette, ...b.at(32, 18), 4.4 * s));

    b.down([27.5, 23.4], [36.5, 23.4], random, 7);

    b.plate(28.7, 17.6, 0.9, 1.2);
    b.plate(35.3, 17.6, 0.9, 1.2);

    b.veins([32, 23.5], [32, 42], 2.6, 0.75);
}

// Вид спереди: голова крупнее, тело за ней.
function drawSouth(canvas, ox, oy, s, palette, random)
{
    const b = makeBrush(canvas, ox, oy, s, palette);
    const body = b.color("body");
    const far = b.color("far");
    const scale = scaleColor(palette, ...b.at(32, 36), 7.5 * s);
    const head = scaleColor(palette, ...b.at(32, 25), 4.6 * s);

    b.chain([[37, 41], [43, 43.5], [48, 41]], 1.9, 1.3, body);
    b.ellipse(48.3, 40.7, 1.8, 1.1, body);

    b.capsule([25, 38.5], [25, 43.5], 2.4, far);
    b.capsule([39, 38.5], [39, 43.5], 2.4, far);

    b.ellipse(32, 36, 8, 7.5, scale);

    b.leg(26, 37, 5.5, 2.6, scale);
    b.leg(38, 37, 5.5, 2.6, scale);

    b.capsule([32, 31.5], [32, 29.5], 5.6, scale);
    b.ellipse(32, 25, 5.2, 4.6, head);
    b.polygon([[28.8, 27.5], [35.2, 27.5], [32, 30.5]], head);

    b.down([26.5, 30.2], [37.5, 30.2], random, 9);

    b.plate(29.2, 24.6, 0.9, 1.2);
    b.plate(34.8, 24.6, 0.9, 1.2);
    b.mouth([30.8, 28.6], [33.2, 28.6]);

    b.veins([25.2, 34.2], [26.8, 33], 2.2, 0.65);
    b.veins([37.2, 33], [38.8, 34.2], 2.2, 0.65);
}

// Все звери рисуются в базовой сетке 64×64; кисть переносит её в масштаб и сдвиг холста.
function makeBrush(canvas, ox, oy, s, palette)
{
    const color = (name) => Canvas.color(palette[name]);
    const asColorAt = (value) => (value instanceof Function ? value : () => value);
    const at = (x, y) => [ox + x * s, oy + y * s];
    const capsule = (a, b, w, value) => canvas.fillCapsule(...at(...a), ...at(...b), w * s, null, asColorAt(value));
    const ellipse = (x, y, rx, ry, value) => canvas.fillEllipse(...at(x, y), rx * s, ry * s, null, asColorAt(value));
    const api = {
        at,
        color,
        capsule,
        ellipse,
        // Ломаная из сужающихся сегментов — хвост.
        chain: (points, w0, w1, value) =>
        {
            for (let i = 0; i < points.length - 1; i++)
            {
                capsule(points[i], points[i + 1], w0 + (w1 - w0) * (i / (points.length - 2)), value);
            }
        },
        polygon: (points, colorAt) => canvas.fillPolygon(points.map((p) => at(...p)), null, colorAt),
        // Лапа с лапкой.
        leg: (x, y, length, w, colorAt) =>
        {
            capsule([x, y], [x, y + length], w, colorAt);
            ellipse(x, y + length + 0.5, 1.7, 0.9, color("bottom"));
        },
        // Ромб — вибрационная пластина вместо глаза.
        plate: (x, y, w, h) => api.polygon([[x, y - h], [x + w, y], [x, y + h], [x - w, y]], () => color("plate")),
        mouth: (a, b, width = 0.5) => capsule(a, b, width, color("outline")),
        // Пух: редкие светлые штрихи вдоль линии.
        down: (a, b, random, count) =>
        {
            const [ax, ay] = at(...a);
            const [bx, by] = at(...b);
            for (let k = 0; k < count; k++)
            {
                const t = (k + random() * 0.6) / count;
                canvas.fillEllipse(ax + (bx - ax) * t, ay + (by - ay) * t + random() * 0.8 * s, 0.7 * s, 0.55 * s, Canvas.color(palette.down, 190));
            }
        },
        veins: (a, b, spacing, radius) => drawVeins(canvas, at(...a), at(...b), palette, spacing * s, radius * s),
    };
    return api;
}

const DRAWS = { east: drawEast, north: drawNorth, south: drawSouth };

function drawLumenlisk(canvas, direction, palette, seed, s = 1, ox = 0, oy = 0)
{
    DRAWS[direction](canvas, ox, oy, s, palette, seededRandom(seed));
    canvas.outline(Canvas.color(palette.outline), true, 200);
}

function write(canvas, relativePath)
{
    const path = join(ROOT, relativePath);
    mkdirSync(dirname(path), { recursive: true });
    writeFileSync(path, canvas.toPNG());
    console.log("written", relativePath);
}

// Заполняет пиксели, для которых тест по центру пикселя (координаты относительно центра) истинен.
function fillWhere(canvas, cx, cy, test, colorAt)
{
    for (let y = 0; y < canvas.height; y++)
    {
        for (let x = 0; x < canvas.width; x++)
        {
            const px = x + 0.5 - cx;
            const py = y + 0.5 - cy;
            const t = test(px, py);
            if (t !== false)
            {
                canvas.set(x, y, colorAt(t, px, py));
            }
        }
    }
}

const TAU = Math.PI * 2;

// Иконка «Дезориентации»: точка и расходящиеся разорванные кольца импульса.
function disorientationIcon()
{
    const canvas = new Canvas(64, 64);
    const near = Canvas.color("#d9f7ff").slice(0, 3);
    const far = Canvas.color("#2f9fd0").slice(0, 3);
    const radii = [10, 17.5, 25];
    fillWhere(canvas, 32, 32, (px, py) =>
    {
        const dist = Math.hypot(px, py);
        if (dist <= 4)
        {
            return 0;
        }
        for (let i = 0; i < radii.length; i++)
        {
            const inRing = Math.abs(dist - radii[i]) <= 1.4;
            // Внешние кольца сильнее разорваны.
            const segments = 5 + i * 2;
            const phase = (Math.atan2(py, px) / TAU + 1 + i * 0.13) % (1 / segments) * segments;
            if (inRing && phase > 0.12 + i * 0.09)
            {
                return i / (radii.length - 1);
            }
        }
        return false;
    }, (t) => [...mix(near, far, t), 255]);
    canvas.outline(Canvas.color("#06131c"), true);
    return canvas;
}

// Иконка «Света живучести»: светящийся диск с лучами.
function vitalityIcon()
{
    const canvas = new Canvas(64, 64);
    const core = Canvas.color("#eafff1").slice(0, 3);
    const edge = Canvas.color("#37b98c").slice(0, 3);
    const rays = Canvas.color("#8fe9ff").slice(0, 3);
    for (let i = 0; i < 8; i++)
    {
        const angle = (i / 8) * TAU;
        canvas.fillCapsule(32 + Math.cos(angle) * 13, 32 + Math.sin(angle) * 13, 32 + Math.cos(angle) * 27, 32 + Math.sin(angle) * 27, 3.2, [...rays, 255]);
    }
    fillWhere(canvas, 32, 32, (px, py) => Math.hypot(px, py) <= 10.5, (t, px, py) => [...mix(core, edge, Math.hypot(px, py) / 10.5), 255]);
    canvas.outline(Canvas.color("#06131c"), true);
    return canvas;
}

// Кольцо импульса для fleck: белое, мягкие края, цвет задаёт FleckDef.
function pulseRing()
{
    const canvas = new Canvas(128, 128);
    fillWhere(canvas, 64, 64, (px, py) =>
    {
        const d = Math.abs(Math.hypot(px, py) - 52) / 9;
        return d < 1 ? Math.pow(1 - d, 1.6) : false;
    }, (alpha) => [255, 255, 255, Math.round(alpha * 255)]);
    return canvas;
}

// Кокон: продолговатый мешок в поперечные складки, внутри угадывается силуэт зверя.
function cocoon()
{
    const canvas = new Canvas(64, 64);
    const top = Canvas.color("#d6f2e4").slice(0, 3);
    const mid = Canvas.color("#86c2a0").slice(0, 3);
    const low = Canvas.color("#3d7256").slice(0, 3);
    const cx = 32;
    const cy = 34;
    const rx = 15;
    const ry = 22;
    fillWhere(canvas, cx, cy, (px, py) =>
    {
        // Кокон чуть отклонён вправо кверху.
        const d = Math.hypot((px - (py / ry) * 2.5) / rx, py / ry);
        return d > 1 ? false : d;
    }, (d, px, py) =>
    {
        const t = Math.max(0, Math.min(1, (py / ry + 1) / 2));
        let rgb = t < 0.5 ? mix(top, mid, t / 0.5) : mix(mid, low, (t - 0.5) / 0.5);
        const shine = Math.max(0, 1 - Math.hypot((px + 6) / 9, (py + 10) / 9));
        rgb = mix(rgb, [244, 255, 250], shine * 0.55);
        // Поперечные складки и утолщение к краю.
        const folds = 1 + 0.07 * Math.sin((py + 60) * 0.72) - 0.22 * Math.pow(d, 3);
        return [rgb[0] * folds, rgb[1] * folds, rgb[2] * folds, 255];
    });
    canvas.fillCapsule(30, 23, 35.5, 42, 7, [18, 46, 33, 120]);
    canvas.fillEllipse(35.5, 42.5, 4.2, 3.2, [18, 46, 33, 120]);
    drawVeins(canvas, [32.5, 19], [31, 47], PALETTES.normal, 3.2, 0.6);
    canvas.outline(Canvas.color("#0c1710"), true);
    return canvas;
}

// Все текстуры мода: путь относительно корня репозитория → готовый холст.
export function renderAll()
{
    const textures = [];

    // Иконка мода 128×128: тёмный круг, зверёк в профиль, светящиеся прожилки.
    const icon = new Canvas(128, 128);
    const inner = Canvas.color("#2a6146").slice(0, 3);
    const outer = Canvas.color("#0a1511").slice(0, 3);
    icon.fillEllipse(64, 64, 62, 62, null, (x, y) =>
    {
        const d = Math.hypot(x + 0.5 - 64, y + 0.5 - 64) / 62;
        return [...mix(inner, outer, d), 255];
    });
    icon.outline(Canvas.color("#74e9ff", 170), true);
    drawLumenlisk(icon, "east", PALETTES.normal, 11, 2.3, -4, -17);
    textures.push(["Textures/UI/Icons/ModIcon.png", icon]);

    // Люменлиск: три направления (запад — зеркальный восток), обычный и иссохший.
    for (const [direction, seed] of [["south", 12], ["east", 11], ["north", 13]])
    {
        const live = new Canvas(64, 64);
        drawLumenlisk(live, direction, PALETTES.normal, seed);
        textures.push([`Textures/Things/Pawn/Lumenlisk/Lumenlisk_${direction}.png`, live]);

        const dessicated = new Canvas(64, 64);
        drawLumenlisk(dessicated, direction, PALETTES.dessicated, seed);
        textures.push([`Textures/Things/Pawn/Lumenlisk/Dessicated_Lumenlisk_${direction}.png`, dessicated]);
    }

    textures.push(["Textures/UI/Commands/Lumenlisk_Disorientation.png", disorientationIcon()]);
    textures.push(["Textures/UI/Commands/Lumenlisk_VitalityLight.png", vitalityIcon()]);
    textures.push(["Textures/Things/Fleck/Lumenlisk_PulseRing.png", pulseRing()]);
    textures.push(["Textures/Things/Building/Lumenlisk/Cocoon.png", cocoon()]);

    return textures;
}

if (process.argv[1] === fileURLToPath(import.meta.url))
{
    for (const [path, canvas] of renderAll())
    {
        write(canvas, path);
    }
}
