param([switch]$Preview)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('/nologo','/optimize+','/codepage:65001',"/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\WindowsBase.dll",'/r:System.Xaml.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xml.dll')
if($Preview -or !(Test-Path Ashley.ico)){
 & "$fx\csc.exe" @refs /target:exe /out:Render.exe Art.cs Portrait.cs Motion.cs /resource:Original.png,Ashley.Original.png Render.cs
 if($LASTEXITCODE){throw 'Render compile'}
 if($Preview){& .\Render.exe gif}else{& .\Render.exe}
 if($LASTEXITCODE){throw 'Render'}
}
if(Test-Path Pet.cs){
 & "$fx\csc.exe" @refs /target:winexe /win32icon:Ashley.ico /out:Ashley.exe Art.cs Portrait.cs Motion.cs /resource:Original.png,Ashley.Original.png Pet.cs Platform.cs
 if($LASTEXITCODE){throw 'App compile'}
}
