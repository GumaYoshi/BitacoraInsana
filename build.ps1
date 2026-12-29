$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Se requiere .NET Framework 4.8 en Windows de 64 bits.'
}

Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path 'dist' -Force | Out-Null
    $arguments = @(
        '/nologo', '/codepage:65001', '/target:winexe', '/out:dist\BitacoraInsana.exe'
        '/win32icon:logo.ico', '/resource:logo.png,Logo'
        '/r:System.Xaml.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll'
        "/r:$framework\WPF\WindowsBase.dll"
        "/r:$framework\WPF\PresentationCore.dll"
        "/r:$framework\WPF\PresentationFramework.dll"
        '/resource:src\Board.xaml,Board'
        '/resource:src\Editor.xaml,Editor'
        '/resource:src\State.xaml,State'
        'src\Widget.cs', 'src\Placement.cs'
    )
    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) { throw 'Error al compilar BitacoraInsana.' }
    Write-Output (Resolve-Path 'dist\BitacoraInsana.exe').Path
} finally {
    Pop-Location
}
