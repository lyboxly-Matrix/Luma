param([switch]$TestBuild,[switch]$RefreshArt)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $cc=Join-Path $fw 'csc.exe'
    $common=@('/nologo','/platform:x64','/optimize+','/codepage:65001',"/lib:$fw\WPF",'/r:PresentationCore.dll,WindowsBase.dll,PresentationFramework.dll,System.Xaml.dll')
    if ($RefreshArt -or !(Test-Path sky.jpg) -or !(Test-Path Luma.ico) -or !(Test-Path mark.png)){
        & $cc @common /out:Art.exe Art.cs
        if($LASTEXITCODE){throw 'Art build failed'}
        & .\Art.exe
        if($LASTEXITCODE){throw 'Art generation failed'}
    }
    $extra=@('/target:winexe','/out:..\Luma.exe')
    if ($TestBuild) {$extra=@('/target:exe','/define:TEST','/out:..\LumaTest.exe')}
    & $cc @common @extra /win32manifest:app.manifest /win32icon:Luma.ico /resource:mark.png /resource:sky.jpg /r:System.Web.Extensions.dll,System.Windows.Forms.dll,WindowsFormsIntegration.dll,System.Drawing.dll Player.cs Engine.cs Widgets.cs Preview.cs Panels.cs Features.cs Captions.cs Style.cs Smoke.cs
    if($LASTEXITCODE){throw 'Player build failed'}
} finally {Pop-Location}
