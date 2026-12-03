using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// WebGL 一键构建（itch.io 向）。
///
/// 菜单：Tools/发布/构建 WebGL
/// 命令行（编辑器已关闭时）：
///     Unity.exe -quit -batchmode -projectPath &lt;工程&gt; -buildTarget WebGL ^
///               -executeMethod BuildWebGL.BuildFromCommandLine -logFile -
///
/// 产物：Builds/WebGL/（index.html 在根目录）
/// 结果：Builds/WebGL/build-report.json、Builds/WebGL/.build-done（供外部脚本轮询）
///
/// 为什么要分阶段轮询：切平台、改 PlayerSettings、出 Addressables 都会触发脚本重编译/资源导入，
/// 期间直接 BuildPlayer 会报 "Error building Player because scripts are compiling"，
/// Addressables 还会抛 "Unable to build with the current configuration"。
/// 所以每一步都等编辑器空闲后再做。
/// </summary>
public static class BuildWebGL
{
    public const string OutputDir = "Builds/WebGL";

    private const string PendingKey = "Fireball.BuildWebGL.Pending";
    private const string DoneMarker = OutputDir + "/.build-done";
    private const string ReportPath = OutputDir + "/build-report.json";
    private const double StageTimeoutSeconds = 1800;

    private static bool _running;
    private static int _stage;
    private static double _stageDeadline;

    static BuildWebGL()
    {
        // 切平台会重编译 + 域重载，菜单/批处理的调用会被打断，靠 SessionState 续上
        if (SessionState.GetBool(PendingKey, false))
            EditorApplication.delayCall += StartBuild;
    }

    [MenuItem("Tools/发布/构建 WebGL", false, 1)]
    public static void BuildFromMenu()
    {
        if (_running)
        {
            Debug.LogWarning("[BuildWebGL] 已经在构建中，忽略这次点击。");
            return;
        }

        // 菜单回调里直接构建会卡住编辑器，推迟一帧
        EditorApplication.delayCall += StartBuild;
    }

    [MenuItem("Tools/发布/打开构建输出目录", false, 3)]
    public static void RevealOutput()
    {
        string full = Path.GetFullPath(OutputDir);
        if (File.Exists(Path.Combine(full, "index.html")))
            EditorUtility.RevealInFinder(Path.Combine(full, "index.html"));
        else
            Debug.LogWarning($"[BuildWebGL] 还没有构建产物：{full}");
    }

    /// <summary>批处理入口（-executeMethod BuildWebGL.BuildFromCommandLine）。</summary>
    public static void BuildFromCommandLine()
    {
        Debug.Log("[BuildWebGL] 批处理构建开始");
        StartBuild();
    }

    // ---------------------------------------------------------------- 状态机

    private static void StartBuild()
    {
        if (_running)
            return;

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            Debug.Log("[BuildWebGL] 当前平台不是 WebGL，先切换平台，切换完成后自动继续……");
            SessionState.SetBool(PendingKey, true);

            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            if (!switched && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
            {
                SessionState.SetBool(PendingKey, false);
                Finish(false, "切换 WebGL 平台失败：确认 Unity 里装了 WebGL Build Support 模块");
            }
            return;
        }

        SessionState.SetBool(PendingKey, false);
        _running = true;
        _stage = 0;
        _stageDeadline = EditorApplication.timeSinceStartup + StageTimeoutSeconds;

        EditorApplication.update -= Pump;
        EditorApplication.update += Pump;
        Pump();
    }

    private static void Pump()
    {
        if (!_running)
        {
            EditorApplication.update -= Pump;
            return;
        }

        if (EditorApplication.timeSinceStartup > _stageDeadline)
        {
            Finish(false, "等待编辑器空闲超时");
            return;
        }

        // 编辑器正在重编译/导入资源时什么都别做，下一帧再看
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        switch (_stage)
        {
            case 0:
                ApplyWebGLSettings();
                _stage = 1;
                _stageDeadline = EditorApplication.timeSinceStartup + StageTimeoutSeconds;
                AssetDatabase.Refresh();
                return;

            case 1:
                if (!BuildAddressablesContent())
                {
                    Finish(false, "Addressables 内容构建失败，见 Console / build-report.json");
                    return;
                }
                _stage = 2;
                _stageDeadline = EditorApplication.timeSinceStartup + StageTimeoutSeconds;
                return;

            case 2:
                Finish(BuildPlayerNow(out string error), error);
                return;
        }
    }

    private static void Finish(bool success, string error)
    {
        EditorApplication.update -= Pump;
        bool wasRunning = _running;
        _running = false;

        WriteDone(success, error);

        if (success)
            Debug.Log("[BuildWebGL] 构建成功");
        else
            Debug.LogError($"[BuildWebGL] 构建失败：{error}");

        if (!wasRunning)
            return;

        if (Application.isBatchMode)
            EditorApplication.Exit(success ? 0 : 1);
    }

