param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (!(Test-Path "$fw\csc.exe")) { $fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    $compiler=Join-Path $fw 'csc.exe'
    $flags=@('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/win32manifest:app.manifest','/win32icon:Scrollbox.ico','/resource:Shell.xaml,Shell.xaml',
        "/reference:$fw\WPF\WindowsBase.dll","/reference:$fw\WPF\PresentationCore.dll","/reference:$fw\WPF\PresentationFramework.dll",
        '/reference:System.Xaml.dll','/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Xml.dll',
        'Scrolling.cs','Overlay.cs','App.cs')
    if ($Test) {
        $dest=Join-Path $env:TEMP ('ScrollboxCheck-'+[Guid]::NewGuid().ToString('N'))
        New-Item -Path $dest -ItemType Directory | Out-Null
        $exe=Join-Path $dest 'Check.exe'
        & $compiler /target:exe /define:LOCAL_TEST /main:Scrollbox.Check "/out:$exe" @flags Check.cs
        if ($LASTEXITCODE -ne 0) { throw "Test compilation failed" }
        Write-Output "Test files in $dest"
        & $exe
        if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
    } else {
        & $compiler /target:winexe /main:Scrollbox.Program /out:..\Scrollbox.exe @flags
        if ($LASTEXITCODE -ne 0) { throw "Build failed" }
        Get-Item -LiteralPath ..\Scrollbox.exe | Select-Object FullName,Length
    }
} finally {
    Pop-Location
}

