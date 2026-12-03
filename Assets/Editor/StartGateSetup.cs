using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 在 StartScene 里搭出 WebGL 用的“点击开始”启动门。
/// 重复执行会先删掉旧的启动门再重建，方便改完样式重新生成。
/// 菜单：Tools/发布/生成 WebGL 启动门
/// </summary>
public static class StartGateSetup
{
    private const string ScenePath = "Assets/Scenes/StartScene.unity";
    private const string GateName = "启动门";
    private const string FontPath = "Assets/TextMesh Pro/Fonts/SmileySans-Oblique SDF.asset";

    private static readonly Color BackgroundColor = new Color32(0x0B, 0x0A, 0x09, 0xFF);
    private static readonly Color TitleColor = new Color32(0xF2, 0xE3, 0xC0, 0xFF);
    private static readonly Color SubtitleColor = new Color32(0x8C, 0x7A, 0x5C, 0xFF);
    private static readonly Color HintColor = new Color32(0xEA, 0xDF, 0xC8, 0xFF);
    private static readonly Color FootColor = new Color32(0xEA, 0xDF, 0xC8, 0x66);

    [MenuItem("Tools/发布/生成 WebGL 启动门", false, 10)]
    public static void BuildGate()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        TMP_FontAsset font = LoadFont();
        if (font == null)
        {
            Debug.LogError($"[StartGate] 找不到中文字体资源：{FontPath}");
            return;
        }

        // 重建：先清掉旧的门
        GameObject old = GameObject.Find(GateName);
        if (old != null)
            Object.DestroyImmediate(old);

        GameObject gateGo = CreateGate(null);
        CanvasGroup group = gateGo.GetComponent<CanvasGroup>();
        StartGate gate = gateGo.GetComponent<StartGate>();

        Image mask = CreateImage("遮罩", gateGo.transform, BackgroundColor);
        Stretch(mask.rectTransform);

        Button button = mask.gameObject.AddComponent<Button>();
        button.targetGraphic = mask;
        button.transition = Selectable.Transition.None;
        UnityEventTools.AddVoidPersistentListener(button.onClick, gate.OnStartClicked);

        TextMeshProUGUI title = CreateText("标题", gateGo.transform, font, "火球", 160, TitleColor);
        title.characterSpacing = 6f;
        title.rectTransform.anchoredPosition = new Vector2(0f, 200f);

        TextMeshProUGUI subtitle = CreateText("副标题", gateGo.transform, font, "FIREBALL", 30, SubtitleColor);
        subtitle.characterSpacing = 24f;
        subtitle.rectTransform.anchoredPosition = new Vector2(0f, 40f);

        Image rule = CreateImage("分隔线", gateGo.transform, new Color32(0x8C, 0x7A, 0x5C, 0x55));
        RectTransform ruleRect = rule.rectTransform;
        ruleRect.anchorMin = new Vector2(0.5f, 0.5f);
        ruleRect.anchorMax = new Vector2(0.5f, 0.5f);
        ruleRect.pivot = new Vector2(0.5f, 0.5f);
        ruleRect.sizeDelta = new Vector2(280f, 2f);
        ruleRect.anchoredPosition = new Vector2(0f, -40f);

        TextMeshProUGUI hint = CreateText("开始提示", gateGo.transform, font, "点击任意位置开始", 40, HintColor);
        hint.rectTransform.anchoredPosition = new Vector2(0f, -220f);

        TextMeshProUGUI foot = CreateText("底部提示", gateGo.transform, font,
            "建议使用桌面浏览器游玩 · 按任意键也可以开始", 22, FootColor);
        RectTransform footRect = foot.rectTransform;
        footRect.anchorMin = new Vector2(0.5f, 0f);
        footRect.anchorMax = new Vector2(0.5f, 0f);
        footRect.pivot = new Vector2(0.5f, 0f);
        footRect.sizeDelta = new Vector2(1400f, 40f);
        footRect.anchoredPosition = new Vector2(0f, 56f);

        gate.group = group;
        gate.titleText = title;
        gate.hintText = hint;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = gateGo;

        Debug.Log($"[StartGate] 已在 {ScenePath} 生成“{GateName}”，点击后解锁音频并淡出。");
    }

    [MenuItem("Tools/发布/移除 WebGL 启动门", false, 11)]
    public static void RemoveGate()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject old = GameObject.Find(GateName);
        if (old == null)
        {
            Debug.Log("[StartGate] 当前场景里没有启动门。");
            return;
        }

        Object.DestroyImmediate(old);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[StartGate] 已移除启动门。");
    }

    private static GameObject CreateGate(Transform parent)
    {
        var go = new GameObject(GateName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup));
        go.layer = LayerMask.NameToLayer("UI");

        if (parent != null)
        {
            go.transform.SetParent(parent, false);
            go.transform.SetAsLastSibling();
        }

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;   // 盖住主菜单和淡入淡出层

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = true;
        group.blocksRaycasts = true;

        go.AddComponent<StartGate>();
        return go;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font,
        string content, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        var text = go.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1400f, size * 1.6f);
        rect.anchoredPosition = Vector2.zero;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static TMP_FontAsset LoadFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font != null)
            return font;

        string[] guids = AssetDatabase.FindAssets("SmileySans t:TMP_FontAsset");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

        return null;
    }
}
