# 中世纪魔法店经营 / Medieval Shopkeeping: Arcane Studies

> 白天接待客人、用魔法解决他们的麻烦；打烊后钻进研究室，把元素拼成卷轴，学会新法术。
> 一款 2D 手绘风的中世纪魔法商店经营 + 回合制战斗 Demo。

> **美术说明**：当前版本的部分美术资源（背景、UI 图标、部分立绘）使用生成式 AI 制作，仅为开发期占位素材，后续会逐步替换为人类画师绘制的正式资产。代码、玩法设计、关卡与数值均为团队原创。

---

## 1. 玩法循环

一个「天」由两段组成，可反复循环：

```
        ┌─────────────── 白天：经营 ───────────────┐
        │  开门 → 客人进场 → 提出需求 → 施法解决   │
        │       → 结算报酬 → 下一位 / 打烊          │
        └───────────────────┬──────────────────────┘
                            │ 打烊
        ┌───────────────────▼──────────────────────┐
        │  晚上：研究 / 商店                        │
        │  元素拼卷轴 → 判定通过 → 法术加入法杖      │
        │  用金币在商店购买法术卷轴                  │
        └───────────────────┬──────────────────────┘
                            │ 下一天
```

- **接待客人**：客人会提出一个需求（要一个特定法术）。用**匹配**的法术施法拿最高报酬；用**不匹配**的法术只拿到少量金币。报酬分三档：`bestGold` / `gold` / `badGold`。
- **战斗**：部分访客是敌人（`VisitorOS.enemySO != null`）。触发后进入回合制：看敌人意图（`IntentType.Attack/Buff`）→ 花专注点施法 → `R` 结束回合。
- **研究**：把元素（火/水/气/土/奥术）放进卷轴格子，摆位全对则“通过”，该法术永久学会并加入法杖。
- **商店**：花金币买新法术卷轴。
- **Demo 范围**：`OperateManager.dayList` 配了 Day0–Day3，`currDay >= 4` 时弹出 Demo 结束提示。

## 2. 操作

| 操作 | 按键 |
| --- | --- |
| 召唤 / 甩出魔杖 | **鼠标右键**按下召唤，松开甩飞 |
| 施法 | 握住魔杖时**鼠标左键**松开 |
| 切换法术 | **鼠标滚轮**（握杖状态） |
| 切换「商店 / 魔法研究室」视角 | `A` / `D` |
| 战斗结束回合 | `R` |
| 关闭研究界面 | `Esc` |

## 3. 技术栈

| 项 | 版本 / 说明 |
| --- | --- |
| Unity | **2022.3.42f1c1**（China 版） |
| 渲染 | URP 14.0.11（2D Renderer） |
| 文本 | TextMeshPro 3.0.6 |
| 本地化 | Unity Localization 1.5.3（底层依赖 Addressables 1.22.2） |
| 补间动画 | DOTween（Demigiant） |
| 2D 发光 | SpriteGlow（Elringus） |
| 输入 | 旧版 Input Manager（`activeInputHandler = 0`） |
| 目标平台 | WebGL（主要）、Windows Standalone |

## 4. 目录结构

```
Assets/
├─ Scenes/
│  ├─ StartScene.unity        主菜单（开始/继续/设置/语言/退出）
│  └─ GameScene.unity         经营 + 战斗 + 研究（单场景切换视角）
├─ Scripts/
│  ├─ Core/                   启动、音频、存档、数值、法杖、场景镜头、本地化、WebGL 适配
│  ├─ manage/                 经营主流程（OperateManager）、商店、访客、法术槽、战斗数据
│  ├─ Crafting/               元素拼图、卷轴、研习管理
│  ├─ Buff/                   伤害/防御修正 Buff（寒冰、力量、石肤）
│  ├─ UI/                     各类界面控件（血条、法术书、提示、飘字等）
│  ├─ Effects/                施法特效
│  └─ Save/                   ISaveable 接口与存档数据结构
├─ Language/                  UI_Texts / Magic_Texts / Floating_Texts / NPC_Talk 四张表的 4 套语言
├─ Configs/                   访客、敌人、法术、元素、Buff 等 ScriptableObject 配置
├─ Art/ Music/ Prefab/ ...    美术、音频、预制体
└─ Editor/                    BuildWebGL 构建器、StartGateSetup 启动门生成器

Tools/                        PowerShell 发布脚本（构建 / butler 推送 / 打包）
```

> **注意：本仓库只包含源代码**（`Scripts/`、`Editor/`、`Plugins/WebGL/`）与 Unity 工程配置，
> **不包含** `Art/`、`Music/`、`Scenes/`、`Prefab/`、`TextMesh Pro/`、`Configs/` 等内容资源。
> 因此克隆后无法直接运行游戏——这是有意的：美术与音乐涉及第三方授权与商用限制，不外发。

