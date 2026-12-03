<#
.SYNOPSIS
    把 WebGL 构建产物推到 itch.io（用 butler，支持增量更新）。

.DESCRIPTION
    先把 Builds/WebGL 目录（index.html 必须在根目录）推到 <user>/<game>:<channel>。
    itch.io 上要先建好项目页（Draft 即可），否则 butler 会报 no such project。

.EXAMPLE
    .\push_itch.ps1 -User myname -Game fireball -Version 1.0.0
    .\push_itch.ps1 -User myname -Game fireball -Version 1.0.1 -Channel html5 -DryRun
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$User,
    [Parameter(Mandatory = $true)][string]$Game,
    [string]$Version = "1.0.0",
    [string]$Channel = "html5",
    [string]$BuildDir = (Join-Path $PSScriptRoot "..\Builds\WebGL"),
    [string]$Butler = "",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

function Write-Step($text) { Write-Host "==> $text" -ForegroundColor Cyan }

# ---------- 1. 找 butler ----------
if (-not $Butler) {
    $cmd = Get-Command butler -ErrorAction SilentlyContinue
    if ($cmd) { $Butler = $cmd.Source }

    $candidates = @(
        "$env:LOCALAPPDATA\itch\butler\butler.exe",
        "$env:USERPROFILE\.local\bin\butler.exe",
        "$env:ProgramFiles\itch\butler\butler.exe"
    )
    if (-not $Butler) {
        $Butler = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
}

if (-not $Butler -or -not (Test-Path $Butler)) {
    Write-Host "没有找到 butler。装一个（三选一）：" -ForegroundColor Yellow
    Write-Host "  1) 安装 itch.io App，butler 会随附在 $env:LOCALAPPDATA\itch\butler\"
    Write-Host "  2) scoop install butler    /    choco install butler"
    Write-Host "  3) 直接下载 https://broth.itch.zone/butler/windows-amd64/LATEST/archive/default"
    Write-Host "装好后重新执行，或用 -Butler 指定路径。"
    exit 1
}

Write-Step "butler: $Butler"

# ---------- 2. 检查产物 ----------
$BuildDir = (Resolve-Path $BuildDir).Path
$index = Join-Path $BuildDir "index.html"
if (-not (Test-Path $index)) {
    throw "在 $BuildDir 里没找到 index.html。WebGL 的 zip/目录必须让 index.html 位于根目录。"
}

$sizeMb = [math]::Round(((Get-ChildItem $BuildDir -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 1)
Write-Step "产物: $BuildDir ($sizeMb MB)"

$target = "$User/$Game`:$Channel"
$revision = "https://$User.itch.io/$Game"

# ---------- 3. 登录状态 ----------
if (-not $DryRun) {
    $status = & $Butler status "$User/$Game" 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0 -or $status -match "not logged in|no such user") {
        Write-Step "需要先登录 itch.io（会打开浏览器）"
        & $Butler login
        if ($LASTEXITCODE -ne 0) { throw "butler login 失败" }
    }
}

# ---------- 4. 推送 ----------
$butlerArgs = @("push", "`"$BuildDir`"", $target, "--userversion", $Version)

Write-Step "butler push $BuildDir $target --userversion $Version"
if ($DryRun) {
    Write-Host "  （DryRun，没有真正上传）" -ForegroundColor Yellow
    Write-Host "  页面: $revision"
    exit 0
}

& $Butler @butlerArgs
if ($LASTEXITCODE -ne 0) {
    throw "butler push 失败（退出码 $LASTEXITCODE）。常见原因：页面还没建、用户名/游戏名写错、没登录。"
}

Write-Host ""
Write-Host "上传完成。" -ForegroundColor Green
Write-Host "  页面: $revision" -ForegroundColor Green
Write-Host "  频道: $Channel  版本: $Version" -ForegroundColor Green
Write-Host "  记得在 itch 的项目设置里勾选「This file will be played in the browser」。" -ForegroundColor Gray
