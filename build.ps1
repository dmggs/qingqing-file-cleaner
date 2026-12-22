param(
    [string]$OutFile = (Join-Path $PSScriptRoot "dist\微信与浏览器文件清理工具.exe")
)

$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) {
    throw "未找到 Windows 内置 C# 编译器：$csc"
}

$outFull = [System.IO.Path]::GetFullPath($OutFile)
$outDir = [System.IO.Path]::GetDirectoryName($outFull)
if (-not (Test-Path -LiteralPath $outDir)) {
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null
}

$srcPath = Join-Path $PSScriptRoot "Program.cs"
$uiPath = Join-Path $PSScriptRoot "ui.html"
$icoPath = Join-Path $PSScriptRoot "app.ico"
$pngPath = Join-Path $PSScriptRoot "app-icon.png"

foreach ($required in @($srcPath, $uiPath, $icoPath, $pngPath)) {
    if (-not (Test-Path -LiteralPath $required)) {
        throw "缺少必要文件：$required"
    }
}

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:x64",
    "/utf8output",
    "/r:Microsoft.VisualBasic.dll",
    "/r:System.Web.Extensions.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    "/win32icon:$icoPath",
    "/resource:$uiPath,ui.html",
    "/resource:$icoPath,app.ico",
    "/resource:$pngPath,app-icon.png",
    "/out:$outFull",
    $srcPath
)

Write-Host "正在编译 64 位单文件可执行程序..."
$output = & $csc @argsList 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host ($output | Out-String)
    throw "编译失败，退出码：$LASTEXITCODE"
}

$item = Get-Item -LiteralPath $outFull
$sizeKb = [Math]::Round($item.Length / 1024.0, 1)
Write-Host "编译成功：$($item.FullName) ($sizeKb KB)"
