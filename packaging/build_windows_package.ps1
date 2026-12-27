param(
    [switch]$SkipTests,
    [string]$PortablePythonSource = ""
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$Stamp       = (Get-Date).ToString("yyyyMMdd_HHmmss")
$WorkDir     = Join-Path $ProjectRoot ("build\work_" + $Stamp)
$DistDir     = Join-Path $ProjectRoot "dist"
$StageDir    = Join-Path $WorkDir "stage\Java21VisualTutor"
$FinalPortDir = Join-Path $DistDir "Java21VisualTutor"
$IconPath    = Join-Path $PSScriptRoot "Java21VisualTutor.ico"
$CscExe      = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$Version     = "1.4.2"

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  Java21 Visual Tutor v$Version — Windows Application Packaging" -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan

if (-not (Test-Path $CscExe)) {
    throw "找不到 Windows .NET Framework C# 編譯器：$CscExe"
}

$PythonCmd = Get-Command python -ErrorAction SilentlyContinue
if (-not $PythonCmd) {
    throw "找不到系統 python 執行檔，請先確認 Python 3.10+ 已加入 PATH。"
}

# Resolve embeddable portable Python 3.10 runtime for zero-dependency Windows packaging
if (-not $PortablePythonSource) {
    $Candidates = @(
        (Join-Path $PSScriptRoot "vendor_python"),
        "C:\Users\admin\Projects\JAVA共學趣-Automation-Portable\runtime\python"
    )
    foreach ($cand in $Candidates) {
        if (Test-Path (Join-Path $cand "python.exe")) {
            $PortablePythonSource = $cand
            break
        }
    }
}

# Step 1: Run E2E Quality Gate
if (-not $SkipTests) {
    Write-Host "`n[1/8] 執行封裝前全端解析、SQLite 智慧學習庫與 HTTP E2E 測試 (Quality Gate)..." -ForegroundColor Yellow
    & python (Join-Path $ProjectRoot "tests\test_java21_tutor_e2e.py")
    if ($LASTEXITCODE -ne 0) {
        throw "封裝前測試未通過，中止建置程序！"
    }
    Write-Host "      -> 測試全數通過！" -ForegroundColor Green
} else {
    Write-Host "`n[1/8] 已依參數略過封裝前測試。" -ForegroundColor DarkYellow
}

# Step 2: Generate multi-resolution native Windows .ico icon
Write-Host "`n[2/8] 產生高解析多尺寸 Windows 圖示 (Java21VisualTutor.ico)..." -ForegroundColor Yellow
& python (Join-Path $PSScriptRoot "generate_icon.py")
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $IconPath)) {
    throw "無法產生應用程式圖示。"
}

# Prepare clean staging & output directories (lock-proof: stage in WorkDir first)
New-Item -ItemType Directory -Force -Path $WorkDir, $DistDir, $StageDir | Out-Null

# Step 3: Compile native Windows 64-bit Launcher & Uninstaller (.exe)
Write-Host "`n[3/8] 使用 .NET csc.exe 編譯原生 Windows 64-bit 主程式與解除安裝程式..." -ForegroundColor Yellow
$LauncherExe    = Join-Path $WorkDir "Java21VisualTutor.exe"
$UninstallerExe = Join-Path $WorkDir "Uninstall.exe"

& $CscExe /nologo /target:winexe /platform:x64 /optimize+ /utf8output `
    "/win32icon:$IconPath" `
    "/out:$LauncherExe" `
    /r:System.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Windows.Forms.dll `
    (Join-Path $PSScriptRoot "launcher\Java21VisualTutor.cs")
if ($LASTEXITCODE -ne 0) { throw "編譯 Java21VisualTutor.exe 失敗！" }

& $CscExe /nologo /target:winexe /platform:x64 /optimize+ /utf8output `
    "/win32icon:$IconPath" `
    "/out:$UninstallerExe" `
    /r:System.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Windows.Forms.dll `
    (Join-Path $PSScriptRoot "installer\Uninstaller.cs")
if ($LASTEXITCODE -ne 0) { throw "編譯 Uninstall.exe 失敗！" }
Write-Host "      -> 編譯成功：Java21VisualTutor.exe, Uninstall.exe" -ForegroundColor Green

# Step 4: Stage Portable Windows Application Bundle
Write-Host "`n[4/8] 組裝免安裝可攜式應用程式目錄 (dist\Java21VisualTutor)..." -ForegroundColor Yellow
Copy-Item $LauncherExe    (Join-Path $StageDir "Java21VisualTutor.exe")
Copy-Item $UninstallerExe (Join-Path $StageDir "Uninstall.exe")
Copy-Item $IconPath       (Join-Path $StageDir "Java21VisualTutor.ico")
if (Test-Path (Join-Path $ProjectRoot "README.md")) {
    Copy-Item (Join-Path $ProjectRoot "README.md") (Join-Path $StageDir "README.md")
}

