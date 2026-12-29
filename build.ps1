$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force dist | Out-Null
$rev='d2f75f573b936713259290ea8c2b16c8551a6ef6'
$archive="$PWD/dist/connector.zip"
if(!(Test-Path $archive)){
    Invoke-WebRequest "https://codeload.github.com/xeodou/xiaomi-home-cli/zip/$rev" -OutFile $archive
}
if((Get-FileHash $archive).Hash -ne '0A5420352593217B0EB0CBBA899C413867D23DD02E432EE35C80505BA6C6E2DB'){throw 'Connector archive hash mismatch'}
$stage=Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$monitor="$PWD/dist/D9Monitor.exe"
try {
    Expand-Archive $archive $stage
    $src="$stage/xiaomi-home-cli-$rev"
    Copy-Item d9read.go,mapcloud.go $src
    Copy-Item d9frame.go "$src/internal/miot/"
    Push-Location $src
    try {
        go build -buildvcs=false -trimpath -ldflags='-s -w' -o $monitor d9read.go mapcloud.go
        if($LASTEXITCODE){throw 'Go build failed'}
    } finally { Pop-Location }
} finally {
    if((Split-Path $stage -Parent) -eq [IO.Path]::GetTempPath().TrimEnd('\') -and (Test-Path $stage)){Remove-Item -LiteralPath $stage -Recurse -Force}
}
$digest=(Get-FileHash $monitor).Hash.ToLowerInvariant()
Set-Content dist/MonitorDigest.cs ('static class MonitorDigest {public const string SHA256="'+$digest+'";}') -Encoding ascii
& "$fw\csc.exe" /nologo /target:winexe /optimize /win32icon:CleanHub.ico /codepage:65001 /resource:Main.xaml /resource:rooms.xaml /resource:view.xaml /resource:products.png /resource:dist\D9Monitor.exe,D9Monitor.exe /out:dist\CleanHub.exe /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Web.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Hub.cs Imilab.cs Profiles.cs Rooms.cs Map.cs Connector.cs Preview.cs D9.cs Home.cs Parts.cs Theme.cs Editor.cs D9Rooms.cs dist\MonitorDigest.cs
if($LASTEXITCODE){throw 'Build failed'}
$p=Start-Process -FilePath "$PWD\dist\CleanHub.exe" -ArgumentList '--test' -Wait -PassThru -WindowStyle Hidden
if($p.ExitCode){throw "Tests failed ($($p.ExitCode))"}
$p=Start-Process -FilePath "$PWD\dist\CleanHub.exe" -ArgumentList "--d9 --test" -Wait -PassThru -WindowStyle Hidden
if($p.ExitCode){throw "D9 tests failed ($($p.ExitCode))"}
Write-Output 'Build and offline tests passed.'
