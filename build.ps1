# Build in a fresh directory so local configuration is never packaged.
[CmdletBinding()]
param([switch]$Test, [ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '0.0.0', [string]$PythonExe = 'python.exe')
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Windows x64 and the .NET Framework 4.x compiler are required.' }
$files = @(Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
$base = Join-Path $PSScriptRoot ('out\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $base | Out-Null
# Shown in the file properties of Dispatch.exe.
$info = "$base\Version.cs"
@('Title("Dispatch")','Product("Dispatch")','Copyright("Contributeurs de Dispatch, licence MIT")',"Version(`"$Version`")","FileVersion(`"$Version`")") |
    ForEach-Object { "[assembly: System.Reflection.Assembly$_]" } | Set-Content -LiteralPath $info -Encoding ascii
$files += $info
# The corrector ships with its own Python: the modules it uses, taken from the one on this machine.
$python = if (Get-Command $PythonExe -ErrorAction SilentlyContinue) { & $PythonExe -I -c "import sys; print(sys.base_prefix)" }
if (!$python -or !(Test-Path -LiteralPath "$python\python.exe")) { throw 'Python 3 for Windows is required: add it to PATH or pass -PythonExe.' }
function Copy-Python([string]$dest) {
    New-Item -ItemType Directory -Path "$dest\Lib","$dest\DLLs" | Out-Null
    Copy-Item -Path "$python\python.exe","$python\python3*.dll","$python\vcruntime140*.dll","$python\LICENSE.txt" -Destination $dest
    Copy-Item -LiteralPath "$python\DLLs\unicodedata.pyd" -Destination "$dest\DLLs"
    Copy-Item -Path "$python\Lib\*.py" -Destination "$dest\Lib"
    foreach ($package in 'collections','encodings','importlib','json','re') {
        if (!(Test-Path -LiteralPath "$python\Lib\$package")) { continue }
        New-Item -ItemType Directory -Path "$dest\Lib\$package" | Out-Null
        Copy-Item -Path "$python\Lib\$package\*.py" -Destination "$dest\Lib\$package"
    }
}
function New-OutputFolder([string]$name) {
    $location = Join-Path $base $name
    New-Item -ItemType Directory -Path "$location\Modeles\Profils" | Out-Null
    foreach ($asset in 'Guide.txt','Phrases.txt','Profils\Global.dispatch','Profils\Patrouille.dispatch','Profils\GEORGE.dispatch') {
        $dest = if ($asset -eq 'Guide.txt') { "$location\$asset" } else { "$location\Modeles\$asset" }
        Copy-Item -LiteralPath "$PSScriptRoot\assets\$asset" -Destination $dest
    }
    Copy-Item -LiteralPath "$PSScriptRoot\assets\Desinstaller.cmd" -Destination $location
    Copy-Item -LiteralPath "$PSScriptRoot\LICENSE" -Destination "$location\LICENSE.txt"
    New-Item -ItemType Directory -Path "$location\MoonLoader" | Out-Null
    Copy-Item -LiteralPath "$PSScriptRoot\assets\MoonLoader\Dispatch.lua" -Destination "$location\MoonLoader"
    $source = "$PSScriptRoot\assets\Correcteur"
    New-Item -ItemType Directory -Path "$location\Correcteur" | Out-Null
    Copy-Item -LiteralPath "$source\correcteur.py","$source\Mots-base.txt","$source\LICENCES.txt" -Destination "$location\Correcteur"
    foreach ($file in Get-ChildItem -LiteralPath "$source\grammalecte" -Recurse -File | Where-Object { $_.Extension -ne '.pyc' }) {
        $target = "$location\Correcteur" + $file.FullName.Substring($source.Length)
        New-Item -ItemType Directory -Path (Split-Path $target) -Force | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $target
    }
    Copy-Python "$location\Correcteur\python"
    return $location
}
if ($Test) {
    $checks = New-OutputFolder 'checks'
    & $compiler /nologo /platform:x64 "/win32icon:$PSScriptRoot\assets\Dispatch.ico" /target:exe /main:Checks "/out:$checks\Checks.exe" @files "$PSScriptRoot\tests\Checks.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    & "$checks\Checks.exe" --test
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
    & "$checks\Correcteur\python\python.exe" -I "$PSScriptRoot\tests\correcteur_test.py" "$checks\Correcteur"
    if ($LASTEXITCODE -ne 0) { throw 'Corrector tests failed.' }
    & "$PSScriptRoot\tests\desinstaller_test.ps1" "$base\desinstaller"
}
$release = New-OutputFolder 'Dispatch'
& $compiler /nologo /platform:x64 "/win32icon:$PSScriptRoot\assets\Dispatch.ico" /target:winexe /optimize+ "/out:$release\Dispatch.exe" @files
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Compress-Archive -LiteralPath $release -DestinationPath "$base\Dispatch-Windows-x64.zip"
Write-Output "$base\Dispatch-Windows-x64.zip"
