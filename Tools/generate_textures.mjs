// Генератор текстур мода: иконка мода, кокон, иконки способностей и гизмо, текстуры для флеков. Спрайты зверя
// (Things/Pawn/Lumenlisk) в репозитории готовые — их строят скрипты в Tools/sprites/, генератор их не перезаписывает.
// Запуск: node Tools/generate_textures.mjs — пишет PNG в Textures/ относительно корня репозитория.
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { Canvas, mix, readPng } from "./png.mjs";

const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..");

// Суффикс мода в именах всех его текстур: Lumenlisk_<имя>_3b7817. Игра ищет текстуру по пути во всех
// загруженных модах и берёт первую найденную, поэтому путь должен быть уникальным среди модов.
// Те же пути — в дефах, About/About.xml и CompLumenlisk.CocoonGizmoIcon.
const SUFFIX = "3b7817";

const PALETTES = {
    wild: {
        top: "#3f8a5c",
        body: "#2f6a45",
        bottom: "#1f452d",
        belly: "#82c494",
        hi: "#74c48f",
        vein: "#8df0ff",
        glow: "#48c4f0",
        plate: "#c8f6ee",
        outline: "#0c1710",
    },
    // Одомашненный вид светлее и голубее, прожилки ярче.
    domestic: {
        top: "#3f9a96",
        body: "#2f7a74",
        bottom: "#1f5652",
        belly: "#b0e9dc",
        hi: "#7fe0d2",
        vein: "#a6fff0",
        glow: "#40f0cf",
        plate: "#f0fffb",
        outline: "#0a1a18",
    },
    dessicated: {
        top: "#a8a896",
        body: "#8f8f7c",
        bottom: "#6d6d5e",
        belly: "#c2c2ab",
        hi: "#b6b6a2",
        vein: "#7d7d6c",
        glow: "#7d7d6c",
        plate: "#d8d8c6",
        outline: "#2a2a22",
    },
    domesticDessicated: {
        top: "#a3aaa2",
        body: "#89928a",
        bottom: "#676f68",
        belly: "#bcc6bd",
        hi: "#b2bcb3",
        vein: "#747d76",
        glow: "#747d76",
        plate: "#d4ddd6",
        outline: "#252d28",
    },
};

// Спрайт зверя рисуется в сетке 64×64 на холсте в 4 раза крупнее, затем уменьшается до 128×128 —
// так края получаются сглаженными без отдельных антиалиасинг-проходов.
const GRID = 64;
const SUPERSAMPLE = 4;
const SPRITE = GRID * 2;

const rgb = (hex) => Canvas.color(hex).slice(0, 3);
const clamp01 = (value) => Math.max(0, Math.min(1, value));

// Сглаженная кривая по опорным точкам (Catmull-Rom) — линия хребта от кончика хвоста к шее.
function sampleSpine(points, count = 240)
{
    const out = [];
    const last = points.length - 1;
    for (let i = 0; i < count; i++)
    {
        const u = (i / (count - 1)) * last;
        const k = Math.min(last - 1, Math.floor(u));
        const f = u - k;
        const p0 = points[Math.max(0, k - 1)], p1 = points[k], p2 = points[k + 1], p3 = points[Math.min(last, k + 2)];
        out.push([0, 1].map((c) => 0.5 * (2 * p1[c] + (-p0[c] + p2[c]) * f
            + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * f * f
            + (-p0[c] + 3 * p1[c] - 3 * p2[c] + p3[c]) * f * f * f)));
    }
    return out;
}

// Радиус тела в точке t: кусочно-линейная интерполяция по опорным точкам [t, радиус].
function radiusAt(keys, t)
{
    for (let i = 1; i < keys.length; i++)
    {
        if (t <= keys[i][0])
        {
            const [t0, r0] = keys[i - 1], [t1, r1] = keys[i];
            return r0 + (r1 - r0) * ((t - t0) / (t1 - t0));
        }
    }
    return keys[keys.length - 1][1];
}

