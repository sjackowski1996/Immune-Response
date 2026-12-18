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
$pal['N'] = '#3c4a9a'  # immune nucleus edge (dark blue)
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

# Boss: wobbly-edged giant white blood cell with a lobed nucleus and granules.
function Save-Leukocyte($name, $size) {
  $bmp = New-Object System.Drawing.Bitmap $size, $size
  $c = ($size - 1) / 2.0; $Rb = $size / 2.0
  $lobes = @(@(-7, -3, 5.0), @(1, -7, 4.6), @(7, 0, 4.8), @(1, 6, 4.4), @(-5, 5, 3.6))
  $granules = @(@(-13, -9), @(-15, 2), @(-10, 11), @(-2, 15), @(9, 12), @(14, 6), @(13, -7), @(7, -14), @(-4, -15), @(-12, -2), @(10, -10), @(4, 13))
  for ($y = 0; $y -lt $size; $y++) { for ($x = 0; $x -lt $size; $x++) {
    $dx = $x - $c; $dy = $y - $c; $d = [Math]::Sqrt($dx*$dx + $dy*$dy)
    $th = [Math]::Atan2($dy, $dx)
    $R = $Rb * (0.9 + 0.06 * [Math]::Sin(5 * $th + 0.7) + 0.035 * [Math]::Sin(3 * $th + 2.1))
    if ($d -gt $R - 0.3) { continue }
    $k = 'c'
    if ($d -gt $R - 1.3) { $k = 'o' }
    elseif (($dx + $dy) -gt $R * 0.8) { $k = 'b' }
    elseif (($dx + $dy) -lt -$R * 0.85) { $k = 'w' }
    if ($k -ne 'o') {
      $inOuter = $false; $inInner = $false
      foreach ($l in $lobes) {
        $ld = [Math]::Sqrt(($dx - $l[0]) * ($dx - $l[0]) + ($dy - $l[1]) * ($dy - $l[1]))
        if ($ld -le $l[2]) { $inOuter = $true }
        if ($ld -le $l[2] - 1.2) { $inInner = $true }
      }
      if ($inInner) { $k = 'B' } elseif ($inOuter) { $k = 'N' }
      else { foreach ($g in $granules) { if ([Math]::Abs($dx - $g[0]) -lt 1 -and [Math]::Abs($dy - $g[1]) -lt 1) { $k = 'b' } } }
    }
    $bmp.SetPixel($x, $y, (C $k))
  } }
  $bmp.Save((Join-Path $out "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
Save-Leukocyte 'giant_leukocyte' 48

# Pickups, projectiles, weapons, markers
Save-Blob 'proj_antibody' 7 'w' 'w' 'b' @(@(0, 0, 1.3, 'r'))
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
# New weapons (icons orbit the germ) and their projectiles
Save-Blob 'weapon_spore_cloud' 10 'p' 'P' 'p' @(@(-2, -1, 1.0, 'G'), @(1.5, 0, 1.0, 'G'), @(-0.5, 2, 0.9, 'G'))
Save-Ascii 'weapon_enzyme_beam' @(
  '.oooo.......',
  'oGggdoooooo.',
  'oGgggPPPPPPo',
  'oggddoooooo.',
  '.oooo.......'
)
Save-Blob 'weapon_toxin_mine' 9 'd' 'g' 'd' @(@(0, 0, 1.5, 'r'))
Save-Ascii 'weapon_flagellum_whip' @(
  'ooo.........',
  'oGgo...oo...',
  'oggo.oo..oo.',
  '.oo.o......o',
  '....o.......'
)
Save-Ascii 'weapon_virion_swarm' @(
  '...o.o...',
  '..oPoPo..',
  '.oPpppPo.',
  'oPppGppPo',
  '.oppppPo.',
  'oPppppPo.',
  '.oPpppo..',
  '..oPoPo..',
  '...o.o...'
)
Save-Blob 'weapon_cell_burst' 10 'g' 'G' 'd' @(@(-1.5, -1, 0.9, 'o'), @(1.5, -1, 0.9, 'o'), @(0, 1.8, 0.9, 'o'))
Save-Blob 'proj_spore' 6 'P' 'P' 'p' @(@(0, 0, 0.9, 'G'))
Save-Ascii 'proj_virion' @(
  '.o.o.',
  'oPpPo',
  '.pGp.',
  'oPpPo',
  '.o.o.'
)
Save-Blob 'proj_burst' 5 'G' 'G' 'g' @()
Save-Blob 'mine_toxin' 8 'd' 'g' 'd' @(@(0, 0, 1.4, 'Y'))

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
