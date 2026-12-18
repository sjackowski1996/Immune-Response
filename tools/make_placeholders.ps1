# Generates the placeholder pixel sprites in assets/sprites.
# Replace any PNG with real art (Aseprite / PixelLab) using the same file name.
# Usage: powershell -ExecutionPolicy Bypass -File tools/make_placeholders.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\assets\sprites'
New-Item -ItemType Directory -Force $out | Out-Null

# Shared palette (keep in sync with docs/palette.md)
$pal = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
$pal['o'] = '#241133'  # outline (dark plum), also used by the vector map art
$pal['g'] = '#6fd64a'  # germ green
$pal['G'] = '#c6ff8a'  # germ highlight
$pal['d'] = '#3f9a3a'  # germ shade
$pal['p'] = '#8a3cc8'  # germ purple
$pal['P'] = '#c07af0'  # germ light purple
$pal['w'] = '#f2f4ff'  # immune white
$pal['b'] = '#9cc4ff'  # immune pale blue
$pal['B'] = '#6a86d8'  # immune mid blue
$pal['c'] = '#bfe6ff'  # immune cyan
$pal['y'] = '#b6f03c'  # biomass
$pal['Y'] = '#eaff9a'  # biomass highlight
$pal['r'] = '#ff4a5a'  # danger red
function C($k) { [System.Drawing.ColorTranslator]::FromHtml($pal[$k]) }

function Save-Ascii($name, [string[]]$rows) {
  $h = $rows.Length; $w = $rows[0].Length
  $bmp = New-Object System.Drawing.Bitmap $w, $h
  for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) {
    $ch = [string]$rows[$y][$x]
    if ($ch -ne '.') { $bmp.SetPixel($x, $y, (C $ch)) }
  } }
  $bmp.Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

# Round cell: outline, body, light top-left, shade bottom-right, optional nuclei [x,y,r,colorKey]
function Save-Blob($name, $size, $body, $light, $shade, $nuclei) {
  $bmp = New-Object System.Drawing.Bitmap $size, $size
  $c = ($size - 1) / 2.0; $R = $size / 2.0
  for ($y = 0; $y -lt $size; $y++) { for ($x = 0; $x -lt $size; $x++) {
    $dx = $x - $c; $dy = $y - $c; $d = [Math]::Sqrt($dx*$dx + $dy*$dy)
    if ($d -gt $R - 0.3) { continue }
    $k = $body
    if ($d -gt $R - 1.3) { $k = 'o' }
    elseif (($dx + $dy) -gt $R * 0.75) { $k = $shade }
    elseif (($dx + $dy) -lt -$R * 0.9) { $k = $light }
    foreach ($n in $nuclei) {
      $nx = $x - ($c + $n[0]); $ny = $y - ($c + $n[1])
      if ($k -ne 'o' -and [Math]::Sqrt($nx*$nx + $ny*$ny) -le $n[2]) { $k = $n[3] }
    }
    $bmp.SetPixel($x, $y, (C $k))
  } }
  $bmp.Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}

# Player germs
Save-Blob 'germ_bacterium' 16 'g' 'G' 'd' @(@(-1, 0, 2.6, 'p'), @(-1.6, -0.6, 1.0, 'P'))

# Enemies
Save-Ascii 'antibody' @(
  'oo........oo',
  'owo......owo',
  'obwo....owbo',
  '.obwo..owbo.',
  '..obwoowbo..',
  '...obwwbo...',
  '....owwo....',
  '....obbo....',
  '....owwo....',
  '....obbo....',
  '....owwo....',
  '.....oo.....'
)
Save-Blob 'neutrophil' 14 'w' 'w' 'c' @(@(-2, -1, 1.6, 'B'), @(1, -2, 1.5, 'B'), @(0.5, 1.5, 1.6, 'B'))
Save-Blob 'macrophage' 24 'c' 'w' 'b' @(@(0, 0, 4.2, 'B'), @(-6, 4, 1.4, 'b'), @(5, -6, 1.2, 'b'), @(6, 3, 1.0, 'b'))

# Pickups, projectiles, weapons, markers
Save-Blob 'biomass' 7 'y' 'Y' 'y' @()
Save-Blob 'proj_toxin' 6 'G' 'G' 'g' @(@(0, 0, 1.0, 'p'))
Save-Blob 'weapon_toxin_spitter' 9 'g' 'G' 'd' @(@(2, 0, 1.4, 'o'))
Save-Ascii 'weapon_spike_protein' @(
  'ooooo.......',
  'oPPPPoooo...',
  'oppppPPPPooo',
  'opppppppoo..',
  'ooooooo.....'
)
Save-Ascii 'spawn_marker' @(
  'rr...rr',
  'rrr.rrr',
  '.rrrrr.',
  '..rrr..',
  '.rrrrr.',
  'rrr.rrr',
  'rr...rr'
)
Write-Output "Sprites written to $out"
