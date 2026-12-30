# Runs the uninstaller on throwaway folders. APPDATA is redirected: the real data is never touched.
param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference = 'Stop'
$script = "$PSScriptRoot\..\assets\Desinstaller.cmd"
$saved = $env:APPDATA
function Add-File([string]$path) {
    New-Item -ItemType Directory -Path (Split-Path -LiteralPath $path) -Force | Out-Null
    [IO.File]::WriteAllText($path, 'x')
}
# Everything a player may have, in a folder whose name is hard on cmd.
function New-Install([string]$name) {
    $root = "$Folder\$name"
    $here = "$root\Jeux d'été & (RP) 100% ! ^"
    foreach ($file in 'Dispatch.exe','Guide.txt','LICENSE.txt','Donnees deplacees.txt','Modeles\Phrases.txt','Modeles\Profils\Global.dispatch',
        'Modeles\Profils\Patrouille.dispatch','Modeles\Profils\GEORGE.dispatch','MoonLoader\Dispatch.lua','Correcteur\correcteur.py','Correcteur\Mots-base.txt',
        'Correcteur\LICENCES.txt','Correcteur\Python.txt','Correcteur\Journal.txt','Correcteur\python\Lib\re\a.py','Correcteur\grammalecte\fr\a.py') { Add-File "$here\$file" }
    foreach ($file in 'Installation.ini','Phrases.txt','Sauvegardes\a\Phrases.txt') { Add-File "$root\AppData\Dispatch\$file" }
    Add-File "$root\AppData\Autre\garde.txt"
    foreach ($file in 'Dispatch.lua','Dispatch\panel','autre.lua') { Add-File "$root\GTA été\moonloader\$file" }
    [IO.File]::WriteAllText("$root\AppData\Dispatch\MoonLoader.txt", "$root\GTA été`r`n")
    Copy-Item -LiteralPath $script -Destination $here
    return $root, $here
}
function Invoke-Uninstall([string]$root, [string]$here, [string]$keys) {
    $env:APPDATA = "$root\AppData"
    try {
        $info = New-Object Diagnostics.ProcessStartInfo "$env:SystemRoot\System32\cmd.exe", "/d /c `"`"$here\Desinstaller.cmd`"`""
        $info.UseShellExecute = $false; $info.RedirectStandardInput = $true; $info.RedirectStandardOutput = $true; $info.CreateNoWindow = $true
        $info.StandardOutputEncoding = [Text.Encoding]::UTF8
        $info.WorkingDirectory = $here
        $run = [Diagnostics.Process]::Start($info)
        $run.StandardInput.Write($keys + "`r`n`r`n"); $run.StandardInput.Close()
        $output = $run.StandardOutput.ReadToEndAsync()
        if (!$run.WaitForExit(20000)) { $run.Kill(); throw 'Uninstaller blocked.' }
        return $output.Result
    } finally { $env:APPDATA = $saved }
}
function Assert([bool]$ok, [string]$what, [string]$output) { if (!$ok) { throw "Uninstaller: $what`n$output" } }
function Get-Count([string]$path) { @(Get-ChildItem -LiteralPath $path -Recurse -File -Force).Count }

# Keep the data.
$root, $here = New-Install 'garder'
$out = Invoke-Uninstall $root $here 'ON'
Assert (!(Test-Path -LiteralPath $here)) 'program left' $out
Assert (Test-Path -LiteralPath "$root\AppData\Dispatch\Sauvegardes\a\Phrases.txt") 'data lost' $out
Assert (!(Test-Path -LiteralPath "$root\GTA été\moonloader\Dispatch.lua") -and !(Test-Path -LiteralPath "$root\GTA été\moonloader\Dispatch")) 'script left' $out
Assert (Test-Path -LiteralPath "$root\GTA été\moonloader\autre.lua") 'other script lost' $out

