[CmdletBinding()]
param(
    [string]$InnoSetupCompiler
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path -LiteralPath $vswhere)) {
    throw 'Install Visual Studio 2022 Build Tools with .NET desktop build tools and the .NET Framework 4.8 targeting pack.'
}
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' |
    Select-Object -First 1
if (-not $msbuild) {
    throw 'MSBuild was not found. Install the .NET desktop build tools workload.'
}

if (-not $InnoSetupCompiler) {
    $compilerCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($compilerCommand) {
        $InnoSetupCompiler = $compilerCommand.Source
    } else {
        $InnoSetupCompiler = @(
            (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
            (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 7\ISCC.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
            (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe'),
            (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 7\ISCC.exe')
        ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    }
}
if (-not $InnoSetupCompiler -or -not (Test-Path -LiteralPath $InnoSetupCompiler)) {
    throw 'Install Inno Setup 6 or 7, or supply -InnoSetupCompiler with the full path to ISCC.exe.'
}

$solution = Join-Path $root 'ScratchTest.sln'
& $msbuild $solution /t:Restore /p:RestorePackagesConfig=true /nologo /verbosity:minimal
if ($LASTEXITCODE -ne 0) { throw "NuGet restore failed with exit code $LASTEXITCODE." }
& $msbuild $solution /t:Rebuild /p:Configuration=Release '/p:Platform=Any CPU' /nologo /verbosity:minimal
if ($LASTEXITCODE -ne 0) { throw "Release build failed with exit code $LASTEXITCODE." }

& powershell.exe -NoProfile -STA -File (Join-Path $root 'tests\Run-RegressionTests.ps1')
if ($LASTEXITCODE -ne 0) { throw "Regression tests failed with exit code $LASTEXITCODE." }

& $InnoSetupCompiler (Join-Path $PSScriptRoot 'HoloZens.iss')
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed with exit code $LASTEXITCODE." }

$app = Join-Path $root 'ScratchTest\bin\Release\ScratchTest.exe'
$version = (Get-Item -LiteralPath $app).VersionInfo.FileVersion
$installer = Join-Path $root "dist\HoloZens-$version-Setup.exe"
if ((Get-AuthenticodeSignature -FilePath $installer).Status -ne 'NotSigned') {
    throw 'Expected an unsigned installer.'
}
Write-Host "Created unsigned installer: $installer"
