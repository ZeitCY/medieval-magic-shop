using UnityEngine;

/// <summary>
/// WebGL 输入修补的 C# 入口：游戏启动时调用一次 jslib 里的初始化逻辑。
/// 只在 WebGL 构建里生效，桌面版不受影响。
/// </summary>
public static class WebGLInputSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            Fireball_DisableContextMenu();
            Fireball_FocusCanvas();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[WebGLInputSetup] 初始化失败：{e.Message}");
        }
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void Fireball_DisableContextMenu();

    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void Fireball_FocusCanvas();
#endif
}
