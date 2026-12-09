using LevelEditor;
using LevelEditorStub;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class BatchCreatePseudoPrefab
{
    public enum PseudoPrefabType
    {
        None = 0,
        WorldMapDressing,
    }

    [MenuItem("Assets/Batch Create PseudoPrefab", false, 200)]
    public static void CreatePseudoPrefab()
    {
        CreateSOs(PseudoPrefabType.None);
    }

    [MenuItem("Assets/Batch Create PseudoPrefab WorldMapDressing", false, 200)]
    public static void CreatePseudoPrefabWorldMapDressing()
    {
        CreateSOs(PseudoPrefabType.WorldMapDressing);
    }

    public static void CreateSOs(PseudoPrefabType type)
    {
        string outAssetPath = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (!AssetDatabase.IsValidFolder(outAssetPath))
        {
            EditorUtility.DisplayDialog("错误", "请先选中一个文件夹！", "确定");
            return;
        }
        string soPath = Path.Combine(outAssetPath, "pseudo_prefab_so").Replace("\\", "/");
        string prefabPath = Path.Combine(outAssetPath, "prefabs").Replace("\\", "/");

        if (!Directory.Exists(soPath))
        {
            Directory.CreateDirectory(soPath);
        }
        if (!Directory.Exists(prefabPath))
        {
            Directory.CreateDirectory(prefabPath);
        }

        // 1. 直接弹出系统文件夹选择面板
        // 参数说明：标题、默认打开路径（这里设为工程目录）、文件类型（留空表示选择文件夹）
        string selectedPath = EditorUtility.OpenFolderPanel("选择原资源文件夹", Application.dataPath, "");

        // 如果用户点击了“取消”或者关闭了面板，则直接退出
        if (string.IsNullOrEmpty(selectedPath))
        {
            return;
        }

        // 3. 遍历用户选中路径下的所有文件
        string[] files = Directory.GetFiles(selectedPath, "*.prefab", SearchOption.TopDirectoryOnly);
        string[] assetFiles = new string[0];
        //string[] assetFiles = Directory.GetFiles(selectedPath, "*.asset", SearchOption.TopDirectoryOnly);
        string[] matFiles = Directory.GetFiles(selectedPath, "*.mat", SearchOption.TopDirectoryOnly);
        int tot = files.Length + assetFiles.Length + matFiles.Length;

        int count = 0;
        EditorUtility.DisplayProgressBar("正在处理", "资源 0/" + tot.ToString(), 0);
        for (int i = 0; i < files.Length; i++)
        {
            EditorUtility.DisplayProgressBar(
                "正在处理",
                "资源 " + (count + 1).ToString() + "/" + tot.ToString(),
                (float)count / tot);

            string file = files[i];
            string standardizedPath = file.Replace('\\', '/');
            int index = standardizedPath.IndexOf("Assets/", System.StringComparison.OrdinalIgnoreCase);

            string assetPath = index != -1 ? standardizedPath.Substring(index) : standardizedPath;
            string nameWithoutExt = Path.GetFileNameWithoutExtension(file);

            // 4. 创建 ScriptableObject 实例
            PseudoPrefabSO soInstance = ScriptableObject.CreateInstance<PseudoPrefabSO>();
            //soInstance.assetPath = assetPath.Replace(".prefab", ".fbx");
            soInstance.assetPath = assetPath;
            soInstance.prefabName = nameWithoutExt;

            // 5. 拼接并在工程内创建该 .asset 资源
            string soSavePath = Path.Combine(soPath, nameWithoutExt + ".asset").Replace("\\", "/");
            AssetDatabase.CreateAsset(soInstance, soSavePath);

            // 5. 在内存中创建一个【临时】游戏物体（不显示在场景中，避免弄乱 Hierarchy）
            GameObject prefab = new GameObject(nameWithoutExt);
            Type prefabStubType =
                type == PseudoPrefabType.WorldMapDressing ? typeof(PseudoPrefabWorldMapDressingStub) :
                typeof(PseudoPrefabStub);
            Type prefabType =
                type == PseudoPrefabType.WorldMapDressing ? typeof(PseudoPrefabWorldMapDressing) :
                typeof(PseudoPrefab);
            PseudoPrefabStub stub = prefab.AddComponent(prefabStubType) as PseudoPrefabStub;
            stub.pseudoPrefabSO = soInstance;
            prefab.AddComponent(prefabType);

            string prefabSavePath = Path.Combine(prefabPath, nameWithoutExt + ".prefab").Replace("\\", "/");

            // 9. 核心：将这个配置好的游戏物体直接存为硬盘上的 Prefab
            PrefabUtility.CreatePrefab(prefabSavePath, prefab);
            UnityEngine.Object.DestroyImmediate(prefab);

            count++;
        }

        for (int i = 0; i < assetFiles.Length + matFiles.Length; i++)
        {
            EditorUtility.DisplayProgressBar(
                "正在处理",
                "资源 " + (count + 1).ToString() + "/" + tot.ToString(),
                (float)count / tot);

            string file = i < assetFiles.Length ? assetFiles[i] : matFiles[i - assetFiles.Length];
            string standardizedPath = file.Replace('\\', '/');
            int index = standardizedPath.IndexOf("Assets/", System.StringComparison.OrdinalIgnoreCase);

            string assetPath = index != -1 ? standardizedPath.Substring(index) : standardizedPath;
            string nameWithoutExt = Path.GetFileNameWithoutExtension(file);

            // 4. 创建 ScriptableObject 实例
            PseudoPrefabSO soInstance = ScriptableObject.CreateInstance<PseudoPrefabSO>();
            soInstance.assetPath = assetPath;
            soInstance.prefabName = nameWithoutExt;

            // 5. 拼接并在工程内创建该 .asset 资源
            string soSavePath = Path.Combine(soPath, nameWithoutExt + ".asset").Replace("\\", "/");
            AssetDatabase.CreateAsset(soInstance, soSavePath);

            count++;
        }

        // 6. 刷新编辑器
        EditorUtility.ClearProgressBar();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 7. 成功提示
        EditorUtility.DisplayDialog("成功", "已成功处理选中的文件夹！\n共生成 " + count.ToString() + " 个 PseudoPrefabSO", "确定");
    }
}