# Copy app source (exclude __pycache__)
$StageApp = Join-Path $StageDir "app"
Copy-Item -Recurse -Force (Join-Path $ProjectRoot "app") $StageApp
Get-ChildItem -Path $StageApp -Recurse -Directory -Filter "__pycache__" | Remove-Item -Recurse -Force

# Create clean empty data directory for SQLite intelligent learning DB
New-Item -ItemType Directory -Force -Path (Join-Path $StageDir "data") | Out-Null

# Bundle embedded portable Python 3.10 runtime
$BundledRuntime = $false
if ($PortablePythonSource -and (Test-Path (Join-Path $PortablePythonSource "python.exe"))) {
    Write-Host "      -> 封裝獨立免安裝 Python 3.10 執行環境（來源：$PortablePythonSource）..." -ForegroundColor Cyan
    $StageRuntime = Join-Path $StageDir "runtime\python"
    New-Item -ItemType Directory -Force -Path $StageRuntime | Out-Null
    Copy-Item -Recurse -Force (Join-Path $PortablePythonSource "*") $StageRuntime
    $PthFiles = Get-ChildItem -Path $StageRuntime -Filter "python*._pth"
    foreach ($pf in $PthFiles) {
        $zipName = $pf.BaseName + ".zip"
        Set-Content -Path $pf.FullName -Encoding ASCII -Value @(
            $zipName,
            ".",
            "..\..",
            "..\..\app",
            "import site"
        )
    }
    $BundledRuntime = $true
} else {
    Write-Host "      -> 未指定獨立 Python Runtime，應用程式將自動偵測系統 Python。" -ForegroundColor DarkYellow
}

# Step 5: Smoke-test the compiled Portable Native Exe
Write-Host "`n[5/8] 執行封裝後原生執行檔健康檢查 (Java21VisualTutor.exe --check-health)..." -ForegroundColor Yellow
$StageExe = Join-Path $StageDir "Java21VisualTutor.exe"
$SmokeProc = Start-Process -FilePath $StageExe -ArgumentList "--check-health" -Wait -PassThru -NoNewWindow
if ($SmokeProc.ExitCode -ne 0) {
    throw "封裝後原生執行檔健康檢查失敗！ExitCode=$($SmokeProc.ExitCode)"
}
# Clean any sqlite file created during portable smoke test so installer ships clean DB
Get-ChildItem -Path (Join-Path $StageDir "data") -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force
Write-Host "      -> 原生可執行檔啟動內建 Python 與智慧學習 API 驗證通過！" -ForegroundColor Green