# Erase the data, keep what is not ours.
$root, $here = New-Install 'effacer'
foreach ($file in 'Donnees\Phrases.txt','Correcteur\Mots.txt','Modeles\Profils\Moi.dispatch','photo.png') { Add-File "$here\$file" }
$out = Invoke-Uninstall $root $here 'OO'
Assert (!(Test-Path -LiteralPath "$root\AppData\Dispatch") -and (Test-Path -LiteralPath "$root\AppData\Autre\garde.txt")) 'wrong data erased' $out
Assert ((Get-Count $here) -eq 4 -and $out.Contains('photo.png') -and $out.Contains('Donnees')) 'player files' $out

# Refused, running, or started elsewhere: nothing changes.
$root, $here = New-Install 'refuser'
$before = Get-Count $root
$out = Invoke-Uninstall $root $here 'N'
Assert ((Get-Count $root) -eq $before) 'removed after a no' $out
$lock = [IO.File]::Open("$here\Dispatch.exe", 'Open', 'Read', 'Read')
try { $out = Invoke-Uninstall $root $here 'OON' } finally { $lock.Dispose() }
Assert ((Get-Count $root) -eq $before -and $out.Contains('encore ouvert')) 'removed while running' $out
Remove-Item -LiteralPath "$here\Dispatch.exe"
$out = Invoke-Uninstall $root $here 'OO'
Assert ((Get-Count $root) -eq $before - 1 -and $out.Contains('Rien')) 'removed outside Dispatch' $out

# A locked file stops everything before the data, and a second run finishes.
$root, $here = New-Install 'reprendre'
$lock = [IO.File]::Open("$here\Correcteur\python\Lib\re\a.py", 'Open', 'Read', 'Read')
try { $out = Invoke-Uninstall $root $here 'OO' } finally { $lock.Dispose() }
Assert ((Test-Path -LiteralPath "$root\AppData\Dispatch\Phrases.txt") -and $out.Contains('relance ce fichier')) 'went on after a failure' $out
$out = Invoke-Uninstall $root $here 'OO'
Assert (!(Test-Path -LiteralPath $here) -and !(Test-Path -LiteralPath "$root\AppData\Dispatch")) 'second run' $out
# Same with a locked backup: the second run still offers to erase what is left.
$root, $here = New-Install 'sauvegarde'
$lock = [IO.File]::Open("$root\AppData\Dispatch\Sauvegardes\a\Phrases.txt", 'Open', 'Read', 'Read')
try { $out = Invoke-Uninstall $root $here 'OO' } finally { $lock.Dispose() }
Assert ((Test-Path -LiteralPath "$here\Dispatch.exe") -and $out.Contains('relance ce fichier')) 'went on after a locked backup' $out
$out = Invoke-Uninstall $root $here 'OO'
Assert (!(Test-Path -LiteralPath $here) -and !(Test-Path -LiteralPath "$root\AppData\Dispatch")) 'locked backup, second run' $out

# A state file held by the game stops it; a game that moved away is reported; a read-only program is not "running".
$root, $here = New-Install 'jeu'
Set-ItemProperty -LiteralPath "$here\Dispatch.exe" -Name IsReadOnly -Value $true
$lock = [IO.File]::Open("$root\GTA été\moonloader\Dispatch\panel", 'Open', 'Read', 'Read')
try { $out = Invoke-Uninstall $root $here 'ON' } finally { $lock.Dispose() }
Assert ((Test-Path -LiteralPath "$here\Guide.txt") -and $out.Contains('relance ce fichier')) 'went on with GTA open' $out
Rename-Item -LiteralPath "$root\GTA été" 'GTA ailleurs'
$out = Invoke-Uninstall $root $here 'ON'
Assert (!(Test-Path -LiteralPath $here) -and $out.Contains('introuvable') -and $out.Contains('GTA été')) 'missing game not reported' $out
Write-Output 'OK désinstallation : données gardées ou effacées, fichiers du joueur, refus, programme ouvert, reprise'
