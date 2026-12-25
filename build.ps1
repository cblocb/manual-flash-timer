# Build and check a Windows Forms timer using the .NET Framework compiler.
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Could not find the .NET Framework C# compiler.' }

Push-Location -LiteralPath $PSScriptRoot
try {
    New-Item -ItemType Directory -Path build -Force | Out-Null
    $options = @('/nologo', '/optimize+', '/win32manifest:app.manifest',
                 '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll')
    & $compiler @options /target:winexe /out:build\ManualTimer.exe ManualTimer.cs
    if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
    & $compiler @options /target:exe /out:build\TimerTests.exe /reference:build\ManualTimer.exe ManualTimer.Tests.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
    & .\build\TimerTests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Timer checks failed.' }
    Write-Output 'Run .\build\ManualTimer.exe to open the timer.'
} finally {
    Pop-Location
}
