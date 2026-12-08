# Увеличивает маленький спрайт, чтобы отдать его генератору изображений как референс (тот принимает не меньше 240 px).
# Квадратный исходник растягивается плавно (bicubic) на квадрат заданной стороны; фон — ровный цвет или прозрачный.
#   powershell -NoProfile -ExecutionPolicy Bypass -File Tools/sprites/upscale-reference.ps1 <исходный png> <итоговый png> [сторона=1024] [фон=#FF00FF или none]
# Итог одной строкой: <имя>: SxS; при ошибке — сообщение исключения и непустой код выхода.
param(
    [Parameter(Mandatory = $true)][string]$Source,
    [Parameter(Mandatory = $true)][string]$Destination,
    [int]$Size = 1024,
    [string]$Background = '#FF00FF'
)
Add-Type -AssemblyName System.Drawing
$image = [System.Drawing.Image]::FromFile($Source)
$bitmap = New-Object System.Drawing.Bitmap $Size, $Size
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.Clear([System.Drawing.Color]::Transparent)
if ($Background -ne 'none') {
    $graphics.Clear([System.Drawing.ColorTranslator]::FromHtml($Background))
}
$graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$graphics.DrawImage($image, 0, 0, $Size, $Size)
$bitmap.Save($Destination, [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose()
$bitmap.Dispose()
$image.Dispose()
Write-Output ("{0}: {1}x{2}" -f (Split-Path $Destination -Leaf), $Size, $Size)
