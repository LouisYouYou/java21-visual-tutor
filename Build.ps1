param(
    [switch]$SkipTests,
    [switch]$RenderSnapshots,
    [switch]$BuildMsix
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ProjectRoot = $PSScriptRoot
$CscExe      = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$WpfDir      = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$FwDir       = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$DistDir     = Join-Path $ProjectRoot "dist"
$BuildDir    = Join-Path $ProjectRoot "build"
$IconPath    = Join-Path $ProjectRoot "Assets\Java21VisualTutor.ico"
$AppExe      = Join-Path $DistDir "Java21VisualTutorWpf.exe"
$TestExe     = Join-Path $BuildDir "TestRunner.exe"

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  Java21 Visual Tutor (100% Pure C# WPF) — Build & Verification" -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan

if (-not (Test-Path $CscExe)) {
    throw "找不到 Windows .NET Framework C# 編譯器：$CscExe"
}

New-Item -ItemType Directory -Force -Path $DistDir, $BuildDir, (Join-Path $DistDir "Assets") | Out-Null
if (Test-Path $IconPath) {
    Copy-Item $IconPath (Join-Path $DistDir "Assets\Java21VisualTutor.ico") -Force
    Copy-Item $IconPath (Join-Path $DistDir "Java21VisualTutor.ico") -Force
}

$CoreSources = @(
    "src\Config\AppConfig.cs",
    "src\Models\TutorModels.cs",
    "src\Data\Java21Samples.cs",
    "src\Data\Java21QuestionBank.cs",
    "src\Data\SqliteInterop.cs",
    "src\Data\LearningDatabase.cs",
    "src\Engine\Java21DeepExplainer.cs",
    "src\Engine\Java21UmlEngine.cs",
    "src\Engine\Java21SmartQuizGenerator.cs",
    "src\Engine\Java21Analyzer.cs",
    "src\Engine\UmlSvgExporter.cs",
    "src\Engine\LocalJdkRunner.cs",
    "src\UI\Theme.cs",
    "src\UI\SystemTrayManager.cs",
    "src\UI\ExplanationsView.cs",
    "src\UI\FlowchartCanvas.cs",
    "src\UI\MemoryAnimatorView.cs",
    "src\UI\UmlDiagramCanvas.cs",
    "src\UI\QuizView.cs",
    "src\UI\DashboardView.cs",
    "src\UI\MainWindow.cs"
) | ForEach-Object { Join-Path $ProjectRoot $_ }

$AppSources  = $CoreSources + (Join-Path $ProjectRoot "src\Program.cs")
$TestSources = $CoreSources + (Join-Path $ProjectRoot "tests\Java21VisualTutorWpf.Tests.cs")

$Refs = @(
    "/r:$FwDir\System.dll",
    "/r:$FwDir\System.Core.dll",
    "/r:$FwDir\System.Drawing.dll",
    "/r:$FwDir\System.Web.Extensions.dll",
    "/r:$FwDir\System.Windows.Forms.dll",
    "/r:$FwDir\System.Xaml.dll",
    "/r:$WpfDir\WindowsBase.dll",
    "/r:$WpfDir\PresentationCore.dll",
    "/r:$WpfDir\PresentationFramework.dll"
)

# 1. Compile Main Pure C# WPF Desktop Executable
Write-Host "`n[1/4] 編譯純 C# WPF 原生桌面應用程式 (dist\Java21VisualTutorWpf.exe)..." -ForegroundColor Yellow
$AppArgs = @("/nologo", "/target:winexe", "/platform:x64", "/optimize+", "/utf8output", "/out:$AppExe")
if (Test-Path $IconPath) { $AppArgs += "/win32icon:$IconPath" }
$AppArgs += $Refs
$AppArgs += $AppSources
& $CscExe @AppArgs
if ($LASTEXITCODE -ne 0) { throw "編譯 Java21VisualTutorWpf.exe 失敗！" }
$ExeKB = [math]::Round((Get-Item $AppExe).Length / 1KB, 1)
Write-Host "      -> 編譯成功：$AppExe ($ExeKB KB，零外部依賴)" -ForegroundColor Green

# 2. Run Compiled App Health Check
Write-Host "`n[2/4] 執行原生執行檔健康檢查 (Java21VisualTutorWpf.exe --check-health)..." -ForegroundColor Yellow
$HealthProc = Start-Process -FilePath $AppExe -ArgumentList "--check-health" -Wait -PassThru -NoNewWindow
if ($HealthProc.ExitCode -ne 0) { throw "原生執行檔 --check-health 失敗！ExitCode=$($HealthProc.ExitCode)" }
Write-Host "      -> SQLite (winsqlite3.dll) + 18 大核心觀念健康檢查通過！" -ForegroundColor Green

# 3. Compile & Execute Automated E2E Test Suite
if (-not $SkipTests) {
    Write-Host "`n[3/4] 編譯並執行完整 C# 自動化 E2E 品質驗證套件..." -ForegroundColor Yellow
    $TestArgs = @("/nologo", "/target:exe", "/platform:x64", "/utf8output", "/out:$TestExe") + $Refs + $TestSources
    & $CscExe @TestArgs
    if ($LASTEXITCODE -ne 0) { throw "編譯 TestRunner.exe 失敗！" }
    & $TestExe
    if ($LASTEXITCODE -ne 0) { throw "自動化 E2E 測試失敗！" }
} else {
    Write-Host "`n[3/4] 已略過自動化測試。" -ForegroundColor DarkYellow
}

# 4. Optional Headless WPF Visual Snapshot Rendering
if ($RenderSnapshots) {
    $SnapDir = Join-Path $BuildDir "snapshots"
    Write-Host "`n[4/4] 渲染全 9 大 WPF 視窗與 UML 2.5 向量圖截圖至 $SnapDir ..." -ForegroundColor Yellow
    $SnapProc = Start-Process -FilePath $AppExe -ArgumentList "--render-snapshots", $SnapDir -Wait -PassThru -NoNewWindow
    if ($SnapProc.ExitCode -ne 0) { throw "WPF 視覺截圖渲染失敗！ExitCode=$($SnapProc.ExitCode)" }
    Get-ChildItem $SnapDir -Filter "*.png" | ForEach-Object {
        Write-Host ("      -> " + $_.Name + " (" + [math]::Round($_.Length / 1KB, 1) + " KB)") -ForegroundColor Cyan
    }
}

# Generate SHA-256 checksum
$Hash = (Get-FileHash -Path $AppExe -Algorithm SHA256).Hash
Set-Content -Path (Join-Path $DistDir "SHA256SUMS.txt") -Encoding UTF8 -Value "$Hash  Java21VisualTutorWpf.exe"

Write-Host "`n=================================================================" -ForegroundColor Green
Write-Host "  建置與驗證全部通過！" -ForegroundColor Green
Write-Host "  原生單檔 WPF 執行檔：$AppExe ($ExeKB KB)" -ForegroundColor White
Write-Host "  SHA-256            ：$Hash" -ForegroundColor White
Write-Host "=================================================================" -ForegroundColor Green

if ($BuildMsix) {
    & (Join-Path $ProjectRoot "Package_MSIX.ps1")
    if ($LASTEXITCODE -ne 0) { throw "MSIX 封裝失敗！" }
}
