<#
Writes a reading-size copy of every PNG in a folder, for agents that Read screenshots. A render's shots are about
1911x1137, which costs ~2.9k tokens each and stays in the context for every later step; at 1000 wide, about 0.8k.
The full-size shots stay where they are (the designer reads them for fine text): the copies go in <folder>\read\.
Copies that are already newer than their source are skipped. Prints one line: count, megapixels before and after.

  .\tools\shots-to-read.ps1 <folder> [-Width 1000]
#>
param([Parameter(Mandatory)][string]$Folder, [int]$Width = 1000)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$Folder = (Resolve-Path -LiteralPath $Folder).Path
$out = Join-Path $Folder "read"
New-Item -ItemType Directory -Force $out | Out-Null
$count = 0; $skipped = 0; $before = 0.0; $after = 0.0
foreach ($f in Get-ChildItem -LiteralPath $Folder -Filter *.png -File) {
    $dest = Join-Path $out $f.Name
    $src = [Drawing.Image]::FromFile($f.FullName)
    try {
        $w = [Math]::Min($Width, $src.Width)
        $h = [int][Math]::Round($src.Height * $w / $src.Width)
        $before += $src.Width * $src.Height / 1e6
        $after += $w * $h / 1e6
        $count++
        if ((Test-Path -LiteralPath $dest) -and (Get-Item -LiteralPath $dest).LastWriteTimeUtc -ge $f.LastWriteTimeUtc) {
            $old = [Drawing.Image]::FromFile($dest)
            $same = $old.Width -eq $w
            $old.Dispose()
            if ($same) { $skipped++; continue }
        }
        $bmp = New-Object Drawing.Bitmap $w, $h
        try {
            $g = [Drawing.Graphics]::FromImage($bmp)
            try {
                $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
                $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.DrawImage($src, 0, 0, $w, $h)
            }
            finally { $g.Dispose() }
            $bmp.Save($dest, [Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $bmp.Dispose() }
    }
    finally { $src.Dispose() }
}
"{0} shots to {1} ({2} already up to date): {3:N1} MP before, {4:N1} MP after, Width {5}" -f $count, $out, $skipped, $before, $after, $Width
