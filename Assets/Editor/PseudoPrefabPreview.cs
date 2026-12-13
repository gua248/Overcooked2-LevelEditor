using LevelEditor;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Unity 2017.4: ObjectPreview 没有 OnDisable / Cleanup 回调。
[InitializeOnLoad]
[CustomPreview(typeof(GameObject))]
public sealed class PseudoPrefabPreview : ObjectPreview
{
    private static readonly List<PseudoPrefabPreview> active =
        new List<PseudoPrefabPreview>();

    private static readonly PropertyInfo currentView = typeof(Editor).Assembly
        .GetType("UnityEditor.GUIView")
        .GetProperty("current", BindingFlags.Static | BindingFlags.Public |
            BindingFlags.NonPublic);

    private static readonly PropertyInfo actualView = typeof(Editor).Assembly
        .GetType("UnityEditor.HostView")
        .GetProperty("actualView", BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic);

    private static int resourceVersion;
    private static double nextTick;

    private EditorWindow owner;
    private double lastDrawTime;
    private PseudoPrefabManagerBase manager;
    private PreviewData data;
    private string error;
    private Vector2 angles = new Vector2(25f, -135f);
    private float zoom = 1f;

    private static GUIStyle messageStyle;

    private static void DrawMessage(Rect rect, string message)
    {
        if (messageStyle == null)
        {
            messageStyle = new GUIStyle(EditorStyles.helpBox)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
        }

        GUI.Label(rect, message, messageStyle);
    }

    static PseudoPrefabPreview()
    {
        EditorApplication.update += UpdatePreviews;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
        PseudoPrefabManagerBase.PreviewResourcesChanging += InvalidateAll;
    }

    public override bool HasPreviewGUI()
    {
        if (m_Targets == null || m_Targets.Length != 1)
            return false;

        GameObject prefab = target as GameObject;
        return prefab != null && EditorUtility.IsPersistent(prefab) &&
            prefab.GetComponentInChildren<PseudoPrefab>(true) != null;
    }

    public override GUIContent GetPreviewTitle()
    {
        return new GUIContent("PseudoPrefab: " + target.name);
    }

    public override void OnPreviewSettings()
    {
        if (GUILayout.Button("刷新", EditorStyles.toolbarButton))
        {
            Release();
            error = null;
            if (owner != null) owner.Repaint();
        }
    }

    public override void ReloadPreviewInstances()
    {
        Release();
        error = null;
    }

    public override void OnPreviewGUI(Rect rect, GUIStyle background)
    {
        if (rect.width < 2f || rect.height < 2f)
            return;

        object view = currentView.GetValue(null, null);
        if (view != null && actualView.DeclaringType.IsInstanceOfType(view))
            owner = actualView.GetValue(view, null) as EditorWindow;

        lastDrawTime = EditorApplication.timeSinceStartup;
        if (!active.Contains(this)) active.Add(this);
        CheckManager();

        if (!CanPreview(manager))
        {
            DrawMessage(rect,
                "请先打开包含 PseudoPrefabManagerBase 的场景\n" +
                "并等待管理器初始化完成。预览仅在编辑模式下启用。");
            return;
        }

        HandleInput(rect);
        if (Event.current.type != EventType.Repaint)
            return;

        if (data == null && error == null)
            BuildPreview();

        if (error != null)
        {
            DrawMessage(rect, error + "\n修复错误后点击“刷新”。");
            return;
        }
        if (data == null)
        {
            DrawMessage(rect, "正在等待资源初始化完成……");
            return;
        }

        try
        {
            data.Draw(rect, background, angles, zoom);
        }
        catch (Exception exception)
        {
            Release();
            error = "预览渲染失败：" + exception.Message;
            Debug.LogException(exception);
        }
        finally
        {
            lastDrawTime = EditorApplication.timeSinceStartup;
        }
    }

    private static bool CanPreview(PseudoPrefabManagerBase value)
    {
        return value != null && value.IsReadyForPreview &&
            !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !BuildPipeline.isBuildingPlayer;
    }

    private void CheckManager()
    {
        PseudoPrefabManagerBase current = PseudoPrefabManagerBase.Instance;
        if (manager != current || !CanPreview(current))
        {
            Release();
            error = null;
            manager = current;
        }
    }

