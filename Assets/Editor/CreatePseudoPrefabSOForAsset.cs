using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CreatePseudoPrefabSOForAsset
{
    [MenuItem("Assets/Create PseudoPrefabSO For Asset", false, 202)]
    public static void Create()
    {
        Create(Selection.activeObject);
    }

    public static void Create(Object selectedAsset)
    {
        if (selectedAsset == null) return;

        string assetPath = AssetDatabase.GetAssetPath(selectedAsset);
        if (string.IsNullOrEmpty(assetPath) || AssetDatabase.IsValidFolder(assetPath)) return;

        foreach (Object subAsset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (subAsset is PseudoPrefabSO && AssetDatabase.IsSubAsset(subAsset))
            {
                PseudoPrefabSO pseudoPrefabSO = (PseudoPrefabSO)subAsset;
                if (string.IsNullOrEmpty(pseudoPrefabSO.prefabName) &&
                    string.IsNullOrEmpty(pseudoPrefabSO.bundleName) &&
                    string.IsNullOrEmpty(pseudoPrefabSO.assetPath) &&
                    pseudoPrefabSO.asset == selectedAsset)
                    Object.DestroyImmediate(subAsset, true);
            }
        }

        PseudoPrefabSO assetSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
        assetSO.name = selectedAsset.name + "_so";
        assetSO.asset = selectedAsset;

        AssetDatabase.AddObjectToAsset(assetSO, assetPath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("已为资源创建 PseudoPrefabSO：" + selectedAsset.name);
    }
}
