$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$exe = Join-Path $root 'dist\ClaudeMeter.exe'
$shots = Join-Path $root 'shots'
$fake = Join-Path $env:TEMP 'fake-claude'
$data = Join-Path $env:APPDATA 'ClaudeMeter'
New-Item -ItemType Directory -Force $shots, $fake, $data | Out-Null
& (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe') /nologo "/out:$(Join-Path $fake 'claude.exe')" (Join-Path $PSScriptRoot 'FakeClaude.cs')
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace Win -Name Api -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, int x, int y, uint data, System.UIntPtr extra);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
'@
[Win.Api]::SetProcessDPIAware() | Out-Null
$clean = $env:PATH
$area = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$centre = @{ X = $area.Right - 68; Y = $area.Bottom - 68 }

$backdrop = Start-Process powershell -PassThru -ArgumentList '-NoProfile', '-WindowStyle', 'Hidden', '-Command', @'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing;
$f = New-Object System.Windows.Forms.Form; $f.FormBorderStyle = 'None'; $f.WindowState = 'Maximized'; $f.BackColor = 'White'; $f.TopMost = $true;
$p = New-Object System.Windows.Forms.Panel; $p.Dock = 'Right'; $p.Width = 170; $p.BackColor = [System.Drawing.Color]::FromArgb(29,30,34); $f.Controls.Add($p);
[System.Windows.Forms.Application]::Run($f)
'@
Start-Sleep 5

function Save-Shot($name) {
    $picture = New-Object System.Drawing.Bitmap 420, 260
    $canvas = [System.Drawing.Graphics]::FromImage($picture)
    $canvas.CopyFromScreen($area.Right - 420, $area.Bottom - 260, 0, 0, $picture.Size)
    $picture.Save((Join-Path $shots "$name.png"))
    $canvas.Dispose()
    $picture.Dispose()
}

function Save-Screen($name) {
    $picture = New-Object System.Drawing.Bitmap $area.Width, $area.Height
    $canvas = [System.Drawing.Graphics]::FromImage($picture)
    $canvas.CopyFromScreen(0, 0, 0, 0, $picture.Size)
    $picture.Save((Join-Path $shots "$name.png"))
    $canvas.Dispose()
    $picture.Dispose()
}

function Send-Click($x, $y) {
    [Win.Api]::SetCursorPos($x, $y) | Out-Null
    Start-Sleep -Milliseconds 300
    [Win.Api]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    [Win.Api]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
}

function Send-Drag($fromX, $fromY, $toX, $toY) {
    [Win.Api]::SetCursorPos($fromX, $fromY) | Out-Null
    Start-Sleep -Milliseconds 300
    [Win.Api]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    foreach ($step in 1..20) {
        [Win.Api]::SetCursorPos($fromX + ($toX - $fromX) * $step / 20, $fromY + ($toY - $fromY) * $step / 20) | Out-Null
        Start-Sleep -Milliseconds 30
    }
    [Win.Api]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
}

function Read-Settings {
    Get-Content (Join-Path $data 'settings.json') -Raw | ConvertFrom-Json
}

function Assert($passed, $what) {
    if (-not $passed) { throw "Failed: $what" }
    Write-Host "Passed: $what"
}

function Start-Meter($mode) {
    "{`"Mode`":`"$mode`",`"Alerts`":true,`"Placed`":false,`"X`":0,`"Y`":0}" | Set-Content (Join-Path $data 'settings.json')
    [Win.Api]::SetCursorPos(10, 10) | Out-Null
    $script:meter = Start-Process $exe -PassThru
    Start-Sleep 5
    if ($script:meter.HasExited) { throw 'The meter closed by itself' }
}

function Stop-Meter {
    Stop-Process $script:meter -Force
    Start-Sleep 1
}

function Show-Card {
    [Win.Api]::SetCursorPos($centre.X - 6, $centre.Y) | Out-Null
    [Win.Api]::SetCursorPos($centre.X, $centre.Y) | Out-Null
    [Win.Api]::mouse_event(1, 1, 1, 0, [UIntPtr]::Zero)
    Start-Sleep 2
}

try {
    $env:PATH = "$fake;$clean"
    foreach ($mode in 'light', 'dark') {
        foreach ($case in @('62 41 98', '81 44 98', '94 46 98', '100 47 98', '30 68 200')) {
            Set-Content (Join-Path $fake 'usage.txt') $case
            Start-Meter $mode
            $name = "$mode-" + $case.Split(' ')[0]
            Save-Shot $name
            Show-Card
            Save-Shot "$name-card"
            Stop-Meter
        }
    }
    Set-Content (Join-Path $fake 'usage.txt') '62 41 98'
    Start-Meter 'light'
    Show-Card
    Send-Click ($area.Right - 251) ($area.Bottom - 47)
    Start-Sleep 1
    Save-Shot 'mode-pressed'
    Assert ((Read-Settings).Mode -eq 'dark') 'The mode button switches to dark'
    [Win.Api]::SetCursorPos(10, 10) | Out-Null
    Start-Sleep 2
    Save-Shot 'card-closed'
    Send-Drag $centre.X $centre.Y 300 300
    Start-Sleep 1
    $placed = Read-Settings
    Assert ($placed.Placed -and [Math]::Abs($placed.X - 232) -lt 4 -and [Math]::Abs($placed.Y - 232) -lt 4) "Dragging moves it and saves the spot ($($placed.X), $($placed.Y))"
    Save-Screen 'dragged'
    [Win.Api]::SetCursorPos(300, 300) | Out-Null
    [Win.Api]::mouse_event(8, 0, 0, 0, [UIntPtr]::Zero)
    [Win.Api]::mouse_event(16, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep 2
    Save-Screen 'menu'
    Start-Process $exe
    Start-Sleep 3
    Assert (@(Get-Process ClaudeMeter).Count -eq 1) 'A second copy closes itself'
    $before = (Get-Process ClaudeMeter).CPU
    Start-Sleep 20
    $now = Get-Process ClaudeMeter
    Write-Host ("Memory {0:n0} MB, processor {1:n2}% of one core" -f ($now.WorkingSet64 / 1MB), (($now.CPU - $before) / 20 * 100))
    Stop-Process $script:meter -Force
    Start-Sleep 1
    $script:meter = Start-Process $exe -PassThru
    Start-Sleep 5
    Save-Screen 'reopened'
    Stop-Meter
    Set-Content (Join-Path $fake 'usage.txt') 'broken'
    Start-Meter 'light'
    Show-Card
    Save-Shot 'no-data'
    Stop-Meter
    $env:PATH = "$env:WINDIR\System32;$env:WINDIR"
    Start-Meter 'light'
    Show-Card
    Save-Shot 'not-installed'
    Stop-Meter
    $env:PATH = $clean
    npm install -g @anthropic-ai/claude-code@latest 2>&1 | Select-Object -Last 2
    Start-Meter 'dark'
    Start-Sleep 12
    Show-Card
    Save-Shot 'signed-out'
    Stop-Meter
}
finally {
    $env:PATH = $clean
    Stop-Process $backdrop -Force -ErrorAction SilentlyContinue
}
Get-ChildItem $shots | Select-Object Name, Length