# Step 6: Build Portable ZIP Release & Sync Portable Folder (lock-proof if old dist exe is running)
Write-Host "`n[6/8] 壓縮產生可攜式發行套件 (Java21VisualTutor-Portable-Win64.zip)..." -ForegroundColor Yellow
$PortableZip = Join-Path $DistDir "Java21VisualTutor-Portable-Win64.zip"
if (Test-Path $PortableZip) { Remove-Item -Force $PortableZip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($StageDir, $PortableZip, [System.IO.Compression.CompressionLevel]::Optimal, $true)
$ZipMB = [math]::Round((Get-Item $PortableZip).Length / 1MB, 2)
Write-Host "      -> 產生完成：$PortableZip ($ZipMB MB)" -ForegroundColor Green

# Sync portable folder into dist\Java21VisualTutor (or versioned fallback if currently open)
$SyncedPortDir = $FinalPortDir
try {
    if (Test-Path $FinalPortDir) { Remove-Item -Recurse -Force $FinalPortDir -ErrorAction Stop }
    Copy-Item -Recurse -Force $StageDir $FinalPortDir -ErrorAction Stop
} catch {
    $SyncedPortDir = Join-Path $DistDir ("Java21VisualTutor-v" + $Version)
    if (Test-Path $SyncedPortDir) { Remove-Item -Recurse -Force $SyncedPortDir }
    Copy-Item -Recurse -Force $StageDir $SyncedPortDir
    Write-Host "      -> 偵測到舊版 dist\Java21VisualTutor 正在執行中，新版免安裝資料夾已輸出至：$SyncedPortDir" -ForegroundColor DarkYellow
}
$PublishedExe = Join-Path $SyncedPortDir "Java21VisualTutor.exe"

# Step 7: Compile Single-File Windows Setup Installer (.exe) embedding Portable ZIP payload
Write-Host "`n[7/8] 封裝單一執行檔 Windows GUI 安裝精靈 (Java21VisualTutor-Setup-Win64.exe)..." -ForegroundColor Yellow
$SetupExe = Join-Path $DistDir "Java21VisualTutor-Setup-Win64.exe"
& $CscExe /nologo /target:winexe /platform:x64 /optimize+ /utf8output `
    "/win32icon:$IconPath" `
    "/out:$SetupExe" `
    "/resource:$PortableZip,payload.zip" `
    /r:System.dll /r:System.Drawing.dll /r:System.Management.dll /r:System.Windows.Forms.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    (Join-Path $PSScriptRoot "installer\SetupWizard.cs")
if ($LASTEXITCODE -ne 0) { throw "封裝 Java21VisualTutor-Setup-Win64.exe 失敗！" }
$SetupMB = [math]::Round((Get-Item $SetupExe).Length / 1MB, 2)
Write-Host "      -> 產生完成：$SetupExe ($SetupMB MB)" -ForegroundColor Green

# Step 8: Automated End-to-End Silent Install Verification & Checksum Manifest
Write-Host "`n[8/8] 驗證單檔安裝程式解包部署與健康啟動，並產出 SHA-256 校驗清單..." -ForegroundColor Yellow
$TempInstallTest = Join-Path $WorkDir "install_verify_sandbox"
if (Test-Path $TempInstallTest) { Remove-Item -Recurse -Force $TempInstallTest }

$InstProc = Start-Process -FilePath $SetupExe -ArgumentList "/S", "/NOSHORTCUTS", "/D=$TempInstallTest" -Wait -PassThru -NoNewWindow
if ($InstProc.ExitCode -ne 0) {
    throw "安裝程式靜默測試失敗！ExitCode=$($InstProc.ExitCode)"
}
$InstalledExe = Join-Path $TempInstallTest "Java21VisualTutor.exe"
if (-not (Test-Path $InstalledExe)) {
    throw "安裝驗證失敗：找不到安裝後的 Java21VisualTutor.exe"
}
$InstSmoke = Start-Process -FilePath $InstalledExe -ArgumentList "--check-health" -Wait -PassThru -NoNewWindow
if ($InstSmoke.ExitCode -ne 0) {
    throw "安裝後程式啟動驗證失敗！ExitCode=$($InstSmoke.ExitCode)"
}
Remove-Item -Recurse -Force $TempInstallTest
Write-Host "      -> 安裝程式解包部署 + 獨立執行健康檢查 100% 通過！" -ForegroundColor Green

# Generate SHA256SUMS.txt & BUILD_MANIFEST.json
$Artifacts = @(
    $PublishedExe,
    $PortableZip,
    $SetupExe
)
$HashLines = @()
$ManifestItems = @()
foreach ($file in $Artifacts) {
    $fi = Get-Item $file
    $hash = (Get-FileHash -Path $file -Algorithm SHA256).Hash
    $rel = $fi.FullName.Substring($DistDir.Length + 1)
    $HashLines += "$hash  $rel"
    $ManifestItems += [ordered]@{
        file = $rel
        size_bytes = $fi.Length
        size_mb = [math]::Round($fi.Length / 1MB, 2)
        sha256 = $hash
    }
}
Set-Content -Path (Join-Path $DistDir "SHA256SUMS.txt") -Encoding UTF8 -Value $HashLines

$Manifest = [ordered]@{
    app_name = "Java21 Visual Tutor"
    version = $Version
    built_at = (Get-Date).ToString("yyyy-MM-ddTHH:mm:ssK")
    architecture = "win-x64"
    bundled_python_runtime = $BundledRuntime
    installer_verified = $true
    artifacts = $ManifestItems
}
$Manifest | ConvertTo-Json -Depth 5 | Set-Content -Path (Join-Path $DistDir "BUILD_MANIFEST.json") -Encoding UTF8

Write-Host "`n=================================================================" -ForegroundColor Green
Write-Host "  Java21 Visual Tutor Windows 封裝全部完成！輸出成品位於：" -ForegroundColor Green
Write-Host "  1. 免安裝桌面版  : $PublishedExe" -ForegroundColor White
Write-Host "  2. 可攜式壓縮包  : $PortableZip ($ZipMB MB)" -ForegroundColor White
Write-Host "  3. 標準安裝精靈  : $SetupExe ($SetupMB MB)" -ForegroundColor White
Write-Host "  4. 校驗與清單    : $(Join-Path $DistDir 'SHA256SUMS.txt')" -ForegroundColor White
Write-Host "=================================================================" -ForegroundColor Green
