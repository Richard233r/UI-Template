param([switch]$Verify,[switch]$PrepareResourcesOnly,[switch]$Package,[string]$Version='3.0',[string]$OutputDirectory='')
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = New-Object Text.UTF8Encoding($false)
$projectRoot = $PSScriptRoot
$sourceDir = Join-Path $projectRoot 'src'
if([string]::IsNullOrEmpty($Version)){ $Version='3.0' }
$verParts = $Version.Split('.')
$major = $verParts[0]
$minor = if($verParts.Length -ge 2){ $verParts[1] } else { '0' }
$patch = if($verParts.Length -ge 3){ $verParts[2] } else { '0' }
$assemblyVersion = "$major.$minor.$patch.0"
$productName = 'UI模板3.0'
$assemblyName = $productName
$outputDir = $OutputDirectory
if(!$outputDir){ $outputDir = Join-Path $projectRoot 'bin' }
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$compilerPath = Join-Path $projectRoot 'tools/roslyn/csc.exe'
$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$wpfDir = Join-Path $frameworkDir 'WPF'
$exePath = Join-Path $outputDir ($assemblyName + '.exe')
$compilerArgs = @('/nologo','/langversion:latest','/nullable:enable','/nowarn:CS8618,CS8622,CS8600,CS8601,CS8602,CS8603,CS8604,CS8625,CS8632','/target:winexe','/platform:anycpu','/optimize+','/utf8output','/codepage:65001','/main:UiTemplate.Bootstrap',('/out:'+$exePath))
foreach($assembly in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll')){ $compilerArgs += '/reference:' + (Join-Path $wpfDir $assembly) }
foreach($assembly in @('System.Xaml.dll','System.Xml.Linq.dll','System.Windows.Forms.dll','System.Drawing.dll')){ $compilerArgs += '/reference:' + (Join-Path $frameworkDir $assembly) }
$buildDir = Join-Path $env:TEMP ('UiTemplate-compile-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
$fontResources = Join-Path $buildDir ($assemblyName + '.g.resources')
$writer = New-Object System.Resources.ResourceWriter($fontResources)
$fontStream = [IO.File]::OpenRead((Join-Path $projectRoot 'assets/MiSans-Regular.ttf'))
try{ $writer.AddResource('resources/fonts/misans-regular.ttf',$fontStream,$true); $writer.Generate() } finally { $writer.Dispose(); $fontStream.Dispose() }
$compilerArgs += '/resource:' + $fontResources + ',' + $assemblyName + '.g.resources'
$compilerArgs += '/resource:' + (Join-Path $projectRoot 'assets/avatar.ico') + ',Template.AppIcon.ico'
$compilerArgs += '/win32icon:' + (Join-Path $projectRoot 'assets/avatar.ico')
$compilerArgs += '/resource:' + (Join-Path $projectRoot 'assets/default-home.png') + ',Template.DefaultHome.png'
foreach($notice in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'licenses') -File){ $compilerArgs += '/resource:' + $notice.FullName + ',Licenses.' + $notice.Name }
foreach($library in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'lib') -Filter '*.dll'){
 $compilerArgs += '/reference:' + $library.FullName
 $compilerArgs += '/resource:' + $library.FullName + ',Dependencies.' + $library.Name
}
foreach($file in @('MainWindow.xaml','Resources.xaml')){ $compilerArgs += '/resource:' + (Join-Path $sourceDir $file) + ',Template.' + $file }
foreach($page in Get-ChildItem -LiteralPath (Join-Path $sourceDir 'Pages') -Filter '*.xaml'){ $compilerArgs += '/resource:' + $page.FullName + ',Template.Pages.' + $page.Name }
foreach($file in @('Bootstrap.cs','InstanceGuard.cs','ProductInfo.cs','App.cs','StartController.cs','NavigationCustomization.cs','SettingsController.cs','SettingsRendering.cs','ChangelogDialog.cs','NotificationCenter.cs','NotificationsController.cs','AnimatedNavigationSelectionIndicatorBehavior.cs')){ $compilerArgs += Join-Path $sourceDir $file }
$assemblyInfo = Join-Path $buildDir ($assemblyName + '.AssemblyInfo.cs')
[IO.File]::WriteAllText($assemblyInfo,('[assembly:System.Reflection.AssemblyTitle("'+$productName+'")]'+[Environment]::NewLine+'[assembly:System.Reflection.AssemblyProduct("UiTemplate")]'+[Environment]::NewLine+'[assembly:System.Reflection.AssemblyVersion("'+$assemblyVersion+'")]'+[Environment]::NewLine+'[assembly:System.Reflection.AssemblyFileVersion("'+$assemblyVersion+'")]'),[Text.Encoding]::UTF8)
$compilerArgs += $assemblyInfo
if($PrepareResourcesOnly){ return }
try {
 & $compilerPath @compilerArgs
 if($LASTEXITCODE -ne 0){ throw 'Build failed.' }
} finally {
 foreach($generated in @($fontResources,$assemblyInfo)){ if($generated -and (Test-Path -LiteralPath $generated)){ [IO.File]::Delete($generated) } }
}
Write-Host ('Built: ' + $exePath)
if($Verify){
 $report = Join-Path $outputDir 'verification.txt'
 if(Test-Path -LiteralPath $report){ Remove-Item -LiteralPath $report }
 $process = Start-Process -FilePath $exePath -ArgumentList '--verify' -PassThru -WindowStyle Hidden
 if(-not $process.WaitForExit(30000)){ $process.Kill(); throw 'Verification timed out.' }
 if($process.ExitCode -ne 0){ if(Test-Path -LiteralPath $report){ Get-Content -LiteralPath $report }; $startupError = Join-Path ([IO.Path]::GetTempPath()) 'UiTemplate-startup-error.txt'; if(Test-Path -LiteralPath $startupError){ Get-Content -LiteralPath $startupError }; throw ('Verification failed: ' + $process.ExitCode) }
 Get-Content -LiteralPath $report
}
if($Package){
 $packageDir = if($env:UITEMPLATE_PACKAGE_DIR){ $env:UITEMPLATE_PACKAGE_DIR } else { Join-Path $projectRoot 'dist' }
 New-Item -ItemType Directory -Path $packageDir -Force | Out-Null
 $stage = Join-Path $packageDir ('_stage/' + $assemblyName + '-源码')
 if(Test-Path -LiteralPath (Join-Path $packageDir '_stage')){ Remove-Item -LiteralPath (Join-Path $packageDir '_stage') -Recurse -Force }
 New-Item -ItemType Directory -Path $stage -Force | Out-Null
 foreach($folder in @('assets','lib','licenses','src','tools')){ Copy-Item -LiteralPath (Join-Path $projectRoot $folder) -Destination $stage -Recurse -Force }
 New-Item -ItemType Directory -Path (Join-Path $stage 'bin') -Force | Out-Null
 Copy-Item -LiteralPath $exePath -Destination (Join-Path $stage ('bin/' + $assemblyName + '.exe')) -Force
 foreach($file in @('Build.cmd','Build.ps1','Run.cmd','README.md')){ Copy-Item -LiteralPath (Join-Path $projectRoot $file) -Destination $stage -Force }
 $zip = Join-Path $packageDir ($assemblyName + '-源码.zip')
 if(Test-Path -LiteralPath $zip){ Remove-Item -LiteralPath $zip -Force }
 Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
 Remove-Item -LiteralPath (Join-Path $packageDir '_stage') -Recurse -Force
 Write-Host ('Packaged: ' + $zip)
 $standaloneDir = Join-Path $packageDir ($assemblyName + '-独立版')
 if(Test-Path -LiteralPath $standaloneDir){ Remove-Item -LiteralPath $standaloneDir -Recurse -Force }
 New-Item -ItemType Directory -Path $standaloneDir -Force | Out-Null
 Copy-Item -LiteralPath $exePath -Destination (Join-Path $standaloneDir ($assemblyName + '.exe')) -Force
 $guide = @"
$assemblyName 独立版

1. 本文件夹里只有 $assemblyName.exe，双击即可运行，不需要安装。
2. 界面库、依赖与 MiSans 字体全部内嵌在 EXE 内，同目录不需要任何 DLL、配置或字体。
3. 运行需要 Windows 自带的 .NET Framework 4.8（Windows 10 1803 及以上默认自带）。
4. 设置保存在 %LOCALAPPDATA%\UiTemplate\settings.xml，与 EXE 所在位置无关，换文件夹不影响已有设置。

版权归属：本作归属 Richard阿辰，最终解释权归作者所有，任何人不得随意修改、转发或魔改。
"@
 [IO.File]::WriteAllText((Join-Path $standaloneDir '使用说明.txt'), $guide, (New-Object System.Text.UTF8Encoding($true)))
 Write-Host ('Standalone: ' + $standaloneDir)
}
