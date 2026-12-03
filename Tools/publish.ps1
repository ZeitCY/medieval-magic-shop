<#
.SYNOPSIS
    一条命令：构建 WebGL 并推到 itch.io。

.DESCRIPTION
    build_webgl.ps1 + push_itch.ps1 的组合。
    需要先关闭 Unity 编辑器（批处理构建需要独占工程）。

.EXAMPLE
    .\publish.ps1 -User myname -Game fireball -Version 1.0.0
    .\publish.ps1 -User myname -Game fireball -Version 1.0.1 -SkipBuild
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$User,
    [Parameter(Mandatory = $true)][string]$Game,
    [string]$Version = "1.0.0",
    [string]$Channel = "html5",
    [string]$Unity = "",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

if (-not $SkipBuild) {
    & (Join-Path $PSScriptRoot "build_webgl.ps1") -Unity $Unity
    if ($LASTEXITCODE -ne 0) { throw "构建失败，已中止推送" }
}

& (Join-Path $PSScriptRoot "push_itch.ps1") -User $User -Game $Game -Version $Version -Channel $Channel
