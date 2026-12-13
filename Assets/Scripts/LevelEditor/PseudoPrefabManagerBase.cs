using LevelEditorStub;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LevelEditor
{
    public enum GameEditState
    {
        Edit,
        PrepareForBuilding,
        Game,
    }

    [ExecuteInEditMode]
    [DefaultExecutionOrder(-100)]
    public abstract class PseudoPrefabManagerBase : MonoBehaviour
    {
        public static PseudoPrefabManagerBase Instance;
        
        private Dictionary<string, AssetBundle> bundleDict = new Dictionary<string, AssetBundle>();
        private AssetBundleManifest assetBundleManifest = null;

        public Dictionary<string, Material> editedMaterials = new Dictionary<string, Material>();
        
        [NonSerialized]
        public bool prepareForBuilding;

        protected bool initializing;

        public GameEditState GameEditState
        {
            get
            {
                if (Application.isPlaying) return GameEditState.Game;
                else if (prepareForBuilding) return GameEditState.PrepareForBuilding;
                else return GameEditState.Edit;
            }
        }

#if UNITY_EDITOR
        public bool IsReadyForPreview
        {
            get
            {
                return 
                    assetBundleManifest != null && 
                    !initializing && 
                    GameEditState == GameEditState.Edit;
            }
        }

        public static event System.Action PreviewResourcesChanging;

        private static void NotifyPreviewResourcesChanging()
        {
            var callback = PreviewResourcesChanging;
            if (callback != null)
                callback();
        }
#endif

        protected virtual void Awake() { }

        private void OnEnable()
        {
#if UNITY_EDITOR
            if (BuildPipeline.isBuildingPlayer) prepareForBuilding = true;
#endif
            if (Instance != null && Instance.gameObject != this.gameObject)
            {
                Instance.gameObject.Destroy();
            }
            Instance = this;

            if (assetBundleManifest == null)
                Init();
        }

        // weird
        // when exiting play mode in editor,
        // assetBundleManifest != null after OnEnable() but
        // assetBundleManifest == null before Start()
        private void Start()
        {
            if (assetBundleManifest == null)
                Init();
        }

        private void OnDisable()
        {
            DeInit();
            Instance = null;
        }

        public virtual void Init()
        {
            initializing = true;
#if UNITY_EDITOR
            NotifyPreviewResourcesChanging();
#endif
            EnsureLoadAllAssetBundles();
            if (GameEditState == GameEditState.Game || GameEditState == GameEditState.Edit)
            {
                SetAssetRef();
                editedMaterials.Clear();
                ResetAllPseudoPrefabs();
            }

            initializing = false;
        }

        public virtual void DeInit()
        {
#if UNITY_EDITOR
            NotifyPreviewResourcesChanging();
#endif
            UnSetAssetRef();
            ClearAllPseudoPrefabs();
            RuntimePrefabManager.ClearAllRuntimePrefabs(true);
            foreach (var key in bundleDict.Keys.ToArray())
            {
                UnloadAssetBundle(key);
            }
            bundleDict.Clear();
            editedMaterials.Clear();
            assetBundleManifest = null;
        }

        protected abstract string[] GetDependencies();

        protected void EnsureLoadAllAssetBundles()
        {
            if (assetBundleManifest != null) return;
            string manifestAssetBundleName = "Windows";
            var bundle = LoadAssetBundle(manifestAssetBundleName, true);
            assetBundleManifest = bundle.LoadAsset("AssetBundleManifest") as AssetBundleManifest;

            foreach (string name in GetDependencies())
            {
                LoadAssetBundle(name, false);
            }
            Debug.Log("All loaded bundles: " + string.Join(" ", bundleDict.Select(x => x.Key).ToArray()));
        }

        protected abstract void SetAssetRef();

        protected abstract void UnSetAssetRef();

        public static void ResetAllPseudoPrefabs()
        {
            PseudoPrefab[] pseudoPrefabs = GameObject.FindObjectsOfType<PseudoPrefab>();
            foreach (var pseudoPrefab in pseudoPrefabs)
                pseudoPrefab.ResetChild();
            SetupCustomPrefab[] setupCustomPrefabs = GameObject.FindObjectsOfType<SetupCustomPrefab>();
            foreach (var setupCustomPrefab in setupCustomPrefabs)
                setupCustomPrefab.Setup();

            foreach (var pseudoPrefab in pseudoPrefabs)
                pseudoPrefab.LateSetup();
            foreach (var setupCustomPrefab in setupCustomPrefabs)
                setupCustomPrefab.LateSetup();
        }

        public static void ClearAllPseudoPrefabs()
        {
            PseudoPrefab[] pseudoPrefabs = GameObject.FindObjectsOfType<PseudoPrefab>();
            foreach (var pseudoPrefab in pseudoPrefabs)
                pseudoPrefab.ClearChild();
            SetupCustomPrefab[] setupCustomPrefabs = GameObject.FindObjectsOfType<SetupCustomPrefab>();
            foreach (var setupCustomPrefab in setupCustomPrefabs)
                setupCustomPrefab.Clear();
        }

        public static void SetupAfterStartSynchronisingAllPseudoPrefabs()
        {
            PseudoPrefab[] pseudoPrefabs = GameObject.FindObjectsOfType<PseudoPrefab>();
            foreach (var pseudoPrefab in pseudoPrefabs)
                pseudoPrefab.SetupAfterStartSynchronising();
        }

        public static AssetBundle GetAssetBundle(string bundleName)
        {
            return Instance.bundleDict[bundleName];
        }

        public static GameObject LoadAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            return LoadAsset<GameObject>(pseudoPrefabSO);
        }

        public static T LoadAsset<T>(PseudoPrefabSO pseudoPrefabSO) where T : UnityEngine.Object
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is T)
                return pseudoPrefabSO.asset as T;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            T asset = bundle.LoadAsset<T>(pseudoPrefabSO.assetPath);
            if (asset == null && !Instance.initializing)
            {
                Instance.DeInit();
                Instance.Init();
                bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
                asset = bundle.LoadAsset<T>(pseudoPrefabSO.assetPath);
            }
            return asset;
        }

        public static Sprite LoadSpriteSubAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is Sprite)
                return pseudoPrefabSO.asset as Sprite;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            var sprites = bundle.LoadAssetWithSubAssets<Sprite>(pseudoPrefabSO.assetPath);
            Sprite sprite = sprites.Length > 0 ? sprites[0] : null;
            if (sprite == null && !Instance.initializing)
            {
                Instance.DeInit();
                Instance.Init();
            }
            bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            sprites = bundle.LoadAssetWithSubAssets<Sprite>(pseudoPrefabSO.assetPath);
            sprite = sprites.Length > 0 ? sprites[0] : null;
            return sprite;
        }

        public static Mesh LoadMeshSubAsset(PseudoPrefabSO pseudoPrefabSO)
        {
            if (pseudoPrefabSO.asset != null && pseudoPrefabSO.asset is Mesh)
                return pseudoPrefabSO.asset as Mesh;
            AssetBundle bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            var meshes = bundle.LoadAssetWithSubAssets<Mesh>(pseudoPrefabSO.assetPath);
            Mesh mesh = meshes.Length > 0 ? meshes[0] : null;
            if (mesh == null && !Instance.initializing)
            {
                Instance.DeInit();
                Instance.Init();
            }
            bundle = GetAssetBundle(pseudoPrefabSO.bundleName);
            meshes = bundle.LoadAssetWithSubAssets<Mesh>(pseudoPrefabSO.assetPath);
            mesh = meshes.Length > 0 ? meshes[0] : null;
            return mesh;
        }

        private AssetBundle LoadAssetBundle(string assetBundleName, bool isLoadingAssetBundleManifest = false)
        {
            if (bundleDict.ContainsKey(assetBundleName) && bundleDict[assetBundleName] != null)
            {
                //Debug.Log("Loaded Asset Bundle : " + assetBundleName);
                return bundleDict[assetBundleName];
            }
            //Debug.Log("Loading Asset Bundle " + ((!isLoadingAssetBundleManifest) ? ": " : "Manifest: ") + assetBundleName);
            if (!isLoadingAssetBundleManifest && assetBundleManifest == null)
            {
                Debug.LogError("Please initialize AssetBundleManifest");
                return null;
            }
            LoadAssetBundleInternal(assetBundleName);
            if (!isLoadingAssetBundleManifest)
            {
                string[] allDependencies = assetBundleManifest.GetAllDependencies(assetBundleName);
                for (int j = 0; j < allDependencies.Length; j++)
                {
                    if (!bundleDict.ContainsKey(allDependencies[j]) || bundleDict[allDependencies[j]] == null)
                        LoadAssetBundleInternal(allDependencies[j]);
                }
            }
            return bundleDict[assetBundleName];
        }

        private void LoadAssetBundleInternal(string assetBundleName)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Windows/" + assetBundleName).Replace("\\", "/");

            //FileInfo fileInfo = new FileInfo(path);
            //long fileSizeInBytes = fileInfo.Length;
            //double fileSizeInMB = fileSizeInBytes / 1024.0 / 1024.0;
            //Debug.Log(string.Format("Loading bundle: {0}, size (MB): {1:F1}", assetBundleName, fileSizeInMB));

            AssetBundle assetBundle = AssetBundle.LoadFromFile(path);
            if (assetBundle == null)
            {
                Debug.LogError(string.Format("{0} is not a valid asset bundle.", assetBundleName));
            }
            else
            {
                bundleDict.SafeAdd(assetBundleName, assetBundle);
            }
        }

        private void UnloadAssetBundle(string assetBundleName)
        {
            if (bundleDict.ContainsKey(assetBundleName))
            {
                if (bundleDict[assetBundleName] != null)
                {
                    bundleDict[assetBundleName].Unload(true);
                    //Debug.Log(assetBundleName + " has been unloaded successfully.");
                }
                else
                {
                    //Debug.Log(assetBundleName + " to be unloaded is null.");
                }
                bundleDict.Remove(assetBundleName);
            }
            else
            {
                Debug.Log(assetBundleName + " to be unloaded is not loaded.");
            }
        }
    }
}