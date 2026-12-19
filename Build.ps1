param([switch]$Test,[switch]$UiTest)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $fw 'csc.exe'
$null=New-Item -ItemType Directory -Path '.\app' -Force
if((Get-FileHash -LiteralPath 'yaml\lib\net47\YamlDotNet.dll').Hash -ne '9172F0758ED76963E0EDE3B5CA9A1FB5B82F64C7E7A92CB3A6DE39EFA933A668'){throw 'Unexpected YamlDotNet binary'}
$opt=@('/nologo','/warn:4','/optimize+','/codepage:65001','/platform:x64','/reference:yaml\lib\net47\YamlDotNet.dll','/resource:yaml\lib\net47\YamlDotNet.dll,YamlDotNet.dll','/win32manifest:app.manifest')
$ref=@('System','System.Core','System.Xml','System.Runtime.Serialization','System.Security','System.Web','System.Net.Http','System.Web.Extensions','System.Drawing','System.Windows.Forms') | ForEach-Object {"/reference:$fw\$_.dll"}
$files=@{'xray.exe'='1CA7A2CF61BA2C5D20B21A80D405B57933939751081CB289F07BD8DDF7CC3185';'wintun.dll'='E5DA8447DC2C320EDC0FC52FA01885C103DE8C118481F683643CACC3220DAFCE'}
foreach($f in $files.Keys){
  $out=Join-Path $PSScriptRoot "app\$f.gz"
  if(Test-Path -LiteralPath ".\xray\$f.gz"){
   Copy-Item -LiteralPath ".\xray\$f.gz" -Destination $out -Force
  }else{
   if((Get-FileHash -LiteralPath ".\xray\$f").Hash -ne $files[$f]){throw "Unexpected file: $f"}
   $s=[IO.File]::OpenRead((Join-Path $PSScriptRoot "xray\$f"))
   try{
    $stream=[IO.File]::Create($out)
    try{
     $g=[IO.Compression.GZipStream]::new($stream,[IO.Compression.CompressionLevel]::Optimal)
     try{$s.CopyTo($g)}finally{$g.Dispose()}
    }finally{$stream.Dispose()}
   }finally{$s.Dispose()}
  }
  $compressed=[IO.File]::OpenRead($out)
  try{
   $reader=[IO.Compression.GZipStream]::new($compressed,[IO.Compression.CompressionMode]::Decompress)
   try{$actual=(Get-FileHash -InputStream $reader -Algorithm SHA256).Hash}finally{$reader.Dispose()}
  }finally{$compressed.Dispose()}
  if($actual -ne $files[$f]){throw "Embedded binary verification failed: $f"}
  $opt+="/resource:app\$f.gz,$f.gz"
}
$opt+=@('/resource:xray\LICENSE,Xray.txt','/resource:xray\LICENSE-Wintun,Wintun.txt','/resource:yaml-src\LICENSE.txt,YamlDotNet.txt')
$src=@('Profiles.cs','Preferences.cs','Core.cs','Routing.cs','Session.cs','Program.cs','Diagnostics.cs','TunnelNetworks.cs','NetworkApps.cs','UdpActivity.cs')
& $csc /nologo /target:exe /codepage:65001 /out:app\IconBuilder.exe /r:System.Drawing.dll Icon.cs
if($LASTEXITCODE){throw 'Icon compilation failed'}
& .\app\IconBuilder.exe
if($LASTEXITCODE){throw 'Icon generation failed'}
$opt+=@('/win32icon:app\333.ico')
$src+=@('PixelFont.cs','Art.cs','Window.cs','Main.cs','Screens.cs','Health.cs','Finder.cs','Signal.cs','Groups.cs','Tray.cs')
$src+=@('Compact.cs','Hints.cs','NetworkEvents.cs','Storage.cs','Settings.cs','Welcome.cs','Display.cs','AppPicker.cs')
& $csc @ref @opt /target:winexe /out:app\333.exe @src
if($LASTEXITCODE){throw 'Compilation failed'}
if($Test){
 & $csc /nologo /codepage:65001 /platform:x64 /target:winexe /reference:app\333.exe /out:app\HeadlessTest.exe HeadlessTest.cs
 if($LASTEXITCODE){throw 'Headless test compilation failed'}
 $probe=Start-Process -FilePath "$PSScriptRoot\app\HeadlessTest.exe" -WindowStyle Hidden -Wait -PassThru
 if($probe.ExitCode){throw "Xray console or clean shutdown check failed (code $($probe.ExitCode))"}
 Write-Output 'OK Xray has no visible console and exits cleanly on a private Ctrl+C'
}
if($Test -or $UiTest){
 & $csc @ref @opt /target:exe /main:Three.Tests /out:app\Checks.exe @src Tests.cs RouteTests.cs UiChecks.cs FeatureTests.cs PortabilityTests.cs NetworkAppTests.cs
 if($LASTEXITCODE){throw 'Test compilation failed'}
 if($Test){& .\app\Checks.exe}else{& .\app\Checks.exe --ui}
 if($LASTEXITCODE){throw 'Test run failed'}
}