## 5. 架构

### 5.1 分层结构

```mermaid
flowchart TB
    subgraph E["入口层"]
        Start["StartScene / StartManager<br/>主菜单 · 继续游戏 · 语言切换"]
    end

    subgraph F["流程层"]
        Op["OperateManager<br/>经营状态机 + 日循环"]
        SceneCam["InGameSceneManger<br/>商店 / 研究室镜头切换"]
        Fader["ScreenFader<br/>黑场转场"]
    end

    subgraph G["玩法层"]
        Visitor["VisitorState<br/>访客进场 · 需求 · 离场"]
        Stick["MagicStick<br/>召唤 / 握持 / 施法"]
        Battle["EnemyRealTime<br/>意图 · Buff · 回合"]
        Study["MagicStudyManager<br/>元素拼卷轴 · 学法术"]
        Shop["ShopManager<br/>买法术"]
    end

    subgraph D["数据层"]
        Num["NumericManager<br/>金币 · 血量 · 专注点"]
        Save["SaveManager<br/>ISaveable 注册表 → save.json"]
        SO["ScriptableObject 配置<br/>MagicSO · VisitorOS · EnemySO · BuffSO"]
    end

    subgraph S["支撑层"]
        L10n["L10n + LocalizationWarmup<br/>内存查表，避开同步加载"]
        Audio["AudioManager<br/>BGM + SFX 池"]
        UI["UI 组件<br/>HUD · 法术书 · 教学提示"]
    end

    Start --> Op
    Op --> Visitor
    Op --> Stick
    Op --> Battle
    Op --> Study
    Op --> Shop
    Op --> SceneCam
    Op --> Fader
    Stick --> Battle
    Study -->|学会后加入| Stick
    Visitor --> Num
    Battle --> Num
    Shop --> Num
    Num --> Save
    Op --> Save
    Stick --> Save
    SO -. 配置驱动 .-> Stick
    SO -. 配置驱动 .-> Visitor
    L10n -. 文本 .-> UI
    Audio -. 音效 .-> UI
```

- **入口层**只负责菜单与场景加载，不持有玩法状态；
- **流程层**的 `OperateManager` 是唯一的“日循环”驱动者，所有状态迁移都收在 `ManageState` 里；
- **玩法层**各系统之间尽量不互相持有，通过 `OnCastMagicForRequire` / `OnScrollsChange` 这类事件通信；
- **数据层**把数值与存档收敛到两个单例，配置全部走 ScriptableObject，方便策划改数据；
- **支撑层**是可替换的横切能力（本地化、音频、UI），不依赖具体玩法。

### 5.2 一天的时序

```mermaid
sequenceDiagram
    autonumber
    actor P as 玩家
    participant OM as OperateManager
    participant V as VisitorState
    participant S as MagicStick
    participant N as NumericManager
    participant SM as SaveManager

    P->>OM: 按 D 切到商店视角，开门
    OM->>V: 生成访客，走向柜台
    V-->>OM: 需求文本上屏
    P->>S: 右键召唤魔杖、滚轮选法术
    P->>S: 左键松手施法
    S->>V: OnCastMagicForRequire(magicKey)
    V->>N: 按 best / normal / bad 三档结算金币
    V-->>OM: 离场，下一位或打烊
    OM->>SM: 下一天开始 SaveAll（含日开局快照）
```

### 5.3 存档与防刷

```mermaid
flowchart LR
    DayStart["LoadDay 开始"] --> Cap["CaptureDayStart<br/>记录金币 + 法术列表 + 卷轴状态"]
    Cap --> Play["白天经营（数值变化）"]
    Play -->|中途退出| SaveOut["Save：写入游戏开局快照<br/>而不是当前值"]
    Play -->|正常过天| Next["NextDay：刷新快照后 SaveAll"]
    SaveOut --> Reload["重新进入"]
    Reload --> LoadAll["LoadAll 读回当前值"]
    LoadAll --> Rollback["LoadDay 用快照回滚"]
```

## 6. 核心系统

### 6.1 场景与流程

- `StartManager`（主菜单）：`继续游戏` 依据存档是否存在决定是否可点；`开始游戏` 会先 `DeleteAll()` 清档再进 `GameScene`。
- 场景加载走 `LoadSceneAsync` + `ScreenFader` 黑场过渡，进入后调用 `SaveManager.LoadAll()` 还原进度，再由 `OperateManager.LoadDay(day)` 开始当天的流程。
- `InGameSceneManger` 负责用 DOTween 平移摄像机，在「商店（work）」和「魔法研究室（store）」两个视角之间切换。

### 6.2 经营状态机

