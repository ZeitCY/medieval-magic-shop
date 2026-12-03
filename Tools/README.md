# Fireball → itch.io 发布脚本

配套说明见工程根目录的发布流程；这里只放脚本。

| 脚本 | 作用 |
| --- | --- |
| `build_webgl.ps1` | Unity 批处理构建 WebGL → `Builds/WebGL`（需先关闭编辑器） |
| `push_itch.ps1` | 用 butler 把 `Builds/WebGL` 推到 `<user>/<game>:html5` |
| `publish.ps1` | 构建 + 推送一条龙 |

## 常用命令

```powershell
# 只构建（Unity 编辑器必须关掉）
.\Tools\build_webgl.ps1

# 只推送（先构建过）
.\Tools\push_itch.ps1 -User 你的用户名 -Game 游戏URL名 -Version 1.0.0

# 构建并推送
.\Tools\publish.ps1 -User 你的用户名 -Game 游戏URL名 -Version 1.0.0

# 只看会执行什么，不上传
.\Tools\push_itch.ps1 -User 你的用户名 -Game 游戏URL名 -DryRun
```

## 前置条件

- Unity 2022.3.42f1c1 **必须装 WebGL Build Support 模块**（Hub → 安装 → 齿轮 → 添加模块）。
  **装完模块要重启 Unity 编辑器**，否则 Unity 的模块注册表还是旧的，
  Addressables 构建会报 `Unable to build with the current configuration`。
- butler（推送用）。

## 说明

- **编辑器开着时无法批处理构建**：Unity 同一工程只允许一个实例。开
  着编辑器时请用菜单 `Tools/发布/构建 WebGL`（构建在编辑器里跑完，结果同样是
  `Builds/WebGL`）。
- **WebGL 设置**已由 `Assets/Editor/BuildWebGL.cs` 固定为：Gzip 压缩、关闭解压回退、
  IL2CPP、runInBackground。itch 的 CDN 只给 `.gz` 自动加 `Content-Encoding: gzip`，
  换成 Brotli 会加载失败。
- **Addressables / 本地化**：构建前会自动按 WebGL 重出一次 Addressables 内容，
  否则网页版的多语言文本会变成 key。
- 构建结果写在 `Builds/WebGL/build-report.json`，结束标记是 `Builds/WebGL/.build-done`
  （外部脚本靠它判断构建是否结束）。
- **butler 未安装**时脚本会打印三种安装方式；最省事是装 itch.io App，
  butler 在 `%LOCALAPPDATA%\itch\butler\butler.exe`。
- 推送目标必须先在 itch.io 建好项目页（Draft 也可以），否则 butler 报 no such project。
- 首次上传后，在 itch 项目页的 Uploads 里确认勾选
  **This file will be played in the browser**，否则页面不会显示 Play 按钮。