// Тело-«труба» вокруг хребта: для каждого пикселя ищется ближайшая точка кривой; цвет задаёт
// callback(t, s, x, y), где s — смещение от хребта в долях радиуса со знаком (−1…1).
function paintTube(canvas, s, spine, radiusKeys, colorAt)
{
    const samples = sampleSpine(spine).map(([x, y]) => [x * s, y * s]);
    const n = samples.length;
    const step = 4;
    for (let py = 0; py < canvas.height; py++)
    {
        for (let px = 0; px < canvas.width; px++)
        {
            const x = px + 0.5, y = py + 0.5;
            let best = 0, bestD = Infinity;
            for (let i = 0; i < n; i += step)
            {
                const d = (samples[i][0] - x) ** 2 + (samples[i][1] - y) ** 2;
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            for (let i = Math.max(0, best - step); i <= Math.min(n - 1, best + step); i++)
            {
                const d = (samples[i][0] - x) ** 2 + (samples[i][1] - y) ** 2;
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            const t = best / (n - 1);
            const r = radiusAt(radiusKeys, t) * s;
            if (bestD > r * r)
            {
                continue;
            }
            const a = samples[Math.max(0, best - 1)], b = samples[Math.min(n - 1, best + 1)];
            const tx = b[0] - a[0], ty = b[1] - a[1];
            const len = Math.hypot(tx, ty) || 1;
            const offset = ((x - samples[best][0]) * (-ty / len) + (y - samples[best][1]) * (tx / len)) / r;
            canvas.set(px, py, colorAt(t, offset, x / s, y / s));
        }
    }
}

// Чешуя: тёмные поперечные полосы, блик и светлое брюхо. Для профиля s > 0 — брюхо, для видов
// спереди и сзади s — смещение влево/вправо от хребта, блик идёт по центру спины.
function scaleShading(p, profile)
{
    const top = rgb(p.top), body = rgb(p.body), bottom = rgb(p.bottom), belly = rgb(p.belly), hi = rgb(p.hi);
    return (t, s, x, y) =>
    {
        // Редкие неровные тёмные полосы — узор чешуи, а не кольца сегментов.
        const bands = clamp01((Math.sin(t * Math.PI * 9 + 0.8 + Math.sin(t * 9) * 0.7) - 0.35) / 0.65);
        let color;
        if (profile)
        {
            const u = (s + 1) / 2;
            color = u < 0.3 ? mix(top, body, u / 0.3) : mix(body, bottom, (u - 0.3) / 0.7);
            if (u > 0.7)
            {
                color = mix(color, belly, ((u - 0.7) / 0.3) * 0.8);
            }
            color = mix(color, hi, Math.exp(-(((s + 0.45) / 0.2) ** 2)) * 0.35);
            if (u < 0.65)
            {
                color = color.map((channel) => channel * (1 - 0.16 * bands * (1 - u / 0.65)));
            }
        }
        else
        {
            const edge = Math.min(1, Math.abs(s));
            color = mix(body, bottom, edge ** 1.5 * 0.85);
            color = mix(color, hi, Math.exp(-((s / 0.22) ** 2)) * 0.3);
            color = color.map((channel) => channel * (1 - 0.15 * bands * (1 - edge * 0.5)));
        }
        // Рябь чешуи и редкие блики на ней.
        const ripple = (Math.sin(x * 2.1 + y * 0.6) + Math.cos(y * 2.7 - x * 0.4)) * 3;
        const glint = Math.max(0, Math.sin(x * 3.3 + Math.sin(y * 2.2)) * Math.sin(y * 3.9 + x * 0.7)) ** 4 * 16;
        return [color[0] + ripple + glint, color[1] + ripple + glint, color[2] + ripple + glint * 0.6, 255];
    };
}

// Голова: эллипс с окраской — профиль с тёмным верхом и светлой челюстью, анфас — светлый центр.
function fillHead(canvas, s, p, cx, cy, rx, ry, profile)
{
    const top = rgb(p.top), body = rgb(p.body), belly = rgb(p.belly), hi = rgb(p.hi);
    canvas.fillEllipse(cx * s, cy * s, rx * s, ry * s, null, (x, y) =>
    {
        let color;
        if (profile)
        {
            const u = clamp01((y / s - (cy - ry)) / (2 * ry));
            color = u < 0.45 ? mix(top, body, u / 0.45) : mix(body, belly, ((u - 0.45) / 0.55) * 0.7);
        }
        else
        {
            const d = Math.min(1, Math.hypot((x / s - cx) / rx, (y / s - cy) / ry));
            color = mix(mix(body, top, d * 0.8), hi, Math.exp(-((d / 0.4) ** 2)) * 0.4);
        }
        return [color[0], color[1], color[2], 255];
    });
}

// Ромб — вибрационная пластина вместо глаза.
function plate(canvas, s, x, y, w, h, p)
{
    canvas.fillPolygon([[x, y - h], [x + w, y], [x, y + h], [x - w, y]].map((point) => [point[0] * s, point[1] * s]), rgb(p.plate));
}

// Прожилки: точки вдоль линии с ореолом, в пикселях готового спрайта; точки разного размера,
// чтобы линия не читалась как ровный пунктир.
function veins(canvas, a, b, spacing, radius, p, glowAlpha = 90)
{
    const core = rgb(p.vein), halo = [...rgb(p.glow), glowAlpha];
    const count = Math.max(1, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / spacing));
    for (let k = 0; k <= count; k++)
    {
        const t = k / count;
        const size = radius * (0.75 + 0.5 * ((k * 7) % 3) / 2);
        canvas.glowDot(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, size, core, halo);
    }
}

// Точки вдоль спины: линия хребта, смещённая к спине на долю радиуса.
function dorsalLine(spine, radiusKeys, offset, from, to, count, k)
{
    const samples = sampleSpine(spine);
    const points = [];
    for (let i = 0; i <= count; i++)
    {
        const t = from + ((to - from) * i) / count;
        const index = Math.round(t * (samples.length - 1));
        const a = samples[Math.max(0, index - 1)], b = samples[Math.min(samples.length - 1, index + 1)];
        const tx = b[0] - a[0], ty = b[1] - a[1];
        const len = Math.hypot(tx, ty) || 1;
        const r = radiusAt(radiusKeys, t);
        points.push([samples[index][0] - (ty / len) * r * offset, samples[index][1] + (tx / len) * r * offset]);
    }
    return points.map((point) => point.map((value) => value * k));
}

// ===== Ракурсы. Ось x — вправо, y — вниз; хвост к зрителю при виде сзади, морда анфас — при виде спереди. =====

const EAST = {
    spine: [[5.0, 41.8], [9.5, 39.2], [14.5, 42.4], [20.5, 38.6], [27.0, 40.6], [33.5, 37.6], [39.5, 36.4], [43.5, 35.4]],
    radius: [[0, 0.3], [0.1, 0.9], [0.3, 1.7], [0.55, 2.6], [0.8, 2.6], [1, 2.0]],
};

// Сзади тело у бёдер самое широкое и сужается к дальнему концу, голова сверху маленькая.
const NORTH = {
    spine: [[35.0, 58.6], [37.2, 55.4], [33.8, 52.0], [30.2, 49.0], [32.4, 45.6], [32.0, 42.0], [32.0, 37.5], [32.0, 33.0], [32.0, 30.2]],
    radius: [[0, 0.3], [0.1, 0.9], [0.3, 2.2], [0.5, 4.4], [0.75, 3.4], [0.92, 2.4], [1, 2.2]],
};

// Спереди морда к зрителю самая крупная, тело за ней быстро сужается.
const SOUTH = {
    spine: [[47.0, 17.6], [44.0, 20.4], [39.5, 22.8], [34.5, 26.2], [30.6, 31.0], [30.2, 35.0], [32.0, 38.0]],
    radius: [[0, 0.3], [0.08, 0.8], [0.2, 1.3], [0.4, 1.9], [0.65, 2.8], [0.85, 3.3], [1, 3.6]],
};

function drawEast(canvas, s, p)
{
    const outline = rgb(p.outline);
    paintTube(canvas, s, EAST.spine, EAST.radius, scaleShading(p, true));
    fillHead(canvas, s, p, 46.6, 34.6, 4.6, 2.7, true);
    fillHead(canvas, s, p, 51.2, 34.9, 2.9, 1.8, true);
    canvas.fillCapsule(53.4 * s, 35.2 * s, 48.2 * s, 35.9 * s, 0.45 * s, outline);
    canvas.fillEllipse(52.8 * s, 33.8 * s, 0.32 * s, 0.32 * s, outline);
    plate(canvas, s, 45.3, 33.4, 1.0, 0.65, p);
}

function drawNorth(canvas, s, p)
{
    paintTube(canvas, s, NORTH.spine, NORTH.radius, scaleShading(p, false));
    fillHead(canvas, s, p, 32.0, 26.6, 3.1, 2.9, false);
    plate(canvas, s, 32.0, 24.4, 0.9, 0.55, p);
    plate(canvas, s, 30.1, 26.6, 0.65, 0.45, p);
    plate(canvas, s, 33.9, 26.6, 0.65, 0.45, p);
}

function drawSouth(canvas, s, p)
{
    const outline = rgb(p.outline);
    paintTube(canvas, s, SOUTH.spine, SOUTH.radius, scaleShading(p, false));
    fillHead(canvas, s, p, 32.0, 42.2, 4.7, 4.0, false);
    fillHead(canvas, s, p, 32.0, 45.9, 3.2, 2.5, false);
    canvas.fillCapsule(29.9 * s, 46.5 * s, 32.0 * s, 47.2 * s, 0.45 * s, outline);
    canvas.fillCapsule(32.0 * s, 47.2 * s, 34.1 * s, 46.5 * s, 0.45 * s, outline);
    canvas.fillEllipse(30.9 * s, 46.1 * s, 0.3 * s, 0.3 * s, outline);
    canvas.fillEllipse(33.1 * s, 46.1 * s, 0.3 * s, 0.3 * s, outline);
    plate(canvas, s, 29.5, 40.8, 1.0, 0.65, p);
    plate(canvas, s, 34.5, 40.8, 1.0, 0.65, p);
}

const DRAWS = { east: drawEast, north: drawNorth, south: drawSouth };

// Прожилки готового спрайта (размеры — в пикселях спрайта 128×128, умножаются на scale): вдоль спины и на голове.
function addGlow(canvas, direction, p, scale = 1)
{
    const k = SPRITE / GRID * scale;
    const dried = p.glow === p.vein;
    const halo = dried ? 0 : 90;
    const radius = (dried ? 0.5 : 0.55) * scale;
    const line = (points, spacing) =>
    {
        for (let i = 0; i < points.length - 1; i++) veins(canvas, points[i], points[i + 1], spacing * scale, radius, p, halo);
    };
    if (direction === "east")
    {
        line(dorsalLine(EAST.spine, EAST.radius, -0.55, 0.1, 0.97, 10, k), 2.6);
        line(dorsalLine(EAST.spine, EAST.radius, 0.25, 0.3, 0.95, 7, k), 3.4);
        const [a, b] = [[44.0, 32.5], [49.6, 32.4]].map((point) => point.map((value) => value * k));
        veins(canvas, a, b, 2.6 * scale, radius, p, halo);
    }
    else if (direction === "north")
    {
        line(dorsalLine(NORTH.spine, NORTH.radius, 0, 0.1, 0.98, 12, k), 2.6);
        const [a, b] = [[32.0, 27.6], [32.0, 30.4]].map((point) => point.map((value) => value * k));
        veins(canvas, a, b, 2.6 * scale, radius, p, halo);
    }
    else
    {
        line(dorsalLine(SOUTH.spine, SOUTH.radius, 0, 0.08, 0.97, 10, k), 2.6);
        const [a, b] = [[28.6, 38.8], [30.1, 36.6]].map((point) => point.map((value) => value * k));
        const [c, d] = [[35.4, 38.8], [33.9, 36.6]].map((point) => point.map((value) => value * k));
        veins(canvas, a, b, 2.6 * scale, radius, p, halo);
        veins(canvas, c, d, 2.6 * scale, radius, p, halo);
    }
}

// Готовый спрайт 128×128 на клетку drawSize 1,1 (scale = 1): тело и голова с четырёхкратным запасом,
// уменьшение, обводка, свечение. Взрослый зверь рисуется в 2,2 клетки — ему нужен спрайт 256×256
// (scale = 2), иначе те же пиксели растягиваются вдвое и края становятся крупными.
function renderLizard(direction, palette, scale = 1)
{
    const big = new Canvas(GRID * SUPERSAMPLE * scale, GRID * SUPERSAMPLE * scale);
    DRAWS[direction](big, SUPERSAMPLE * scale, palette);
    const sprite = big.downsample(SUPERSAMPLE / 2);
    for (let pass = 0; pass < scale; pass++) sprite.outlineSmooth(rgb(palette.outline));
    addGlow(sprite, direction, palette, scale);
    return sprite;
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
    const near = rgb("#d9f7ff");
    const far = rgb("#2f9fd0");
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
    canvas.outline(rgb("#06131c"), true);
    return canvas;
}

// Иконка «Света живучести»: светящийся диск с лучами.
function vitalityIcon()
{
    const canvas = new Canvas(64, 64);
    const core = rgb("#eafff1");
    const edge = rgb("#37b98c");
    const rays = rgb("#8fe9ff");
    for (let i = 0; i < 8; i++)
    {
        const angle = (i / 8) * TAU;
        canvas.fillCapsule(32 + Math.cos(angle) * 13, 32 + Math.sin(angle) * 13, 32 + Math.cos(angle) * 27, 32 + Math.sin(angle) * 27, 3.2, [...rays, 255]);
    }
    fillWhere(canvas, 32, 32, (px, py) => Math.hypot(px, py) <= 10.5, (t, px, py) => [...mix(core, edge, Math.hypot(px, py) / 10.5), 255]);
    canvas.outline(rgb("#06131c"), true);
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

// Мягкое пятно для вспышек и пылинок: белое, цвет задаёт FleckDef.
function softGlow()
{
    const canvas = new Canvas(128, 128);
    fillWhere(canvas, 64, 64, (px, py) =>
    {
        const d = Math.hypot(px, py) / 62;
        return d < 1 ? Math.pow(1 - d, 2.2) : false;
    }, (alpha) => [255, 255, 255, Math.round(alpha * 255)]);
    return canvas;
}

// Кокон: продолговатый мешок в поперечные складки, внутри угадывается силуэт зверя.
function cocoon(scale = 1)
{
    const canvas = new Canvas(Math.round(64 * scale), Math.round(64 * scale));
    const top = rgb("#d6f2e4");
    const mid = rgb("#86c2a0");
    const low = rgb("#3d7256");
    const cx = 32 * scale;
    const cy = 34 * scale;
    const rx = 15 * scale;
    const ry = 22 * scale;
    fillWhere(canvas, cx, cy, (px, py) =>
    {
        // Кокон чуть отклонён вправо кверху.
        const d = Math.hypot((px - (py / ry) * 2.5 * scale) / rx, py / ry);
        return d > 1 ? false : d;
    }, (d, px, py) =>
    {
        const t = Math.max(0, Math.min(1, (py / ry + 1) / 2));
        let color = t < 0.5 ? mix(top, mid, t / 0.5) : mix(mid, low, (t - 0.5) / 0.5);
        const shine = Math.max(0, 1 - Math.hypot((px + 6 * scale) / (9 * scale), (py + 10 * scale) / (9 * scale)));
        color = mix(color, [244, 255, 250], shine * 0.55);
        // Поперечные складки и утолщение к краю.
        const folds = 1 + 0.07 * Math.sin((py / scale + 60) * 0.72) - 0.22 * Math.pow(d, 3);
        return [color[0] * folds, color[1] * folds, color[2] * folds, 255];
    });
    canvas.fillCapsule(30 * scale, 23 * scale, 35.5 * scale, 42 * scale, 7 * scale, [18, 46, 33, 120]);
    canvas.fillEllipse(35.5 * scale, 42.5 * scale, 4.2 * scale, 3.2 * scale, [18, 46, 33, 120]);
    veins(canvas, [32.5 * scale, 19 * scale], [31 * scale, 47 * scale], 3.2 * scale, 0.6 * scale, PALETTES.wild, 60);
    canvas.outlineSmooth(rgb("#0c1710"));
    return canvas;
}

// Иконка гизмо «Свернуться в кокон»: кокон со свечением на тёмном круге.
function formCocoonIcon()
{
    const canvas = new Canvas(64, 64);
    const inner = rgb("#1f5a48");
    const outer = rgb("#0a1511");
    canvas.fillEllipse(32, 32, 31, 31, null, (x, y) =>
    {
        const d = Math.hypot(x + 0.5 - 32, y + 0.5 - 32) / 31;
        return [...mix(inner, outer, d), 255];
    });
    canvas.outline(rgb("#74e9ff", 170), true);
    canvas.blit(cocoon(0.92), 3, 3);
    return canvas;
}

// Границы пикселей картинки с прозрачностью не ниже threshold: { x0, y0, x1, y1 }.
function opaqueBounds(image, threshold)
{
    let x0 = image.width, y0 = image.height, x1 = -1, y1 = -1;
    for (let y = 0; y < image.height; y++)
    {
        for (let x = 0; x < image.width; x++)
        {
            if (image.data[(y * image.width + x) * 4 + 3] < threshold) continue;
            x0 = Math.min(x0, x);
            y0 = Math.min(y0, y);
            x1 = Math.max(x1, x);
            y1 = Math.max(y1, y);
        }
    }
    return { x0, y0, x1, y1 };
}

// Все текстуры мода: путь относительно корня репозитория → готовый холст.
export function renderAll()
{
    const textures = [];

    // Иконка мода 128×128: тёмный круг и зверь с бокового спрайта. На спрайте зверь стоит не по центру картинки —
    // иконка ставит в центр круга центр его силуэта и вписывает силуэт в круг.
    const icon = new Canvas(128, 128);
    const inner = rgb("#2a6146").slice(0, 3);
    const outer = rgb("#0a1511").slice(0, 3);
    icon.fillEllipse(64, 64, 62, 62, null, (x, y) =>
    {
        const d = Math.hypot(x + 0.5 - 64, y + 0.5 - 64) / 62;
        return [...mix(inner, outer, d), 255];
    });
    icon.outline(rgb("#74e9ff", 170), true);
    const beast = readPng(join(ROOT, `Textures/Things/Pawn/Lumenlisk/Lumenlisk_${SUFFIX}_east.png`));
    const bounds = opaqueBounds(beast, 32);
    const iconScale = Math.min(1, 116 / (bounds.x1 - bounds.x0 + 1), 116 / (bounds.y1 - bounds.y0 + 1));
    icon.blitScaled(beast, iconScale, 64 - (bounds.x0 + bounds.x1 + 1) / 2 * iconScale + beast.width / 2 * iconScale,
        64 - (bounds.y0 + bounds.y1 + 1) / 2 * iconScale + beast.height / 2 * iconScale);
    textures.push([`Textures/UI/Icons/Lumenlisk_ModIcon_${SUFFIX}.png`, icon]);

    // Спрайты зверя Things/Pawn/Lumenlisk — готовые файлы: Tools/sprites/prepare-sprite.mjs, top-view.mjs
    // и recolor-sprite.mjs. Генератор их не пишет.

    textures.push([`Textures/UI/Commands/Lumenlisk_Disorientation_${SUFFIX}.png`, disorientationIcon()]);
    textures.push([`Textures/UI/Commands/Lumenlisk_VitalityLight_${SUFFIX}.png`, vitalityIcon()]);
    textures.push([`Textures/UI/Commands/Lumenlisk_FormCocoon_${SUFFIX}.png`, formCocoonIcon()]);
    textures.push([`Textures/Things/Fleck/Lumenlisk_PulseRing_${SUFFIX}.png`, pulseRing()]);
    textures.push([`Textures/Things/Fleck/Lumenlisk_SoftGlow_${SUFFIX}.png`, softGlow()]);
    textures.push([`Textures/Things/Building/Lumenlisk/Lumenlisk_Cocoon_${SUFFIX}.png`, cocoon()]);

    return textures;
}

if (process.argv[1] === fileURLToPath(import.meta.url))
{
    for (const [path, canvas] of renderAll())
    {
        write(canvas, path);
    }
}
