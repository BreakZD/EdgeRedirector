param(
    [Parameter(Mandatory=$true)][string]$SourceImage,
    [string]$OutIco = 'assets\EdgeRedirector.ico',
    [string]$OutPng = 'assets\icon-256.png',
    [string]$PreviewPng = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param([float]$X, [float]$Y, [float]$W, [float]$H, [float]$R)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $R * 2.0
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $W - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $W - $d, $Y + $H - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $H - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-FluentIconBitmap {
    param([System.Drawing.Image]$Src, [int]$Size)
    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = if ($Size -ge 64) { [float]($Size * 0.02) } else { 0.0 }
        $w = [float]$Size - ($pad * 2.0)
        $r = [float]($w * 0.22)
        $clip = New-RoundedRectPath -X $pad -Y $pad -W $w -H $w -R $r
        $g.SetClip($clip)

        # Slightly zoom in (1.03x) to avoid any edge artifact from JPEG compression
        $margin = [float]($Src.Width * 0.015)
        $srcRect = New-Object System.Drawing.RectangleF($margin, $margin, ($Src.Width - $margin * 2.0), ($Src.Height - $margin * 2.0))
        $dstRect = New-Object System.Drawing.RectangleF($pad, $pad, $w, $w)
        $g.DrawImage($Src, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)

        $g.ResetClip()

        # Subtle translucent inner glass highlight border for Fluent crispness on Dark/Light modes
        if ($Size -ge 32) {
            $penW = [Math]::Max(1.0, [float]($Size * 0.012))
            $inset = $pad + ($penW * 0.5)
            $borderPath = New-RoundedRectPath -X $inset -Y $inset -W ($w - $penW) -H ($w - $penW) -R ($r - $penW * 0.5)
            $penColor = [System.Drawing.Color]::FromArgb(72, 255, 255, 255)
            $pen = New-Object System.Drawing.Pen($penColor, $penW)
            $g.DrawPath($pen, $borderPath)
            $pen.Dispose()
            $borderPath.Dispose()
        }

        $clip.Dispose()
    }
    finally {
        $g.Dispose()
    }
    return $bmp
}

$srcFull = [System.IO.Path]::GetFullPath($SourceImage)
$icoFull = [System.IO.Path]::GetFullPath($OutIco)
$pngFull = [System.IO.Path]::GetFullPath($OutPng)

New-Item -ItemType Directory -Path (Split-Path -Parent $icoFull) -Force | Out-Null
New-Item -ItemType Directory -Path (Split-Path -Parent $pngFull) -Force | Out-Null

$srcImg = [System.Drawing.Image]::FromFile($srcFull)
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngBytesList = @()
$previewBitmaps = @{}

try {
    foreach ($s in $sizes) {
        $bmp = Render-FluentIconBitmap -Src $srcImg -Size $s
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $bytes = $ms.ToArray()
        $ms.Dispose()
        $pngBytesList += ,$bytes

        if ($s -eq 256) {
            [System.IO.File]::WriteAllBytes($pngFull, $bytes)
        }
        if ($s -in @(16, 32, 48, 64, 256)) {
            $previewBitmaps[$s] = $bmp
        } else {
            $bmp.Dispose()
        }
    }

    # Write standard PNG-in-ICO container (supported natively by Windows Vista/7/8/10/11 & csc.exe /win32icon)
    $fs = New-Object System.IO.FileStream($icoFull, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        $bw.Write([uint16]0)                 # Reserved
        $bw.Write([uint16]1)                 # Type: 1 = icon
        $bw.Write([uint16]$sizes.Count)      # Image count

        $offset = 6 + (16 * $sizes.Count)
        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $sz = $sizes[$i]
            $dimByte = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
            $dataLen = $pngBytesList[$i].Length
            $bw.Write($dimByte)              # Width
            $bw.Write($dimByte)              # Height
            $bw.Write([byte]0)               # Palette count
            $bw.Write([byte]0)               # Reserved
            $bw.Write([uint16]1)             # Color planes
            $bw.Write([uint16]32)            # Bits per pixel
            $bw.Write([uint32]$dataLen)      # Image data size
            $bw.Write([uint32]$offset)       # Offset
            $offset += $dataLen
        }

        for ($i = 0; $i -lt $sizes.Count; $i++) {
            $bw.Write($pngBytesList[$i])
        }
    }
    finally {
        $bw.Dispose()
        $fs.Dispose()
    }

    if (-not [string]::IsNullOrWhiteSpace($PreviewPng)) {
        $prevFull = [System.IO.Path]::GetFullPath($PreviewPng)
        New-Item -ItemType Directory -Path (Split-Path -Parent $prevFull) -Force | Out-Null
        $sheet = New-Object System.Drawing.Bitmap(960, 340, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $sg = [System.Drawing.Graphics]::FromImage($sheet)
        try {
            $sg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $sg.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
            $sg.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(248, 249, 251))), 0, 0, 480, 340)
            $sg.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(31, 31, 31))), 480, 0, 480, 340)

            $font = New-Object System.Drawing.Font('Segoe UI', 9)
            $darkBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(40, 44, 52))
            $lightBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 232, 238))
            $sg.DrawString('Light Mode Preview (256 / 64 / 48 / 32 / 16)', $font, $darkBrush, 20, 14)
            $sg.DrawString('Dark Mode Preview (256 / 64 / 48 / 32 / 16)', $font, $lightBrush, 500, 14)

            $drawSizes = @(256, 64, 48, 32, 16)
            $xOffsets = @(20, 290, 366, 422, 456)
            for ($p = 0; $p -lt 2; $p++) {
                $baseX = $p * 480
                $txtBrush = if ($p -eq 0) { $darkBrush } else { $lightBrush }
                for ($i = 0; $i -lt $drawSizes.Count; $i++) {
                    $sz = $drawSizes[$i]
                    $dx = $baseX + $xOffsets[$i]
                    $dy = 56 + [int]((256 - $sz) / 2)
                    $sg.DrawImage($previewBitmaps[$sz], [int]$dx, [int]$dy, $sz, $sz)
                    $sg.DrawString("$sz", $font, $txtBrush, [float]$dx, 316)
                }
            }
            $sheet.Save($prevFull, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally {
            $sg.Dispose()
            $sheet.Dispose()
        }
    }
}
finally {
    foreach ($k in $previewBitmaps.Keys) { $previewBitmaps[$k].Dispose() }
    $srcImg.Dispose()
}

Write-Host "Created: $icoFull ($((Get-Item $icoFull).Length) bytes)"
Write-Host "Created: $pngFull ($((Get-Item $pngFull).Length) bytes)"
