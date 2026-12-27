param(
    [switch]$RebuildApp,
    [string]$PfxPath = "",
    [string]$PfxPassword = "",
    [string]$Version = "2.2.0.0",
    [string]$Publisher = "CN=Java21VisualTutor"
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ProjectRoot  = $PSScriptRoot
$CscExe       = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$FwDir        = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$DistDir      = Join-Path $ProjectRoot "dist"
$BuildDir     = Join-Path $ProjectRoot "build"
$PackDir      = Join-Path $ProjectRoot "packaging"
$AssetsDir    = Join-Path $PackDir "Assets"
$StagingDir   = Join-Path $BuildDir "msix_staging"
$PortStageDir = Join-Path $BuildDir "portable_staging"
$PackagerCs   = Join-Path $PackDir "MsixPackager.cs"
$PackagerExe  = Join-Path $BuildDir "MsixPackager.exe"
$ManifestSrc  = Join-Path $PackDir "AppxManifest.xml"
$GuideSrc     = Join-Path $ProjectRoot "INSTALL_GUIDE.md"
$GuideDist    = Join-Path $DistDir "安裝與使用教學.md"
$AppExe       = Join-Path $DistDir "Java21VisualTutorWpf.exe"
$AppIconSrc   = Join-Path $ProjectRoot "Assets\Java21VisualTutor.ico"
$ShortVer     = ($Version -replace '\.0$', '')
$MsixName     = "Java21VisualTutorWpf_${Version}_x64.msix"
$MsixOutPath  = Join-Path $DistDir $MsixName
$PortZipName  = "Java21VisualTutorWpf_${ShortVer}_Portable_x64.zip"
$PortZipPath  = Join-Path $DistDir $PortZipName
$CerOutPath   = Join-Path $DistDir "Java21VisualTutorWpf.cer"

Write-Host "=================================================================" -ForegroundColor Cyan
Write-Host "  Java21 Visual Tutor v$ShortVer — Portable & Windows MSIX Packager" -ForegroundColor Cyan
Write-Host "=================================================================" -ForegroundColor Cyan

# 1. Ensure main WPF executable exists (or rebuild + run all E2E/UI tests)
if ($RebuildApp -or -not (Test-Path $AppExe)) {
    Write-Host "`n[1/7] 重新建置並驗證純 C# WPF 主程式與全套 UI/UX 自動化測試..." -ForegroundColor Yellow
    & (Join-Path $ProjectRoot "Build.ps1")
    if ($LASTEXITCODE -ne 0) { throw "主程式建置或測試失敗！" }
} else {
    Write-Host "`n[1/7] 使用既有最新建置：$AppExe" -ForegroundColor Green
}

# 2. Sync Installation Guide & Build C# Portable Edition ZIP
Write-Host "`n[2/7] 同步打包 C# Portable 綠色免安裝版 ($PortZipName)..." -ForegroundColor Yellow
New-Item -ItemType Directory -Force -Path $BuildDir, $DistDir, $AssetsDir | Out-Null
if (Test-Path $GuideSrc) {
    Copy-Item $GuideSrc $GuideDist -Force
}
if (Test-Path $PortStageDir) { Remove-Item $PortStageDir -Recurse -Force }
$PortAssets = Join-Path $PortStageDir "Assets"
New-Item -ItemType Directory -Force -Path $PortStageDir, $PortAssets | Out-Null
Copy-Item $AppExe (Join-Path $PortStageDir "Java21VisualTutorWpf.exe") -Force
if (Test-Path $AppIconSrc) {
    Copy-Item $AppIconSrc (Join-Path $PortAssets "Java21VisualTutor.ico") -Force
}
if (Test-Path $GuideSrc) {
    Copy-Item $GuideSrc (Join-Path $PortStageDir "安裝與使用教學.md") -Force
}
# Clean any old portable zip versions
Get-ChildItem -Path $DistDir -Filter "Java21VisualTutorWpf_*_Portable_x64.zip" -ErrorAction SilentlyContinue | Remove-Item -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($PortStageDir, $PortZipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)
$PortZipKB = [math]::Round((Get-Item $PortZipPath).Length / 1KB, 1)
Write-Host "      -> Portable 綠色包完成：$PortZipPath ($PortZipKB KB)" -ForegroundColor Green

# 3. Compile Native AppxPackaging.dll MSIX Packager Tool
Write-Host "`n[3/7] 編譯原生 Windows AppxPackaging.dll MSIX 打包器..." -ForegroundColor Yellow
& $CscExe /nologo /target:exe /platform:x64 /optimize+ /utf8output `
    "/r:$FwDir\System.dll" `
    "/r:$FwDir\System.Core.dll" `
    "/r:$FwDir\System.Drawing.dll" `
    "/out:$PackagerExe" `
    $PackagerCs
if ($LASTEXITCODE -ne 0) { throw "編譯 MsixPackager.exe 失敗！" }
Write-Host "      -> 編譯成功：$PackagerExe" -ForegroundColor Green

# 4. Generate High-DPI Standard MSIX Brand Visual Assets (6 PNGs)
Write-Host "`n[4/7] 產生標準 MSIX 高解析度品牌視覺圖示組 (6 張 PNG)..." -ForegroundColor Yellow
& $PackagerExe --generate-assets $AssetsDir
if ($LASTEXITCODE -ne 0) { throw "產生 MSIX 視覺資產失敗！" }
Get-ChildItem $AssetsDir -Filter "*.png" | ForEach-Object {
    Write-Host ("      -> " + $_.Name + " (" + [math]::Round($_.Length / 1KB, 1) + " KB)") -ForegroundColor Cyan
}

# 5. Assemble Clean MSIX Staging Layout
Write-Host "`n[5/7] 組裝標準 MSIX 封裝結構 (AppxManifest.xml + EXE + Assets)..." -ForegroundColor Yellow
if (Test-Path $StagingDir) { Remove-Item $StagingDir -Recurse -Force }
$StageAssets = Join-Path $StagingDir "Assets"
New-Item -ItemType Directory -Force -Path $StagingDir, $StageAssets | Out-Null

# Sync Version & Publisher cleanly via XML DOM
$manifestDoc = New-Object System.Xml.XmlDocument
$manifestDoc.PreserveWhitespace = $true
$manifestDoc.Load($ManifestSrc)
$nsMgr = New-Object System.Xml.XmlNamespaceManager($manifestDoc.NameTable)
$nsMgr.AddNamespace("m", "http://schemas.microsoft.com/appx/manifest/foundation/windows10")
$idNode = $manifestDoc.SelectSingleNode("/m:Package/m:Identity", $nsMgr)
if ($null -eq $idNode) { throw "AppxManifest.xml 缺少 <Identity> 節點！" }
$idNode.SetAttribute("Version", $Version)
$idNode.SetAttribute("Publisher", $Publisher)
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$writerSettings = New-Object System.Xml.XmlWriterSettings
$writerSettings.Encoding = $utf8NoBom
$writerSettings.OmitXmlDeclaration = $false
$xmlWriter = [System.Xml.XmlWriter]::Create((Join-Path $StagingDir "AppxManifest.xml"), $writerSettings)
try { $manifestDoc.Save($xmlWriter) } finally { $xmlWriter.Dispose() }

Copy-Item $AppExe (Join-Path $StagingDir "Java21VisualTutorWpf.exe") -Force
Copy-Item (Join-Path $AssetsDir "*.png") $StageAssets -Force
if (Test-Path $AppIconSrc) {
    Copy-Item $AppIconSrc (Join-Path $StageAssets "Java21VisualTutor.ico") -Force
}

# Remove older MSIX versions in dist so only the latest synced MSIX remains
Get-ChildItem -Path $DistDir -Filter "Java21VisualTutorWpf_*_x64.msix" -ErrorAction SilentlyContinue | Remove-Item -Force

# 6. Pack .msix using Microsoft Official Windows AppxPackaging.dll COM API
Write-Host "`n[6/7] 呼叫 Windows 官方 AppxPackaging.dll 封裝正式 .msix ($MsixName)..." -ForegroundColor Yellow
& $PackagerExe --pack $StagingDir $MsixOutPath
if ($LASTEXITCODE -ne 0) { throw "MSIX 封裝失敗！" }

# 7. Digitally Sign .msix with SHA-256 Authenticode (AppxSignature.p7x via mssign32.dll + AppxSip.dll)
Write-Host "`n[7/7] 進行正式 SHA-256 Authenticode 數位簽章 (AppxSignature.p7x)..." -ForegroundColor Yellow
$CertsDir       = Join-Path $PackDir "certs"
$DefaultPfxPath = Join-Path $CertsDir "Java21VisualTutor_DevCodeSign.pfx"
$DefaultPfxPass = "Java21VisualTutor!MSIX"

$usePfxPath = $PfxPath
$usePfxPass = $PfxPassword

if ([string]::IsNullOrWhiteSpace($usePfxPath)) {
    $usePfxPath = $DefaultPfxPath
    $usePfxPass = $DefaultPfxPass
    if (-not (Test-Path $usePfxPath)) {
        Write-Host "      -> 產生標準 MSIX RSA-2048 SHA-256 程式碼簽署憑證 ($Publisher，效期 5 年)..." -ForegroundColor Cyan
        & $PackagerExe --create-cert $Publisher $usePfxPath $CerOutPath $usePfxPass
        if ($LASTEXITCODE -ne 0) { throw "建立 MSIX 程式碼簽署憑證失敗！" }
    } else {
        Write-Host "      -> 重用既有已信任簽署憑證：$usePfxPath" -ForegroundColor Cyan
    }
} else {
    if (-not (Test-Path $usePfxPath)) { throw "找不到指定的 PFX 憑證檔：$usePfxPath" }
    Write-Host "      -> 使用指定程式碼簽署憑證：$usePfxPath" -ForegroundColor Cyan
}

$cert = $null
try {
    $ephemeralFlags = [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet -bor [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::Exportable
    $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($usePfxPath, $usePfxPass, $ephemeralFlags)
} catch {
    $stdFlags = [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::Exportable
    $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($usePfxPath, $usePfxPass, $stdFlags)
}

[System.IO.File]::WriteAllBytes($CerOutPath, $cert.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Cert))
Write-Host ("      -> 已匯出公開憑證：$CerOutPath (Subject=" + $cert.Subject + ", Thumbprint=" + $cert.Thumbprint + ")") -ForegroundColor Green

& $PackagerExe --sign $MsixOutPath $usePfxPath $usePfxPass
if ($LASTEXITCODE -ne 0) { throw "MSIX 數位簽章失敗！" }

# Verify MSIX Structure + Manifest + BlockMap + Signature via Microsoft AppxPackaging.dll
Write-Host "`n[Verify] 透過 Windows 官方 AppxPackaging.dll (IAppxPackageReader) 與 Authenticode 驗證 .msix 完整性..." -ForegroundColor Yellow
& $PackagerExe --verify $MsixOutPath --require-signature
if ($LASTEXITCODE -ne 0) { throw "MSIX 結構與簽章驗證失敗！" }

$authSig = Get-AuthenticodeSignature -FilePath $MsixOutPath
if ($null -eq $authSig.SignerCertificate -or $authSig.SignerCertificate.Subject -ne $Publisher) {
    throw "Authenticode 簽署者與 AppxManifest Publisher 不符！"
}
if ($authSig.Status -eq "HashMismatch" -or $authSig.Status -eq "NotSigned") {
    throw "Authenticode 簽章雜湊驗證失敗！Status=$($authSig.Status) Message=$($authSig.StatusMessage)"
}
Write-Host ("  Authenticode     : Signer=" + $authSig.SignerCertificate.Subject + " (Status=" + $authSig.Status + ", Hash=SHA256)") -ForegroundColor Cyan
if ($authSig.Status -ne "Valid") {
    Write-Host ("  Trust Note       : " + $authSig.StatusMessage) -ForegroundColor DarkGray
}

# Update SHA256SUMS.txt for ALL synced distributables (Portable EXE + Portable ZIP + MSIX + CER)
$lines = @()
foreach ($file in @($AppExe, $PortZipPath, $MsixOutPath, $CerOutPath)) {
    if (Test-Path $file) {
        $h = (Get-FileHash -Path $file -Algorithm SHA256).Hash
        $lines += "$h  $(Split-Path $file -Leaf)"
    }
}
Set-Content -Path (Join-Path $DistDir "SHA256SUMS.txt") -Encoding UTF8 -Value ($lines -join "`r`n")

$MsixKB = [math]::Round((Get-Item $MsixOutPath).Length / 1KB, 1)
Write-Host "`n=================================================================" -ForegroundColor Green
Write-Host "  Portable 與正式 Windows .msix 雙版本同步封裝與驗證全部通過！" -ForegroundColor Green
Write-Host "  Portable 單檔：$AppExe" -ForegroundColor White
Write-Host "  Portable 壓縮：$PortZipPath ($PortZipKB KB)" -ForegroundColor White
Write-Host "  MSIX 安裝包  ：$MsixOutPath ($MsixKB KB)" -ForegroundColor White
Write-Host "  公開憑證     ：$CerOutPath" -ForegroundColor White
Write-Host "  安裝教學文件 ：$GuideDist" -ForegroundColor White
Write-Host "=================================================================" -ForegroundColor Green
