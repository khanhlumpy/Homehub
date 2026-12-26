$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force dist | Out-Null
& "$fw\csc.exe" /nologo /target:winexe /optimize /win32icon:CleanHub.ico /codepage:65001 /resource:Main.xaml /out:dist\CleanHub.exe /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Web.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Hub.cs Profiles.cs Rooms.cs Map.cs Connector.cs Preview.cs
if($LASTEXITCODE){throw 'Build failed'}
$p=Start-Process -FilePath "$PWD\dist\CleanHub.exe" -ArgumentList '--test' -Wait -PassThru -WindowStyle Hidden
if($p.ExitCode){throw "Tests failed ($($p.ExitCode))"}
Write-Output 'Build and offline tests passed.'