`OperateManager.ManageState`：

```
None → VisitorEnter → VisitorWait → （施法）→ VisitorExit → 下一位 / Rest
                     ↘ Battle → PlayerDie / 胜利
```

- 施法判定：`MagicStick` 触发 `OnCastMagicForRequire(magicKey)`，`VisitorState.ReceivingMagic` 比对需求法术并结算金币、飘字。
- 法术分四类：`Ray`（射线）、`Buff`（增益/减益）、`Special`、`Noncombat`（非战斗法术，战斗中被跳过）。

### 6.3 存档

- 存储位置：`Application.persistentDataPath/save.json`（WebGL 上落在 IndexedDB）。
- 引擎：`ISaveable` 接口（`SaveId` + `Save` / `Load`），`SaveManager` 维护注册表并按 id 读写 `Dictionary<string,string>`，支持 `int/float/bool/string/List<string>/JSON`。
- 自动存档点：下一天开始时、买法术时、学会法术时、失焦/退出时（WebGL 用 `OnApplicationFocus(false)` 代替 `OnApplicationQuit`）。
- **防刷机制**：每天开始时把「金币 + 法杖法术列表 + 卷轴研习状态」快照存进存档（`dayStartMoney` / `dayStartMagicKeys` / `ScrollsDayStart`），中途退出重进会回滚到当天开局，避免靠“退出重进”重复领取当天的收益。

### 6.4 本地化

- 四张表：`UI_Texts`（33 条）、`Magic_Texts`（24 条）、`NPC_Talk`（15 条）、`Floating_Texts`（4 条），合计 **76 条文本**。
- 工程里建了 简中 / 英 / 日 / 俄 **4 个 locale**，但**只有中英完成了翻译**（各 76 条）；日 / 俄 目前是占位的空表，条目待补。
- **Addressables 是间接依赖**：工程没有手写 Addressables API，`com.unity.addressables` 是由 Localization 引入的传递依赖（`packages-lock.json` 里 depth = 1）；`Assets/AddressableAssetsData` 下的分组也都是 Localization 自动创建的（`Localization-Locales`、`Localization-String-Tables-*`）。真正被用到的只有「按平台打表」这一层。
- **注意**：本项目**不直接调用** `LocalizedString.GetLocalizedString()`。它内部无条件调用 Addressables 的 `WaitForCompletion()`，在 WebGL 上会抛 `WebGLPlayer does not support synchronous Addressable loading`。
- 统一改用 `L10n.Get(LocalizedString)`：启动时 `LocalizationWarmup` 把所有语言的所有表异步加载并灌进内存字典，运行时只做字典查询，取不到时显示 key 并打警告，不会中断游戏逻辑。

### 6.5 音频

`AudioManager`（`ISaveable`）：1 个 BGM 源 + 8 个 SFX 源池，BGM 支持淡入淡出；音量（`Audio_*`）随存档保存。

### 6.6 WebGL 适配

| 问题 | 处理 |
| --- | --- |
| 浏览器禁止用户手势前播放音频 | 首次点击后再播 BGM（`PlayMainBgm`） |
| 右键会弹出浏览器菜单（施法依赖右键） | `Assets/Plugins/WebGL/WebGLInputSetup.jslib` 在画布上 `preventDefault` |
| Localization 同步取词抛异常（底层是 Addressables） | 预热 + `L10n` 内存查表 |
| 构建压缩 | 固定 **Gzip**（itch 的 CDN 只对 `.gz` 自动加 `Content-Encoding`） |
| 退出按钮 | WebGL 下自动隐藏（没有进程可退） |


## 7. 如何运行

先说最容易被坑的一点：**本仓库是「源码 + 工程配置」的节选**。`.gitignore` 里明确排除了
`Scenes/`、`Prefab/`、`Art/`、`Music/`、`Configs/`、`Language/`、`URP/`、`Resources/`、`Shader/`、
`Material/`、`TextMesh Pro/` 和 `Plugins/Demigiant/`（DOTween）。
所以 **clone 下来不能直接点 Play**——这是有意的（美术与音乐涉及第三方授权与 AI 占位素材，不外发）。
按你的目的选下面三条路之一。

### 7.1 只想玩：浏览器直接开

