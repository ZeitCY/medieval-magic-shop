using UnityEngine;

/// <summary>
/// 法术迸发圆点特效：
/// 每次播放动态生成一个由 N 个四边形组成的网格，
/// 位移/缓动/淡出全部交给 SpellBurst.shader 在顶点/片元里完成，
/// 因此一次施法只有 1 个 DrawCall，不产生 N 个 GameObject 或 Tween。
/// </summary>
public static class SpellCastBurst
{
    private const int DefaultDotCount = 16;
    private const float DefaultDuration = 0.6f;
    private const float MaxDelay = 0.12f;

    private static Material cachedMaterial;

    /// <summary>
    /// 从 center 向四周迸发一圈圆点。
    /// </summary>
    /// <param name="center">迸发中心（一般传法杖位置）</param>
    /// <param name="color">圆点颜色（一般传 MagicSO.magicColor）</param>
    /// <param name="dotCount">圆点数量</param>
    /// <param name="minDistance">最近距离</param>
    /// <param name="maxDistance">最远距离</param>
    /// <param name="duration">位移时长（秒）</param>
    /// <param name="dotSizeScale">圆点大小倍率</param>
    public static void Play(Vector3 center, Color color, int dotCount = DefaultDotCount,
        float minDistance = 0.35f, float maxDistance = 1.7f, float duration = DefaultDuration,
        float dotSizeScale = 1f)
    {
        Material material = GetMaterial();
        if (material == null)
            return;

        GameObject go = new GameObject("SpellCastBurst");
        go.transform.position = center;

        MeshFilter meshFilter = go.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();

        Mesh mesh = BuildMesh(dotCount, minDistance, maxDistance, dotSizeScale);
        meshFilter.mesh = mesh;

        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.sortingLayerName = "粒子效果";
        meshRenderer.sortingOrder = 50;

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor("_Color", color);
        block.SetFloat("_StartTime", Time.time);
        block.SetFloat("_Duration", duration);
        meshRenderer.SetPropertyBlock(block);

        float lifetime = duration + MaxDelay + 0.2f;
        UnityEngine.Object.Destroy(go, lifetime);
        UnityEngine.Object.Destroy(mesh, lifetime);
    }

    private static Material GetMaterial()
    {
        if (cachedMaterial != null)
            return cachedMaterial;

        cachedMaterial = Resources.Load<Material>("SpellBurst");
        if (cachedMaterial == null)
            Debug.LogWarning("[SpellCastBurst] 缺少 Resources/SpellBurst.mat（Shader: Fireball/SpellBurst）");

        return cachedMaterial;
    }

    /// <summary>
    /// 生成 dotCount 个四边形；每个顶点携带 角度/距离/延迟/大小，供 Shader 计算位移。
    /// </summary>
    private static Mesh BuildMesh(int dotCount, float minDistance, float maxDistance, float sizeScale)
    {
        dotCount = Mathf.Max(1, dotCount);

        Vector3[] vertices = new Vector3[dotCount * 4];
        Vector2[] uvs = new Vector2[dotCount * 4];
        Vector2[] motion = new Vector2[dotCount * 4];
        Vector2[] life = new Vector2[dotCount * 4];
        int[] triangles = new int[dotCount * 6];

        Vector2[] corners =
        {
            new Vector2(-0.5f, -0.5f),
            new Vector2(-0.5f,  0.5f),
            new Vector2( 0.5f,  0.5f),
            new Vector2( 0.5f, -0.5f),
        };

        for (int i = 0; i < dotCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minDistance, maxDistance);
            float delay = Random.Range(0f, MaxDelay);
            float size = Random.Range(0.06f, 0.14f) * Mathf.Max(0.01f, sizeScale);

            int v = i * 4;
            for (int c = 0; c < 4; c++)
            {
                vertices[v + c] = corners[c];
                uvs[v + c] = corners[c];
                motion[v + c] = new Vector2(angle, distance);
                life[v + c] = new Vector2(delay, size);
            }

            int t = i * 6;
            triangles[t + 0] = v + 0;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = v + 2;
            triangles[t + 3] = v + 0;
            triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.uv2 = motion;   // TEXCOORD1：角度 + 距离
        mesh.uv3 = life;     // TEXCOORD2：延迟 + 大小
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }
}