    // ---------------------------------------------------------------- 各阶段

    /// <summary>把 WebGL 的坑一次性写死，避免每次手动检查 Player Settings。</summary>
    private static void ApplyWebGLSettings()
    {
        // itch.io 的 CDN 只会给 .gz 自动加 Content-Encoding: gzip，
        // 用 Brotli 会 404 / 解析失败，所以固定 Gzip
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL, ScriptingImplementation.IL2CPP);

        AssetDatabase.SaveAssets();
        Debug.Log("[BuildWebGL] 已应用 WebGL 设置：Gzip / 无解压回退 / IL2CPP / runInBackground");
    }

    /// <summary>本地化/Addressables 的 bundle 按平台出，Windows 那份不能给 WebGL 用。</summary>
    private static bool BuildAddressablesContent()
    {
        try
        {
            var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.Log("[BuildWebGL] 没有 Addressables 设置，跳过内容构建。");
                return true;
            }

            Debug.Log("[BuildWebGL] 开始构建 Addressables 内容（WebGL）……");
            UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.BuildPlayerContent(
                out UnityEditor.AddressableAssets.Build.AddressablesPlayerBuildResult result);

            if (!string.IsNullOrEmpty(result.Error))
            {
                Debug.LogError($"[BuildWebGL] Addressables 构建报错：{result.Error}");
                return false;
            }

            Debug.Log($"[BuildWebGL] Addressables 完成：{result.OutputPath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[BuildWebGL] Addressables 构建异常：{e}");
            return false;
        }
    }

    private static bool BuildPlayerNow(out string error)
    {
        error = null;
        try
        {
            string[] scenes = CollectScenes();
            if (scenes.Length == 0)
            {
                error = "Build Settings 里没有启用的场景";
                return false;
            }

            Directory.CreateDirectory(OutputDir);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            Debug.Log($"[BuildWebGL] 开始构建 WebGL → {Path.GetFullPath(OutputDir)}（场景 {scenes.Length} 个）");
            DateTime startedAt = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            TimeSpan elapsed = DateTime.Now - startedAt;

            BuildSummary summary = report.summary;
            WriteReport(summary, scenes, elapsed);

            bool success = summary.result == BuildResult.Succeeded;
            if (!success)
                error = $"{summary.result}（{summary.totalErrors} 个错误）";
            else
                Debug.Log($"[BuildWebGL] 构建成功：{Mb(summary.totalSize):F1} MB，用时 {elapsed.TotalSeconds:F0} 秒");

            return success;
        }
        catch (Exception e)
        {
            error = e.Message;
            Debug.LogError($"[BuildWebGL] 构建异常：{e}");
            return false;
        }
    }

    private static string[] CollectScenes()
    {
        var list = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && !string.IsNullOrEmpty(scene.path))
                list.Add(scene.path);
        }

        return list.ToArray();
    }

    // ---------------------------------------------------------------- 结果落盘

    private static void WriteReport(BuildSummary summary, string[] scenes, TimeSpan elapsed)
    {
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine($"  \"result\": \"{summary.result}\",");
        sb.AppendLine("  \"platform\": \"WebGL\",");
        sb.AppendLine($"  \"builtAt\": \"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\",");
        sb.AppendLine($"  \"durationSeconds\": {elapsed.TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)},");
        sb.AppendLine($"  \"totalSizeBytes\": {summary.totalSize},");
        sb.AppendLine($"  \"totalSizeMB\": {Mb(summary.totalSize).ToString("F1", CultureInfo.InvariantCulture)},");
        sb.AppendLine($"  \"errors\": {summary.totalErrors},");
        sb.AppendLine($"  \"warnings\": {summary.totalWarnings},");
        sb.AppendLine($"  \"output\": \"{Path.GetFullPath(OutputDir).Replace("\\", "/")}\",");
        sb.AppendLine("  \"scenes\": [" + string.Join(", ", Array.ConvertAll(scenes, s => $"\"{s}\"")) + "]");
        sb.AppendLine("}");

        File.WriteAllText(ReportPath, sb.ToString());
    }

    private static void WriteDone(bool success, string error)
    {
        Directory.CreateDirectory(OutputDir);
        string line = success
            ? $"success {DateTime.Now:yyyy-MM-dd HH:mm:ss}"
            : $"failed {DateTime.Now:yyyy-MM-dd HH:mm:ss} {error}";
        File.WriteAllText(DoneMarker, line);
    }

    private static double Mb(ulong bytes) => bytes / (1024.0 * 1024.0);
}
