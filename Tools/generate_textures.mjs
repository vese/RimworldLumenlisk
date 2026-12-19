// Генератор текстур мода: иконка мода, гизмо кокона и текстуры для флеков. Спрайты зверя (Things/Pawn/Lumenlisk), кокон
// (Things/Building/Lumenlisk) и иконки способностей «Дезориентация» и «Свет живучести» (UI/Commands) в репозитории
// готовые — кадры генератора изображений; генератор их не перезаписывает, а иконку мода и гизмо кокона собирает из
// готовых спрайтов. Как перерисовать готовые файлы — README, раздел «Текстуры».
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

// Цвет по HTML-записи — все четыре компонента: контур с альфой терялся, когда rgb() отбрасывал четвёртый.
const rgb = (hex, alpha = 255) => Canvas.color(hex, alpha);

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

// Тёмно-зелёный круг с бирюзовой каймой — подложка иконки мода и гизмо кокона.
function darkCircle(size)
{
    const canvas = new Canvas(size, size);
    const radius = size / 2 - 2;
    const inner = rgb("#2a6146"), outer = rgb("#0a1511");
    canvas.fillEllipse(size / 2, size / 2, radius, radius, null, (x, y) =>
    {
        const d = Math.hypot(x + 0.5 - size / 2, y + 0.5 - size / 2) / radius;
        return mix(inner, outer, d);
    });
    canvas.outline(rgb("#74e9ff", 170), true);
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

// Кладёт картинку на холст так, чтобы центр её силуэта попал в точку (cx, cy), а силуэт целиком вписался в
// квадрат side×side вокруг этой точки.
function fitCentered(canvas, image, side, cx, cy)
{
    const bounds = opaqueBounds(image, 32);
    const scale = Math.min(side / (bounds.x1 - bounds.x0 + 1), side / (bounds.y1 - bounds.y0 + 1));
    canvas.blitScaled(image, scale, cx - (bounds.x0 + bounds.x1 + 1) / 2 * scale + image.width / 2 * scale,
        cy - (bounds.y0 + bounds.y1 + 1) / 2 * scale + image.height / 2 * scale);
}

// Иконка гизмо «Свернуться в кокон»: текстура кокона на тёмном круге.
function formCocoonIcon()
{
    const canvas = darkCircle(64);
    fitCentered(canvas, readPng(join(ROOT, `Textures/Things/Building/Lumenlisk/Lumenlisk_Cocoon_${SUFFIX}.png`)), 56, 32, 32);
    return canvas;
}

// Все текстуры мода: путь относительно корня репозитория → готовый холст.
export function renderAll()
{
    const textures = [];

    // Иконка мода 128×128: тёмный круг и зверь с бокового спрайта.
    const icon = darkCircle(128);
    fitCentered(icon, readPng(join(ROOT, `Textures/Things/Pawn/Lumenlisk/Lumenlisk_${SUFFIX}_east.png`)), 116, 64, 64);
    textures.push([`Textures/UI/Icons/Lumenlisk_ModIcon_${SUFFIX}.png`, icon]);

    // Спрайты зверя Things/Pawn/Lumenlisk, кокон Things/Building/Lumenlisk и иконки способностей UI/Commands — готовые
    // файлы, генератор их не пишет.

    textures.push([`Textures/UI/Commands/Lumenlisk_FormCocoon_${SUFFIX}.png`, formCocoonIcon()]);
    textures.push([`Textures/Things/Fleck/Lumenlisk_PulseRing_${SUFFIX}.png`, pulseRing()]);
    textures.push([`Textures/Things/Fleck/Lumenlisk_SoftGlow_${SUFFIX}.png`, softGlow()]);

    return textures;
}

if (process.argv[1] === fileURLToPath(import.meta.url))
{
    for (const [path, canvas] of renderAll())
    {
        write(canvas, path);
    }
}
