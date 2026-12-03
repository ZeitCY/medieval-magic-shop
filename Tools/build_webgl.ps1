<#
.SYNOPSIS
    用 Unity 批处理模式构建 WebGL（itch.io 用）。

.DESCRIPTION
    调用 Unity.exe -batchmode 执行 BuildWebGL.BuildFromCommandLine，
    产物输出到 Builds/WebGL（index.html 在根目录）。

    注意：Unity 同一个工程同时只能被一个实例打开。
    如果编辑器正开着这个工程，批处理会失败，请先关闭编辑器。

.EXAMPLE
    .\build_webgl.ps1
    .\build_webgl.ps1 -Unity "C:\Program Files\Unity\Hub\Editor\2022.3.42f1c1\Editor\Unity.exe"
#>
[CmdletBinding()]
param(
    [string]$Project = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path,
    [string]$Unity = "",
    [string]$LogFile = ""
)

$ErrorActionPreference = "Stop"

function Write-Step($text) { Write-Host "==> $text" -ForegroundColor Cyan }

# ---------- 1. 找 Unity.exe ----------
if (-not $Unity) {
    $versionFile = Join-Path $Project "ProjectSettings\ProjectVersion.txt"
    $version = ""
    if (Test-Path $versionFile) {
        $line = (Get-Content $versionFile | Select-String "m_EditorVersion:" | Select-Object -First 1).Line
        if ($line) { $version = ($line -split ":")[1].Trim() }
    }
    if (-not $version) { throw "读不到 ProjectSettings/ProjectVersion.txt 里的编辑器版本" }

    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe",
        "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe",
        "D:\Unity\Hub\Editor\$version\Editor\Unity.exe"
    )
    $Unity = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $Unity) {
        throw "找不到 Unity $version 的安装路径，请用 -Unity 指定 Unity.exe"
    }
}

Write-Step "Unity: $Unity"

# ---------- 2. 检查工程是否被编辑器占用 ----------
$lock = Join-Path $Project "Temp\UnityLockfile"
if (Test-Path $lock) {
    Write-Warning "工程正被 Unity 编辑器打开（Temp/UnityLockfile 存在）。批处理构建会失败，请先关闭编辑器，"
    Write-Warning "或者在编辑器里使用菜单 Tools/发布/构建 WebGL。"
}

# ---------- 3. 构建 ----------
if (-not $LogFile) { $LogFile = Join-Path $Project "Builds\Logs\webgl-build.log" }
$logDir = Split-Path $LogFile -Parent
New-Item -ItemType Directory -Force -Path $logDir | Out-Null

$doneMarker = Join-Path $Project "Builds\WebGL\.build-done"
if (Test-Path $doneMarker) { Remove-Item $doneMarker -Force }

$unityArgs = @(
    "-batchmode", "-quit", "-nographics",
    "-projectPath", "`"$Project`"",
    "-buildTarget", "WebGL",
    "-executeMethod", "BuildWebGL.BuildFromCommandLine",
    "-logFile", "`"$LogFile`""
)

Write-Step "开始构建 WebGL（可能要 5~15 分钟，首次更长）"
$sw = [System.Diagnostics.Stopwatch]::StartNew()
$proc = Start-Process -FilePath $Unity -ArgumentList $unityArgs -Wait -PassThru -NoNewWindow
$sw.Stop()

Write-Step ("Unity 退出码 {0}，耗时 {1:N0} 秒" -f $proc.ExitCode, $sw.Elapsed.TotalSeconds)

if ($proc.ExitCode -ne 0) {
    Write-Host "构建失败，日志尾部：" -ForegroundColor Red
    if (Test-Path $LogFile) { Get-Content $LogFile -Tail 40 }
    exit $proc.ExitCode
}

# ---------- 4. 结果 ----------
$report = Join-Path $Project "Builds\WebGL\build-report.json"
$index = Join-Path $Project "Builds\WebGL\index.html"

if (Test-Path $report) {
    $r = Get-Content $report -Raw | ConvertFrom-Json
    Write-Host ("结果: {0} | 体积: {1} MB | 用时: {2}s" -f $r.result, $r.totalSizeMB, $r.durationSeconds) -ForegroundColor Green
}

if (Test-Path $index) {
    Write-Host "产物: $(Split-Path $index -Parent)" -ForegroundColor Green
    Write-Host "下一步: .\push_itch.ps1 -User <你的 itch 用户名> -Game <游戏 URL 名> -Version 1.0.0"
} else {
    throw "没找到 Builds/WebGL/index.html，构建可能没有真正产出"
}
