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

// Окрас дикого зверя — им рисуются прожилки кокона. Спрайты зверя перекрашивает Tools/sprites/recolor-sprite.mjs.
const WILD_PALETTE = {
    top: "#3f8a5c",
    body: "#2f6a45",
    bottom: "#1f452d",
    belly: "#82c494",
    hi: "#74c48f",
    vein: "#8df0ff",
    glow: "#48c4f0",
    plate: "#c8f6ee",
    outline: "#0c1710",
};

const rgb = (hex) => Canvas.color(hex).slice(0, 3);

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
    veins(canvas, [32.5 * scale, 19 * scale], [31 * scale, 47 * scale], 3.2 * scale, 0.6 * scale, WILD_PALETTE, 60);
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
