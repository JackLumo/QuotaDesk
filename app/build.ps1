$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$dir = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
if (!(Test-Path "$dir\csc.exe")) { $dir = "$env:windir\Microsoft.NET\Framework\v4.0.30319" }
& "$dir\csc.exe" /nologo /codepage:65001 /out:MakeIcon.exe "/r:$dir\WPF\PresentationCore.dll" "/r:$dir\WPF\WindowsBase.dll" /r:System.Xaml.dll MakeIcon.cs
if ($LASTEXITCODE -ne 0) {throw 'Icon compilation failed.'}
& .\MakeIcon.exe
if ($LASTEXITCODE -ne 0) {throw 'Icon generation failed.'}
$opts = @('/nologo','/target:winexe','/codepage:65001','/optimize+','/out:QuotaDesk（额度管家）.exe','/resource:Icons.svg,Icons.svg','/resource:Lake.png,Lake.png','/resource:Balloon.png,Balloon.png','Sky.cs','LiveUsage.cs','LivePanel.cs','RefreshSettings.cs','/resource:Desk.xaml,Desk.xaml','/win32icon:QuotaDesk.ico','/resource:QuotaDesk.ico,Desk.ico',
    "/r:$dir\WPF\PresentationCore.dll", "/r:$dir\WPF\PresentationFramework.dll", "/r:$dir\WPF\WindowsBase.dll",
    '/r:System.Security.dll','/r:System.Windows.Forms.dll','/r:System.Xaml.dll','/r:System.Web.Extensions.dll','Diagnosis.cs','/r:System.Net.Http.dll','Subscription.cs','Resets.cs','Bridge.cs','Quota.cs','Desktop.cs','/r:System.Management.dll','Switch.cs','AutoClose.cs','WindowsHost.cs','SharedHistory.cs','SessionIndex.cs','TaskHistory.cs','ProjectSettings.cs','ProjectHistory.cs','Sidebar.cs','TaskPanel.cs',"/r:$env:windir\System32\WinMetadata\Windows.System.winmd","/r:$env:windir\System32\WinMetadata\Windows.Foundation.winmd","/r:$dir\System.Runtime.WindowsRuntime.dll","/r:$dir\System.Runtime.dll",'Views.cs','Desk.cs')
$opts += @('/r:System.Drawing.dll','AppTray.cs','Uninstall.cs','/resource:Uninstall.ps1,Uninstall.ps1')
$opts += @('CompressedHistory.cs','LocalLibrary.cs','LibraryPanel.cs')
$opts += @('TokenUsage.cs','TokenReader.cs','TokenPanel.cs')
$opts += & "$PSScriptRoot\dependencies.ps1"
& "$dir\csc.exe" @opts
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