**[▶ 在 itch.io 试玩](https://zeitcy.itch.io/medieval-shopkeeping-arcane-studies)**

WebGL 版，桌面浏览器打开即可，无需安装、无需登录。移动端未适配（核心操作依赖鼠标右键与滚轮）。

### 7.2 只想读代码：不需要打开 Unity

| 想知道什么 | 从这里开始 |
| --- | --- |
| 一天是怎么跑起来的 | `Assets/Scripts/manage/OperateManager.cs` —— `ManageState` 状态机 + `LoadDay` / `NextDay` / `CaptureDayStart` |
| 施法怎么判定、报酬怎么分三档 | `Assets/Scripts/Core/MagicStick.cs` → `Assets/Scripts/manage/VisitorState.cs` 的 `ReceivingMagic` |
| 存档与防刷回滚 | `Assets/Scripts/Save/SaveManager.cs` + `OperateManager.CaptureDayStart()`（第 664 行） |
| 为什么要绕开官方本地化 API | `Assets/Scripts/Core/L10n.cs` + `Assets/Scripts/Core/LocalizationWarmup.cs` |
| WebGL 踩了哪些坑 | `Assets/Scripts/Core/WebGLInputSetup.cs` + `Assets/Plugins/WebGL/WebGLInputSetup.jslib` |
| 一天的时间线（时序图） | 本文 §5.2 |

### 7.3 想在本机打开工程：补一个插件后能编译，但场景是空的

1. Unity Hub 安装 **2022.3.42f1c1**，勾选 **WebGL Build Support**（只在桌面跑就再加 Windows Build Support）。
2. 用该版本打开仓库根目录，等首次导入完成（约 2–5 分钟）。
3. 补上 **DOTween**（见下表），之后脚本应能全部编译通过；但 **Project 窗口里没有 `Scenes/`，
   双击任何场景都是空的**——这是预期行为，不是你环境坏了。

`Packages/manifest.json` 已声明依赖，打开时自动拉取：

| 包 | 版本 | 用途 |
| --- | --- | --- |
| `com.unity.render-pipelines.universal` | 14.0.11 | 2D URP 渲染 |
| `com.unity.localization` | 1.5.3 | 本地化 |
| `com.unity.addressables` | 1.22.2 | Localization 的传递依赖 |
| `com.unity.textmeshpro` | 3.0.6 | 文本 |

**需要你自己补的两样**：

- **DOTween**（Demigiant）——`Assets/Scripts` 里大量 `using DG.Tweening`，缺了会一片编译错误。
  导入后执行 `Tools → Demigiant → DOTween Utility Panel → Setup DOTween`。
- **TextMesh Pro Essential Resources**——首次用到 TMP 时按弹窗 `Import TMP Essentials`。

如果编译器还报别的第三方命名空间缺失（例如 2D 发光相关），按报错里的命名空间名去补对应插件即可。

### 7.4 想完整跑起来 / 想构建

需要作者本地那份完整工程（含全部场景、预制体、SO 配置、美术与音频）。
因为美术与音乐含第三方授权与 AI 占位素材，**不随仓库外发**；需要评估可联系作者单独提供。
拿到完整工程后，构建与发布流程见 §8。

## 8. 构建与发布

### 8.1 编辑器内

菜单 `Tools/发布/构建 WebGL`：自动切平台 → 应用 Gzip / IL2CPP 等设置 → 按 WebGL 重出本地化表所在的 Addressables 资源 → 构建到 `Builds/WebGL`，并写 `build-report.json`。

### 8.2 命令行（推荐，需先关闭编辑器）

```powershell
Unity.exe -batchmode -projectPath <工程路径> -buildTarget WebGL `
  -executeMethod BuildWebGL.BuildFromCommandLine -logFile Builds\Logs\webgl.log
```

### 8.3 发布到 itch.io

```powershell
# 先构建，再用 butler 推送（需要先装 butler，并在 itch 建好项目页）
.\Tools\push_itch.ps1 -User <用户名> -Game <项目URL名> -Version 1.0.0
```

**打包坑**：上传 itch 的 zip 必须是**正斜杠路径**。Windows 的“右键压缩”和 PowerShell `Compress-Archive` 会写成 `Build\xxx.js`，itch 解压后目录丢失、页面 404。请用能写 `/` 的工具打包（本项目用 .NET `ZipArchive` 逐条写入）。

## 9. 已知限制 / 路线图

- 美术为 AI 占位素材，持续替换中；
- Demo 内容到第 4 天结束，后续关卡与访客数据在 `Assets/Configs` 中以 ScriptableObject 配置；
- 本地化：4 个 locale 已接入，中英已翻译（各 76 条），日 / 俄 仍是空表，待补译；
- 移动端未适配（核心操作依赖右键与滚轮）。

## 10. 许可证

**保留所有权利（All rights reserved）。**

本仓库公开仅用于展示与交流。未经作者书面许可，不得复制、修改、分发或用于商业用途。

**不在授权范围内**的还有仓库之外的全部内容：美术资源（含 AI 占位素材）、音频、字体、
场景与预制体。第三方插件（DOTween、SpriteGlow、SmileySans 等）遵循各自的原始许可证，
其副本未包含在本仓库中。
