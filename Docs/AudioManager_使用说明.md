# AudioManager 使用说明

> 位置：`Assets/Scripts/Core/AudioManager.cs`
> 场景挂载：`StartScene` 根物体「音效管理器」上的 `AudioManager` 组件
> 跨场景：`Awake` 中 `DontDestroyOnLoad`，进入 GameScene 后依然可用

---

## 1. 设计思路

音频分成两套互不干扰的 `AudioSource`：

| 类型 | 实现 | 用途 |
|---|---|---|
| **短音效（SFX）** | 8 个通道，`PlayOneShot` 叠加播放 | 点击、施法、金币、受击等一次性音效 |
| **背景音乐（BGM）** | 单独 1 个 `AudioSource`，`loop = true` | 主菜单/经营/战斗的长循环音乐，支持淡入淡出 |

为什么分开：

- 短音效需要「可叠加、互不打断」，`PlayOneShot` 不会中断同一通道上正在播的其他音效，也不会占用循环音乐的播放状态；
- 背景音乐需要「循环、可淡入淡出、可暂停续播」，如果和短音效共用一个 `AudioSource`，停止音乐会连带切断音效；
- 两套分开后，`SetSfxVolume` / `SetBgmVolume` 可以独立调音量，方便做设置界面。

`BGM Source` 和 `SFX Source 0~7` 不需要手动创建，`Awake` 会在运行时自动生成（如需调整通道数，改 Inspector 上的「短音效通道数量」）。

---

## 2. 调用方式

任意脚本中通过单例调用：

```csharp
AudioManager.Instance.PlaySFX(clickClip);
AudioManager.Instance.PlayBGM(bgmClip, loop: true, fadeIn: 0.8f);
```

> 注意：`Instance` 在 StartScene 加载后才有值；如果直接在 GameScene 按 Play 调试，
> 需要把「音效管理器」也放一份到 GameScene，或从 StartScene 进入游戏。

---

## 3. 方法说明

### 3.1 背景音乐（长音频 / 循环）

| 方法 | 参数 | 作用 |
|---|---|---|
| `PlayBGM(AudioClip clip, bool loop = true, float fadeIn = 0.5f)` | `clip` 音乐片段；`loop` 是否循环；`fadeIn` 淡入秒数 | 播放背景音乐。**同一首正在播时不会重头再播**；切换新曲会先停旧曲再淡入新曲。`fadeIn = 0` 直接满音量 |
| `StopBGM(float fadeOut = 0.5f)` | `fadeOut` 淡出秒数 | 停止背景音乐并清空当前曲目；`fadeOut = 0` 立即停止 |
| `PauseBGM()` | 无 | 暂停背景音乐，保留播放进度 |
| `ResumeBGM()` | 无 | 从暂停处继续播放 |
| `SetBgmVolume(float volume)` | `volume` 0~1 | 设置背景音乐音量，立即生效（淡入淡出过程中会在结束后生效），并写入 PlayerPrefs |
| `CurrentBGM`（属性） | — | 当前背景音乐片段，没有则 `null` |
| `IsBGMPlaying`（属性） | — | 背景音乐是否正在播放 |

### 3.2 短音效（一次性 / 可叠加）

| 方法 | 参数 | 作用 |
|---|---|---|
| `PlaySFX(AudioClip clip, float volumeScale = 1f)` | `clip` 音效片段；`volumeScale` 本次音量倍率 0~1 | 播放一次性音效。多个音效可同时叠加；会自动挑一个空闲通道，全忙时轮转覆盖最早的那个 |
| `PlaySFXRandomPitch(AudioClip clip, float minPitch = 0.95f, float maxPitch = 1.05f, float volumeScale = 1f)` | 同上 + 音高区间 | 与 `PlaySFX` 相同，但随机微调音高，避免同一音效连续播放时重复感太强（适合脚步、金币、连击） |
| `StopAllSFX()` | 无 | 立即停止所有正在播放的短音效（切场景/进战斗前清场用） |
| `SetSfxVolume(float volume)` | `volume` 0~1 | 设置短音效总音量并写入 PlayerPrefs |

### 3.3 内部方法（不需要外部调用）

| 方法 | 作用 |
|---|---|
| `EnsureSources()` | 确保 BGM 源和 8 个 SFX 通道存在，没有就运行时创建 |
| `GetSfxSource()` | 取一个空闲的 SFX 通道，全忙则轮转 |
| `FadeBgmRoutine(...)` / `FadeOutAndStopRoutine(...)` | 使用 `unscaledDeltaTime` 做淡入/淡出，暂停（timeScale=0）时也能正常结束 |
| `LoadVolumeSettings()` | 启动时从 PlayerPrefs 读取上次的音量设置 |

---

## 4. 典型用法示例

```csharp
// 1) 进主菜单播循环 BGM
public AudioClip menuBgm;
void Start() => AudioManager.Instance.PlayBGM(menuBgm, loop: true, fadeIn: 1f);

// 2) 点击按钮
public AudioClip clickSfx;
public void OnClick() => AudioManager.Instance.PlaySFX(clickSfx);

// 3) 金币音效带随机音高，避免单调
AudioManager.Instance.PlaySFXRandomPitch(coinSfx, 0.9f, 1.1f, 0.8f);

// 4) 进入战斗：淡出经营 BGM，1 秒后切战斗 BGM
AudioManager.Instance.StopBGM(0.5f);
StartCoroutine(PlayBattleBgmAfter(0.5f));

// 5) 设置界面调节音量
AudioManager.Instance.SetSfxVolume(sfxSlider.value);
AudioManager.Instance.SetBgmVolume(bgmSlider.value);
```

---

## 5. 注意事项

1. **音量为 0~1**，方法内部会 `Clamp01`；实际响度还受 `AudioListener` 和混音器影响。
2. **音量会持久化**：`SetSfxVolume` / `SetBgmVolume` 写入 `PlayerPrefs`（键：`Audio_SfxVolume` / `Audio_BgmVolume`），下次启动自动读取。
3. **传空 clip 不会报错**，只会打印一条 Warning 并跳过播放，方便占位/缺资源时继续跑。
4. **单例保护**：场景里重复放置「音效管理器」时，后出现的会被自动销毁，不会出现两份音乐叠加。
5. 音频资源建议放 `Assets/Audio/` 下，短音效在导入设置里可勾选 **Load In Background / Decompress On Load** 按需调整；BGM 建议用流式（Streaming）以省内存。
6. 目前工程里还没有音频文件，接入时把 `AudioClip` 拖到对应脚本字段即可。
