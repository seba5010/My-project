Add-Type -AssemblyName System.Drawing

# 1. Floor Restaurant Wood (32x32)
$bmp = New-Object System.Drawing.Bitmap 32, 32
$cPlank1 = [System.Drawing.Color]::FromArgb(255, 199, 135, 84) # #C78754
$cPlank2 = [System.Drawing.Color]::FromArgb(255, 184, 120, 71) # #B87847
$cPlank3 = [System.Drawing.Color]::FromArgb(255, 166, 107, 61) # #A66B3D
$cSeam   = [System.Drawing.Color]::FromArgb(255, 97, 56, 31)   # #61381F
$cHigh   = [System.Drawing.Color]::FromArgb(255, 217, 153, 97) # #D99961

for ($y = 0; $y -lt 32; $y++) {
    $row = [Math]::Floor($y / 8)
    $seamY = ($y % 8 -eq 0)
    for ($x = 0; $x -lt 32; $x++) {
        $xOff = if ($row % 2 -eq 0) { 0 } else { 16 }
        $adjX = ($x + $xOff) % 32
        $seamX = ($adjX -eq 0)

        if ($seamY -or $seamX) {
            $bmp.SetPixel($x, $y, $cSeam)
        } elseif ($y % 8 -eq 7) {
            $bmp.SetPixel($x, $y, $cHigh)
        } else {
            $h = ($x * 7 + $y * 13 + $row * 19) % 5
            $c = if ($h -eq 0) { $cPlank3 } elseif ($h -eq 4) { $cHigh } elseif ($row % 2 -eq 0) { $cPlank1 } else { $cPlank2 }
            $bmp.SetPixel($x, $y, $c)
        }
    }
}
$path1 = "c:\Users\seba5\My project\Assets\_Projet\Art\Environment\Tiles\floor_restaurant_wood.png"
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($path1)) | Out-Null
$bmp.Save($path1, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "Saved: $path1"

# 2. Floor Kitchen Checker (32x32)
$bmp = New-Object System.Drawing.Bitmap 32, 32
$cLight = [System.Drawing.Color]::FromArgb(255, 235, 227, 214)
$cLightShade = [System.Drawing.Color]::FromArgb(255, 214, 204, 189)
$cDark = [System.Drawing.Color]::FromArgb(255, 92, 112, 122)
$cDarkShade = [System.Drawing.Color]::FromArgb(255, 71, 89, 99)
$cGrout = [System.Drawing.Color]::FromArgb(255, 51, 56, 64)

for ($y = 0; $y -lt 32; $y++) {
    $tY = [Math]::Floor($y / 8)
    $seamY = ($y % 8 -eq 0)
    for ($x = 0; $x -lt 32; $x++) {
        $tX = [Math]::Floor($x / 8)
        $seamX = ($x % 8 -eq 0)

        if ($seamY -or $seamX) {
            $bmp.SetPixel($x, $y, $cGrout)
        } else {
            $isLight = (($tX + $tY) % 2 -eq 0)
            $isEdge = ($x % 8 -eq 7 -or $y % 8 -eq 7)
            if ($isLight) {
                $bmp.SetPixel($x, $y, $(if ($isEdge) { $cLightShade } else { $cLight }))
            } else {
                $bmp.SetPixel($x, $y, $(if ($isEdge) { $cDarkShade } else { $cDark }))
            }
        }
    }
}
$path2 = "c:\Users\seba5\My project\Assets\_Projet\Art\Environment\Tiles\floor_kitchen_checker.png"
$bmp.Save($path2, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "Saved: $path2"

# 3. Border Restaurant Wall (32x32)
$bmp = New-Object System.Drawing.Bitmap 32, 32
$wTop  = [System.Drawing.Color]::FromArgb(255, 107, 71, 46)
$wBody = [System.Drawing.Color]::FromArgb(255, 148, 102, 66)
$wSeam = [System.Drawing.Color]::FromArgb(255, 82, 51, 31)
$wBase = [System.Drawing.Color]::FromArgb(255, 71, 41, 26)

for ($y = 0; $y -lt 32; $y++) {
    for ($x = 0; $x -lt 32; $x++) {
        if ($y -ge 26) {
            $bmp.SetPixel($x, $y, $wTop)
        } elseif ($y -lt 6) {
            $bmp.SetPixel($x, $y, $wBase)
        } else {
            $isSeam = ($x % 8 -eq 0)
            $bmp.SetPixel($x, $y, $(if ($isSeam) { $wSeam } else { $wBody }))
        }
    }
}
$path3 = "c:\Users\seba5\My project\Assets\_Projet\Art\Construction\border_restaurant_wall.png"
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($path3)) | Out-Null
$bmp.Save($path3, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "Saved: $path3"

# 4. Shop Market Stall (48x48)
$bmp = New-Object System.Drawing.Bitmap 48, 48
$cClear = [System.Drawing.Color]::FromArgb(0, 0, 0, 0)
for ($y = 0; $y -lt 48; $y++) {
    for ($x = 0; $x -lt 48; $x++) {
        $bmp.SetPixel($x, $y, $cClear)
    }
}

$canopyRed = [System.Drawing.Color]::FromArgb(255, 219, 51, 51)
$canopyWhite = [System.Drawing.Color]::FromArgb(255, 245, 245, 240)
$woodDark = [System.Drawing.Color]::FromArgb(255, 97, 61, 41)
$woodMid = [System.Drawing.Color]::FromArgb(255, 140, 92, 61)
$woodLight = [System.Drawing.Color]::FromArgb(255, 173, 117, 77)
$greenProd = [System.Drawing.Color]::FromArgb(255, 71, 191, 82)
$redProd = [System.Drawing.Color]::FromArgb(255, 235, 56, 51)
$yellowProd = [System.Drawing.Color]::FromArgb(255, 250, 199, 46)
$skin = [System.Drawing.Color]::FromArgb(255, 245, 199, 166)
$shirt = [System.Drawing.Color]::FromArgb(255, 51, 128, 217)
$hat = [System.Drawing.Color]::FromArgb(255, 242, 242, 242)

# Posts
for ($y = 14; $y -le 36; $y++) {
    for ($x = 4; $x -le 6; $x++) { $bmp.SetPixel($x, $y, $woodMid) }
    for ($x = 41; $x -le 43; $x++) { $bmp.SetPixel($x, $y, $woodMid) }
}
# Merchant figure
for ($y = 30; $y -le 36; $y++) { for ($x = 20; $x -le 27; $x++) { $bmp.SetPixel($x, $y, $hat) } }
for ($y = 24; $y -le 29; $y++) { for ($x = 21; $x -le 26; $x++) { $bmp.SetPixel($x, $y, $skin) } }
$bmp.SetPixel(22, 27, [System.Drawing.Color]::Black)
$bmp.SetPixel(25, 27, [System.Drawing.Color]::Black)
$bmp.SetPixel(23, 25, [System.Drawing.Color]::FromArgb(255, 153, 51, 51))
$bmp.SetPixel(24, 25, [System.Drawing.Color]::FromArgb(255, 153, 51, 51))
for ($y = 18; $y -le 23; $y++) { for ($x = 18; $x -le 29; $x++) { $bmp.SetPixel($x, $y, $shirt) } }

# Counter
for ($y = 14; $y -le 20; $y++) {
    for ($x = 3; $x -le 44; $x++) {
        $c = if ($y -eq 20) { $woodLight } elseif ($y -eq 14) { $woodDark } else { $woodMid }
        $bmp.SetPixel($x, $y, $c)
    }
}
# Canopy
for ($y = 35; $y -le 46; $y++) {
    for ($x = 1; $x -le 46; $x++) {
        $stripe = [Math]::Floor($x / 6) % 2
        $c = if ($stripe -eq 0) { $canopyRed } else { $canopyWhite }
        $bmp.SetPixel($x, $y, $c)
    }
}
for ($x = 1; $x -le 46; $x++) {
    if ($x % 6 -lt 4) { $bmp.SetPixel($x, 34, $canopyWhite) }
}
# Front Produce Crates
for ($y = 2; $y -le 13; $y++) {
    for ($x = 5; $x -le 42; $x++) {
        if ($x -eq 5 -or $x -eq 17 -or $x -eq 30 -or $x -eq 42 -or $y -eq 2 -or $y -eq 13) {
            $bmp.SetPixel($x, $y, $woodDark)
        } else {
            $c = if ($x -gt 5 -and $x -lt 17) {
                if (($x + $y) % 3 -eq 0) { $greenProd } else { $redProd }
            } elseif ($x -gt 17 -and $x -lt 30) {
                $yellowProd
            } else {
                $greenProd
            }
            $bmp.SetPixel($x, $y, $c)
        }
    }
}
$path4 = "c:\Users\seba5\My project\Assets\_Projet\Art\Exterior\shop_market_stall.png"
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($path4)) | Out-Null
$bmp.Save($path4, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "Saved: $path4"
