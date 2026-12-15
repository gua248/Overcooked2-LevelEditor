// Unity 2017.4 | Assets/Editor
// 在 Hierarchy 中右键点击地图根节点打开窗口。+X 向右，+Z 向上。
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using LevelEditorStub;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class WorldMapTileWaterDetailMap2Generator : EditorWindow
{
    private const string TemplateGuid = "0d831c4480781744ba26bc530cea65f0";
    private const string Detail = "_DetailMap_2";
    private const string Intensity = "_DistortionIntensity";
    private const int Resolution = 1024;
    private const float TileSpacing = 2.0005182f;
    private const double Root3 = 1.7320508075688772;

    // 保留打开窗口时的根节点。生成后 Project 选中材质不影响再次预览。
    [SerializeField] private Transform[] roots;
    private Texture2D preview;
    private string message;
    private MessageType messageType;

    // 优先级 10 让 GameObject 菜单项也出现在 Hierarchy 的右键菜单中。
    [MenuItem("GameObject/Generate WorldMapTile Water Detail Map 2", false, 22)]
    private static void Open(MenuCommand command)
    {
        var window = GetWindow<WorldMapTileWaterDetailMap2Generator>(false, "Detail Map 2");
        window.minSize = new Vector2(340, 390);
        window.ReadSelection(command.context as GameObject);
    }

    private void ReadSelection(GameObject clicked)
    {
        // 右键未选中的物体时，以它为根；右键多选中的一项时保留整个选区。
        roots = clicked != null && !Selection.Contains(clicked)
            ? new[] { clicked.transform }
            : Selection.GetTransforms(SelectionMode.TopLevel);

        // 多选时可能收到多次菜单回调，每次操作只计算一次预览。
        EditorApplication.delayCall -= Preview;
        EditorApplication.delayCall += Preview;
    }

    private void Preview()
    {
        Run(false);
    }

    private void OnDisable()
    {
        EditorApplication.delayCall -= Preview;
        ClearPreview();
    }

    private void ClearPreview()
    {
        if (preview != null) DestroyImmediate(preview);
        preview = null;
    }

    private void OnGUI()
    {
        bool valid = roots != null && roots.Length > 0 && roots[0] != null;
        string label = !valid ? "请选择地图根节点" :
            (roots.Length == 1 ? roots[0].name : roots.Length + " 个根节点");
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        if (GUILayout.Button("读取当前选择", GUILayout.Width(105))) ReadSelection(null);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("预览", GUILayout.Height(28))) Preview();
        EditorGUI.BeginDisabledGroup(EditorApplication.isPlayingOrWillChangePlaymode);
        if (GUILayout.Button("生成", GUILayout.Height(28))) Run(true);
        EditorGUI.EndDisabledGroup();
        EditorGUILayout.EndHorizontal();

        if (!String.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, messageType);
        if (preview == null) return;
        Rect rect = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit, false);
    }

    private void Run(bool save)
    {
        ClearPreview();
        try
        {
            if (roots == null || roots.Length == 0 || roots[0] == null)
                throw new InvalidOperationException("请在 Hierarchy 中选中地图根节点，点击「读取当前选择」。");

            Scene scene = roots[0].gameObject.scene;
            List<Vector2> cells = CollectWater(roots, scene);
            Vector2 center;
            float span;
            Color32[] pixels = Bake(cells, out center, out span);
            preview = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            preview.hideFlags = HideFlags.HideAndDontSave;
            preview.SetPixels32(pixels);
            preview.Apply(false, false);
            messageType = MessageType.Info;
            message = cells.Count + " 个水格  ·  " + Resolution + " × " + Resolution;
            if (!save)
            {
                message += String.IsNullOrEmpty(scene.path) ? "\n请先保存场景，再生成资源。"
                    : "\n将保存到 " + Path.GetDirectoryName(scene.path).Replace('\\', '/');
                return;
            }

            Material output = SaveAssets(scene, center, span);
            message += "\n已生成材质及 PseudoPrefabSO：" + AssetDatabase.GetAssetPath(output);
            EditorApplication.delayCall += delegate
            {
                if (output == null) return;
                EditorUtility.FocusProjectWindow();
                Selection.activeObject = output;
                EditorGUIUtility.PingObject(output);
            };
        }
        catch (Exception ex)
        {
            message = ex.Message;
            messageType = MessageType.Error;
            if (!(ex is InvalidOperationException)) Debug.LogException(ex);
        }
        finally { Repaint(); }
    }

    private static List<Vector2> CollectWater(Transform[] roots, Scene scene)
    {
        var points = new List<Vector2>();
        foreach (Transform root in roots)
        {
            if (root == null || !scene.IsValid() || !scene.isLoaded || root.gameObject.scene != scene ||
                EditorUtility.IsPersistent(root))
                throw new InvalidOperationException("请选择同一场景中的地图根节点。");

            foreach (var tile in root.GetComponentsInChildren<PseudoPrefabWorldMapTileStub>(true))
            {
                if (tile.landType != PseudoPrefabWorldMapTileStub.LandType.Water) continue;
                Vector3 p = tile.transform.position;
                points.Add(new Vector2(p.x, p.z));
            }
        }
        if (points.Count == 0)
            throw new InvalidOperationException("所选层级内没有 landType 为 Water 的 PseudoPrefabWorldMapTileStub。");
        return SnapToGrid(points);
    }

    private Material SaveAssets(Scene scene, Vector2 center, float span)
    {
        if (String.IsNullOrEmpty(scene.path) || !scene.path.StartsWith("Assets/", StringComparison.Ordinal))
            throw new InvalidOperationException("请先将场景保存到 Assets 目录。");

        string stem = Path.ChangeExtension(scene.path, null) + "_WorldMapTileWater";
        string matPath = stem + ".mat";
        string pngPath = stem + "_DetailMap2.png";
        string sceneGuid = AssetDatabase.AssetPathToGUID(scene.path);
        if (String.IsNullOrEmpty(sceneGuid))
            throw new InvalidOperationException("无法获取场景 GUID，请先保存场景。");
        string stamp = "WorldMapTileWater:" + sceneGuid;

        // 在写文件前验证归属，避免覆盖模板或其他同名资源。
        Material output = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        bool create = output == null;
        if (AssetDatabase.AssetPathToGUID(matPath) == TemplateGuid)
            throw new InvalidOperationException("输出路径与模板材质相同，请将模板移至其他目录。");

        var oldImporter = AssetImporter.GetAtPath(pngPath) as TextureImporter;
        if ((File.Exists(pngPath) || oldImporter != null) && (oldImporter == null || oldImporter.userData != stamp))
            throw new InvalidOperationException("同名贴图不属于本场景，请先移走：" + pngPath);
        if (File.Exists(matPath) || !create)
        {
            if (create || oldImporter == null || !output.HasProperty(Detail) ||
                AssetDatabase.GetAssetPath(output.GetTexture(Detail)) != pngPath)
                throw new InvalidOperationException("同名材质与岸线贴图不匹配，请先检查：" + matPath);
        }

        Material source = output;
        if (create)
        {
            string path = AssetDatabase.GUIDToAssetPath(TemplateGuid);
            if (!String.IsNullOrEmpty(path)) source = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (source == null)
                throw new InvalidOperationException("未找到水面模板材质，GUID：" + TemplateGuid);
        }
        if (!source.HasProperty(Detail) || !source.HasProperty(Intensity))
            throw new InvalidOperationException("水面材质的 Shader 缺少 " + Detail + " 或 " + Intensity + "。");

        Vector2 tiling, offset;
        CalculateUV(center, span, source.GetFloat(Intensity), out tiling, out offset);
        Texture2D texture = SavePng(pngPath, stamp);
        if (create)
        {
            output = new Material(source);
            output.name = Path.GetFileNameWithoutExtension(matPath);
        }

        // 重新生成时仅更新本图的岸线贴图和映射，保留用户修改的其他参数。
        output.SetTexture(Detail, texture);
        output.SetTextureScale(Detail, tiling);
        output.SetTextureOffset(Detail, offset);
        if (create) AssetDatabase.CreateAsset(output, matPath);
        if (AssetDatabase.GetAssetPath(output) != matPath)
            throw new IOException("材质保存失败：" + matPath);
        AssetDatabase.SetLabels(output, new[] { "WorldMapTileMaterial" });
        EditorUtility.SetDirty(output);
        CreatePseudoPrefabSOForAsset.Create(output);

        // 刷新后重新获取主材质，供 Project 窗口选中。
        output = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (output == null) throw new IOException("无法重新加载材质：" + matPath);
        return output;
    }

    private static void CalculateUV(Vector2 center, float span, float intensity,
                                    out Vector2 tiling, out Vector2 offset)
    {
        // UV = (worldXZ + packedRG * intensity - 0.5) * tiling + offset。
        // 用原扭曲贴图的平均 RG 补偿偏移，使水域包围盒中心落在纹理中心。
        tiling = new Vector2(1f / span, 1f / span);
        offset = new Vector2(.5f - (center.x + intensity - .5f) / span,
                              .5f - (center.y + .49961847f * intensity - .5f) / span);
    }

    private Texture2D SavePng(string path, string stamp)
    {
        byte[] data = preview.EncodeToPNG();
        if (data == null || data.Length == 0) throw new IOException("PNG 编码失败。");
        File.WriteAllBytes(path, data);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new IOException("无法导入 " + path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.alphaIsTransparency = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = Resolution;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.userData = stamp;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null) throw new IOException("无法读取生成的贴图：" + path);
        return texture;
    }

    // 以第一个水格为锚点，消除坐标舍入误差，避免相邻六边形之间产生缝隙。
    private static List<Vector2> SnapToGrid(List<Vector2> points)
    {
        var cells = new List<Vector2>();
        var keys = new HashSet<long>();
        Vector2 anchor = points[0];
        double errX = 0, errZ = 0;
        foreach (Vector2 p in points)
        {
            double x = ((double)p.x - anchor.x) / TileSpacing;
            double z = ((double)p.y - anchor.y) / TileSpacing;
            int q = (int)Math.Round(x * 2 / Root3);
            int row = (int)Math.Round(z - q * .5);
            double gx = q * Root3 * .5, gz = row + q * .5;
            double ex = x - gx, ez = z - gz;
            if (ex * ex + ez * ez > .12 * .12)
                throw new InvalidOperationException("水格中心偏离世界地图网格，XZ = " + p.ToString("F3"));
            if (!keys.Add(((long)q << 32) | (uint)row)) continue;
            cells.Add(new Vector2((float)(anchor.x + gx * TileSpacing), (float)(anchor.y + gz * TileSpacing)));
            errX += ex;
            errZ += ez;
        }
        for (int i = 0; i < cells.Count; ++i)
            cells[i] = new Vector2(cells[i].x + (float)(TileSpacing * errX / cells.Count),
                                   cells[i].y + (float)(TileSpacing * errZ / cells.Count));
        return cells;
    }

    private static Color32[] Bake(List<Vector2> cells, out Vector2 center, out float span)
    {
        float minX = cells[0].x, maxX = minX, minZ = cells[0].y, maxZ = minZ;
        foreach (Vector2 p in cells)
        {
            minX = Math.Min(minX, p.x); maxX = Math.Max(maxX, p.x);
            minZ = Math.Min(minZ, p.y); maxZ = Math.Max(maxZ, p.y);
        }
        center = new Vector2((minX + maxX) * .5f, (minZ + maxZ) * .5f);
        span = Math.Max(maxX - minX, maxZ - minZ) + TileSpacing * 3.2f;
        float pixelsPerTile = Resolution * TileSpacing / span;
        if (pixelsPerTile < 8f)
            throw new InvalidOperationException("水域跨度过大，请检查选区是否包含其他地图。");

        // 先画出水域并集，再算到岸线的距离，共边不会被画成浅水。
        bool[] water = new bool[Resolution * Resolution];
        double radius = pixelsPerTile / Root3 + 1;
        foreach (Vector2 p in cells)
        {
            double u = ((double)p.x - center.x) * Resolution / span + Resolution * .5;
            double v = ((double)p.y - center.y) * Resolution / span + Resolution * .5;
            int x0 = Math.Max(0, (int)(u - radius)), x1 = Math.Min(Resolution - 1, (int)(u + radius));
            int y0 = Math.Max(0, (int)(v - radius)), y1 = Math.Min(Resolution - 1, (int)(v + radius));
            for (int y = y0; y <= y1; ++y)
                for (int x = x0; x <= x1; ++x)
                {
                    double dx = Math.Abs(x + .5 - u) / pixelsPerTile;
                    double dz = Math.Abs(y + .5 - v) / pixelsPerTile;
                    if (dz <= .5001 && Root3 * dx + dz <= 1.0002)
                        water[y * Resolution + x] = true;
                }
        }

        float[] distance = SquaredDistance(water, Resolution, false);
        float[] scratch = SquaredDistance(water, Resolution, true);
        for (int i = 0; i < water.Length; ++i)
        {
            float d = water[i] ? distance[i] : scratch[i];
            distance[i] = ((float)Math.Sqrt(d) - .5f) * (water[i] ? 1 : -1) / pixelsPerTile;
        }
        int r = Math.Max(1, (int)Math.Round(.055 * pixelsPerTile - .5));
        for (int k = 0; k < 3; ++k)
        {
            BlurAndTranspose(distance, scratch, Resolution, r);
            BlurAndTranspose(scratch, distance, Resolution, r);
        }
        var pixels = new Color32[water.Length];
        for (int i = 0; i < pixels.Length; ++i) pixels[i] = Shade(distance[i]);
        return pixels;
    }

    // 先沿行、再沿列计算到目标像素的最小距离平方。
    private static float[] SquaredDistance(bool[] mask, int n, bool target)
    {
        float[] d = new float[n * n], f = new float[n];
        int[] sites = new int[n];
        double[] cuts = new double[n + 1];
        for (int i = 0; i < d.Length; ++i) d[i] = mask[i] == target ? 0 : 3 * n * n;
        for (int axis = 0; axis < 2; ++axis)
        {
            int step = axis == 0 ? 1 : n;
            for (int line = 0; line < n; ++line)
            {
                int start = axis == 0 ? line * n : line;
                for (int j = 0; j < n; ++j) f[j] = d[start + j * step];
                int k = 0;
                sites[0] = 0;
                cuts[0] = double.NegativeInfinity;
                cuts[1] = double.PositiveInfinity;
                for (int q = 1; q < n; ++q)
                {
                    double crossing;
                    while (true)
                    {
                        int p = sites[k];
                        crossing = ((double)f[q] + q * q - f[p] - p * p) / (2.0 * (q - p));
                        if (crossing > cuts[k]) break;
                        --k;
                    }
                    sites[++k] = q;
                    cuts[k] = crossing;
                    cuts[k + 1] = double.PositiveInfinity;
                }
                k = 0;
                for (int q = 0; q < n; ++q)
                {
                    while (cuts[k + 1] < q) ++k;
                    int dx = q - sites[k];
                    d[start + q * step] = dx * dx + f[sites[k]];
                }
            }
        }
        return d;
    }

    private static void BlurAndTranspose(float[] src, float[] dst, int n, int r)
    {
        for (int y = 0; y < n; ++y)
        {
            int row = y * n;
            double sum = src[row] * (r + 1);
            for (int x = 1; x <= r; ++x) sum += src[row + x];
            for (int x = 0; x < n; ++x)
            {
                dst[x * n + y] = (float)(sum / (2 * r + 1));
                sum += src[row + Math.Min(n - 1, x + r + 1)] - src[row + Math.Max(0, x - r)];
            }
        }
    }

    // 固定岸线渐变，距离单位为格，负值在岸外。
    private static readonly float[] Stops = { -.65f, -.31f, -.135f, 0f, .12f, .245f, .40f, .60f, .83f, 1.1f };
    private static readonly Color32[] Palette =
    {
        new Color32(96,114,120,255), new Color32(126,159,154,255), new Color32(178,219,205,255),
        new Color32(155,191,182,255), new Color32(119,143,146,255), new Color32(90,105,116,255),
        new Color32(72,79,92,255), new Color32(59,63,77,255), new Color32(53,56,69,255),
        new Color32(49,52,65,255)
    };

    private static Color32 Shade(float d)
    {
        if (d <= Stops[0]) return Palette[0];
        for (int j = 1; j < Stops.Length; ++j)
        {
            if (d > Stops[j]) continue;
            float f = (d - Stops[j - 1]) / (Stops[j] - Stops[j - 1]);
            Color32 a = Palette[j - 1], b = Palette[j];
            return new Color32((byte)(a.r + (b.r - a.r) * f + .5f),
                               (byte)(a.g + (b.g - a.g) * f + .5f),
                               (byte)(a.b + (b.b - a.b) * f + .5f), 255);
        }
        return Palette[Palette.Length - 1];
    }
}
#endif

