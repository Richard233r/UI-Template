param([switch]$Verify, [switch]$PrepareResourcesOnly, [switch]$Bump, [switch]$Package)
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$sourceDir = Join-Path $projectRoot 'src'
$outputDir = Join-Path $projectRoot 'bin'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
# One version file drives the window title, about dialog, changelog and the package name.
$versionFile = Join-Path $projectRoot 'version.txt'
$version = (Get-Content -LiteralPath $versionFile -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'version.txt 应包含三段版本号，例如 2.0.1' }
if ($Bump) {
    $v = [Version]$version
    $version = '{0}.{1}.{2}' -f $v.Major,$v.Minor,($v.Build+1)
    Set-Content -LiteralPath $versionFile -Value $version -Encoding ascii
}
$versionSource = Join-Path $sourceDir 'Version.g.cs'
$versionCode = @"
namespace UiTemplate
{
    internal static class AppVersion
    {
        internal const string Number = "$version";
        internal static string Label(bool english) { return (english ? "UI Template v" : "UI模板 v") + Number; }
        internal static string Label(string language) { return Label(language == "en-US"); }
    }
}
"@
[IO.File]::WriteAllText($versionSource, $versionCode, (New-Object System.Text.UTF8Encoding($false)))
Write-Host ('Version: v' + $version)
$compilerPath = Join-Path $projectRoot 'tools/roslyn/csc.exe'
$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
$wpfDir = Join-Path $frameworkDir 'WPF'
$exePath = Join-Path $outputDir 'UI模板.exe'
$compilerArgs = @('/nologo', '/deterministic+', '/langversion:latest', '/nullable:enable', '/nowarn:CS8618,CS8622,CS8600,CS8601,CS8602,CS8603,CS8604,CS8625,CS8632', '/target:winexe', '/platform:anycpu', '/optimize+', '/utf8output', '/codepage:65001', '/main:UiTemplate.Bootstrap', ('/out:' + $exePath))
foreach ($assembly in @('PresentationFramework.dll', 'PresentationCore.dll', 'WindowsBase.dll')) { $compilerArgs += '/reference:' + (Join-Path $wpfDir $assembly) }
$compilerArgs += '/reference:' + (Join-Path $frameworkDir 'System.Xaml.dll')
$compilerArgs += '/reference:System.Xml.Linq.dll'
$compilerArgs += '/reference:System.Windows.Forms.dll'
$compilerArgs += '/reference:System.Drawing.dll'
$fontPath = Join-Path $projectRoot 'assets/MiSans-Regular.ttf'
$fontResources = Join-Path $projectRoot 'work/UiTemplate.g.resources'
New-Item -ItemType Directory -Path (Split-Path $fontResources) -Force | Out-Null
$writer = New-Object System.Resources.ResourceWriter($fontResources)
$fontStream = [IO.File]::OpenRead($fontPath)
try { $writer.AddResource('resources/fonts/misans-regular.ttf', $fontStream, $true); $writer.Generate() } finally { $writer.Dispose(); $fontStream.Dispose() }
$compilerArgs += '/resource:' + $fontResources + ',' + [IO.Path]::GetFileNameWithoutExtension($exePath) + '.g.resources'
$iconPath = Join-Path $projectRoot 'assets/AppIcon.ico'
$compilerArgs += '/win32icon:' + $iconPath
$compilerArgs += '/resource:' + $iconPath + ',Assets.AppIcon.ico'
foreach($notice in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'licenses') -File){ $compilerArgs += '/resource:' + $notice.FullName + ',Licenses.' + $notice.Name }
foreach ($library in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'lib') -Filter '*.dll') {
    $compilerArgs += '/reference:' + $library.FullName
    $compilerArgs += '/resource:' + $library.FullName + ',Dependencies.' + $library.Name
}
foreach ($file in @('MainWindow.xaml','Resources.xaml')) { $compilerArgs += '/resource:' + (Join-Path $sourceDir $file) + ',App.' + $file }
foreach ($page in Get-ChildItem -LiteralPath (Join-Path $sourceDir 'Pages') -Filter '*.xaml') { $compilerArgs += '/resource:' + $page.FullName + ',App.Pages.' + $page.Name }
foreach ($file in @('Bootstrap.cs','App.cs','Version.g.cs','SettingsController.cs','SettingsRendering.cs','HomePage.cs','TemplateList.cs','ChangelogDialog.cs','NotificationCenter.cs','NotificationController.cs')) { $compilerArgs += Join-Path $sourceDir $file }
if ($PrepareResourcesOnly) { return }
& $compilerPath @compilerArgs
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host ('Built: ' + $exePath)
if ($Verify) {
    $report = Join-Path $outputDir 'verification.txt'
    if(Test-Path -LiteralPath $report){ Remove-Item -LiteralPath $report }
    $process = Start-Process -FilePath $exePath -ArgumentList '--verify' -PassThru -WindowStyle Hidden
    if (-not $process.WaitForExit(30000)) { $process.Kill(); throw 'Verification timed out.' }
    if ($process.ExitCode -ne 0) { if(Test-Path -LiteralPath $report){Get-Content -LiteralPath $report}; $startupError = Join-Path ([IO.Path]::GetTempPath()) 'UiTemplate-startup-error.txt'; if(Test-Path -LiteralPath $startupError){Get-Content -LiteralPath $startupError}; throw ('Verification failed: ' + $process.ExitCode) }
    Get-Content -LiteralPath $report
}
if ($Package) {
    $dest = if ($env:UITEMPLATE_PACKAGE_DIR) { $env:UITEMPLATE_PACKAGE_DIR } else { Join-Path $projectRoot 'dist' }
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    $baseName = "UI模板-v$version"
    Copy-Item -LiteralPath $exePath -Destination (Join-Path $dest "$baseName.exe") -Force
    Copy-Item -LiteralPath (Join-Path $projectRoot 'CHANGELOG.md') -Destination (Join-Path $dest "$baseName-更新日志.md") -Force
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zipPath = Join-Path $dest "$baseName-源码.zip"
    $temp = "$zipPath.$([guid]::NewGuid()).tmp"
    $zip = [IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = foreach ($folder in 'assets','lib','licenses','src','tools') { Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -File -Recurse }
        $files += foreach ($name in 'Build.cmd','Build.ps1','Run.cmd','Demo.cmd','README.md','CHANGELOG.md','version.txt','bin/UI模板.exe') { Get-Item -LiteralPath (Join-Path $projectRoot $name) }
        foreach ($file in $files) {
            $relative = $file.FullName.Substring($projectRoot.Length+1).Replace('\','/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$relative) | Out-Null
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath $temp -Destination $zipPath -Force
    Write-Host "Packaged: $dest"
}
