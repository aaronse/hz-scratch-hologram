[CmdletBinding()]
param(
    [string]$ApplicationDirectory,
    [string]$SampleDirectory,
    [string]$OutputDirectory,
    [switch]$SkipInstalledPathChecks
)

$ErrorActionPreference = 'Stop'
if (-not $ApplicationDirectory) {
    $ApplicationDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) 'ScratchTest\bin\Release'
}
$ApplicationDirectory = (Resolve-Path -LiteralPath $ApplicationDirectory).Path
if (-not $SampleDirectory) { $SampleDirectory = Join-Path $ApplicationDirectory 'Data' }
$SampleDirectory = (Resolve-Path -LiteralPath $SampleDirectory).Path
$temporary = Join-Path ([IO.Path]::GetTempPath()) ('HoloZens-tests-' + [Guid]::NewGuid().ToString('N'))
$appCopy = Join-Path $temporary 'App'
$workingDirectory = Join-Path $temporary 'Unrelated working directory'
New-Item -ItemType Directory -Path $appCopy, $workingDirectory -Force | Out-Null
try {
    Copy-Item -Path (Join-Path $ApplicationDirectory '*') -Destination $appCopy -Recurse
    if (-not $OutputDirectory) { $OutputDirectory = Join-Path $temporary 'Results' }
    $OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
    New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $references = @('ScratchTest.exe', 'ScratchUtility.dll', 'Primitives.dll', 'FileParser.dll',
        'ScratchView.dll', 'ViewSupport.dll', 'Newtonsoft.Json.dll') |
        ForEach-Object { '/reference:' + (Join-Path $appCopy $_) }
    $runner = Join-Path $appCopy 'RegressionTests.exe'
    & $compiler /nologo /define:TRACE /target:exe "/out:$runner" /reference:System.Drawing.dll `
        /reference:System.Windows.Forms.dll /reference:System.Xml.Linq.dll $references `
        (Join-Path $PSScriptRoot 'RegressionTests.cs')
    if ($LASTEXITCODE -ne 0) { throw "Regression test compilation failed with exit code $LASTEXITCODE." }
    Push-Location $workingDirectory
    try {
        & $runner $SampleDirectory $OutputDirectory $SkipInstalledPathChecks.IsPresent.ToString()
        if ($LASTEXITCODE -ne 0) { throw "Regression tests failed with exit code $LASTEXITCODE." }
    } finally {
        Pop-Location
    }
} finally {
    Remove-Item -LiteralPath $temporary -Recurse -Force
}