    private void BuildPreview()
    {
        int version = resourceVersion;
        PseudoPrefabManagerBase sourceManager = manager;
        PreviewData pending = new PreviewData();
        try
        {
            pending.Build((GameObject)target);

            // LoadAsset 可能重新进入 Init；该次结果丢弃，下一次重绘再尝试。
            if (version != resourceVersion ||
                sourceManager != PseudoPrefabManagerBase.Instance ||
                !CanPreview(sourceManager))
                return;

            data = pending;
            pending = null;
        }
        catch (Exception exception)
        {
            // 管理器状态切换导致的失败自动重试；其他失败保留错误，避免刷屏。
            if (version == resourceVersion &&
                sourceManager == PseudoPrefabManagerBase.Instance &&
                CanPreview(sourceManager))
            {
                error = "预览初始化失败：" + exception.Message;
                Debug.LogException(exception);
            }
        }
        finally
        {
            if (pending != null)
            {
                try { pending.Dispose(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            lastDrawTime = EditorApplication.timeSinceStartup;
        }
    }

    private void HandleInput(Rect rect)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive, rect);
        Event e = Event.current;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (rect.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    e.Use();
                }
                break;
            case EventType.MouseDrag:
                if (GUIUtility.hotControl == id)
                {
                    angles.x = Mathf.Clamp(angles.x + e.delta.y * 0.5f, -85f, 85f);
                    angles.y += e.delta.x * 0.5f;
                    e.Use();
                    if (owner != null) owner.Repaint();
                }
                break;
            case EventType.MouseUp:
                if (GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                break;
            case EventType.ScrollWheel:
                if (rect.Contains(e.mousePosition))
                {
                    zoom = Mathf.Clamp(zoom * Mathf.Exp(e.delta.y * 0.08f), 0.5f, 5f);
                    e.Use();
                    if (owner != null) owner.Repaint();
                }
                break;
        }
    }

    private void Release()
    {
        PreviewData old = data;
        data = null;
        if (old == null) return;
        try { old.Dispose(); }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    private static void UpdatePreviews()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < nextTick) return;
        nextTick = now + 0.25;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            PseudoPrefabPreview preview = active[i];
            // 关闭窗口立即回收；折叠预览、切换对象/预览类型后最多约 1.5 秒回收。
            if (preview.owner == null || now - preview.lastDrawTime > 1.5)
            {
                preview.Release();
                active.RemoveAt(i);
                continue;
            }
            preview.CheckManager();
            preview.owner.Repaint();
        }
    }

    private static void InvalidateAll()
    {
        resourceVersion++;
        foreach (PseudoPrefabPreview preview in active)
        {
            preview.Release();
            preview.error = null;
            if (preview.owner != null) preview.owner.Repaint();
        }
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        InvalidateAll();
    }

    private static void Shutdown()
    {
        InvalidateAll();
        active.Clear();
    }

    private sealed class PreviewData : IDisposable
    {
        private sealed class Part
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
            public Material[] materials;
            public MaterialPropertyBlock properties;
        }

        private PreviewRenderUtility utility;
        private GameObject stage;
        private readonly List<Part> parts = new List<Part>();
        private readonly List<Mesh> bakedMeshes = new List<Mesh>();
        private Bounds bounds;

        public void Build(GameObject prefab)
        {
            utility = new PreviewRenderUtility();
            utility.cameraFieldOfView = 30f;
            utility.camera.clearFlags = CameraClearFlags.Color;
            utility.camera.backgroundColor = new Color(0.18f, 0.18f, 0.18f, 1f);
            utility.ambientColor = new Color(0.4f, 0.4f, 0.4f, 1f);

            stage = EditorUtility.CreateGameObjectWithHideFlags(
                "PseudoPrefab Preview", HideFlags.HideAndDontSave);
            stage.SetActive(false);
            utility.AddSingleGO(stage);

            // 父物体始终 inactive，不自动执行副本的 Awake / OnEnable / Start / Update。
            GameObject instance = Object.Instantiate(prefab, stage.transform, false);
            instance.transform.localPosition = Vector3.zero;

            PseudoPrefab[] loaders = instance.GetComponentsInChildren<PseudoPrefab>(true);
            foreach (PseudoPrefab loader in loaders)
            {
                if (loader == null) continue;
                // 防止序列化字段指向副本层级以外的对象，ClearChild 只能处理自己的副本。
                if (loader.childGameObject != null &&
                    !loader.childGameObject.transform.IsChildOf(instance.transform))
                    loader.childGameObject = null;
                loader.ResetChild();
            }

            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
                child.gameObject.hideFlags = HideFlags.HideAndDontSave;

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !IsVisible(renderer.transform, instance.transform))
                    continue;

                Mesh mesh = null;
                SkinnedMeshRenderer skin = renderer as SkinnedMeshRenderer;
                if (skin != null && skin.sharedMesh != null)
                {
                    mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                    bakedMeshes.Add(mesh);
                    skin.BakeMesh(mesh);
                }
                else if (renderer is MeshRenderer)
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null) mesh = filter.sharedMesh;
                }
                if (mesh == null) continue;

                Part part = new Part();
                part.mesh = mesh;
                part.matrix = renderer.localToWorldMatrix;
                part.materials = renderer.sharedMaterials;
                part.properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(part.properties);
                Bounds partBounds = TransformBounds(mesh.bounds, part.matrix);
                if (parts.Count == 0) bounds = partBounds;
                else bounds.Encapsulate(partBounds);
                parts.Add(part);
            }

            if (parts.Count == 0)
                return;
        }

        private static bool IsVisible(Transform value, Transform root)
        {
            // 忽略预览根物体的 activeSelf，仅保留其子层级原本的显隐状态。
            for (Transform current = value; current != null && current != root;
                current = current.parent)
                if (!current.gameObject.activeSelf) return false;
            return true;
        }

        private static Bounds TransformBounds(Bounds value, Matrix4x4 matrix)
        {
            Vector3 x = matrix.MultiplyVector(new Vector3(value.extents.x, 0f, 0f));
            Vector3 y = matrix.MultiplyVector(new Vector3(0f, value.extents.y, 0f));
            Vector3 z = matrix.MultiplyVector(new Vector3(0f, 0f, value.extents.z));
            Vector3 extent = new Vector3(
                Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(matrix.MultiplyPoint3x4(value.center), extent * 2f);
        }

        public void Draw(Rect rect, GUIStyle background, Vector2 angles, float zoom)
        {
            if (parts.Count == 0)
            {
                background.Draw(rect, false, false, false, false);
                return;
            }

            Camera camera = utility.camera;
            camera.aspect = rect.width / rect.height;
            float radius = Mathf.Max(bounds.extents.magnitude, 0.01f);
            float halfFov = Mathf.Atan(Mathf.Tan(15f * Mathf.Deg2Rad) *
                Mathf.Min(rect.width / rect.height, 1f));
            float distance = radius / Mathf.Sin(halfFov) * 1.1f * zoom;
            Quaternion rotation = Quaternion.Euler(angles.x, angles.y, 0f);
            camera.transform.rotation = rotation;
            camera.transform.position = bounds.center - rotation * Vector3.forward * distance;
            camera.nearClipPlane = Mathf.Max(0.001f, distance - radius * 1.5f);
            camera.farClipPlane = distance + radius * 3f;
            utility.lights[0].intensity = 1f;
            utility.lights[0].transform.rotation = rotation * Quaternion.Euler(35f, 35f, 0f);
            utility.lights[1].intensity = 0.6f;
            utility.lights[1].transform.rotation = rotation * Quaternion.Euler(-25f, 160f, 0f);

            Texture texture;
            utility.BeginPreview(rect, background);
            try
            {
                foreach (Part part in parts)
                {
                    if (part.mesh == null)
                        throw new InvalidOperationException("预览网格已被卸载。");
                    for (int i = 0; i < part.materials.Length && part.mesh.subMeshCount > 0; i++)
                    {
                        Material material = part.materials[i];
                        if (material == null) continue;
                        // 直接传入矩阵，保留负缩放；不激活带有游戏脚本的副本。
                        Graphics.DrawMesh(part.mesh, part.matrix, material, 0, camera,
                            Mathf.Min(i, part.mesh.subMeshCount - 1), part.properties,
                            ShadowCastingMode.Off, false, null, false);
                    }
                }
                camera.Render();
            }
            finally
            {
                texture = utility.EndPreview();
            }
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        public void Dispose()
        {
            try
            {
                if (stage != null) Object.DestroyImmediate(stage);
            }
            finally
            {
                stage = null;
                try
                {
                    if (utility != null)
                    {
                        PreviewRenderUtility old = utility;
                        utility = null;
                        old.Cleanup();
                    }
                }
                finally
                {
                    foreach (Mesh mesh in bakedMeshes)
                        if (mesh != null) Object.DestroyImmediate(mesh);
                    bakedMeshes.Clear();
                    parts.Clear();
                }
            }
            // 这里只销毁自己的临时对象，不调用任何 AssetBundle.Unload。
        }
    }
}
