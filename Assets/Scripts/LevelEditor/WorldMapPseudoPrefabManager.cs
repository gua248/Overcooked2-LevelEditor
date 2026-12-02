using GameModes;
using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    [ExecuteInEditMode]
    [DefaultExecutionOrder(-100)]
    public class WorldMapPseudoPrefabManager : PseudoPrefabManagerBase
    {
        public WorldMapPseudoPrefabManagerStub stub;

        protected override void Awake()
        {
            stub = GetComponent<WorldMapPseudoPrefabManagerStub>();
        }

        protected override string[] GetDependencies()
        {
            return stub.worldMapInfo.dependencies;
        }

        public override void Init()
        {
            initializing = true;

            EnsureLoadAllAssetBundles();
            if (GameEditState == GameEditState.Game || GameEditState == GameEditState.Edit)
            {
                SetAssetRef();

                if (GameEditState == GameEditState.Game)
                {
                    GameSession gameSession = GameUtils.GetGameSession();
                    stub.BootstrapManagerGO.GetComponent<BootstrapManager>().EnsureSetup();
                    if (gameSession == null)
                    {
                        GameSession gameSession1 = GameUtils.GetGameSession();
                        WorldMapFlowController worldMapFlowController = stub.FlowManagerGO.GetComponent<WorldMapFlowController>();
                        SceneDirectoryData sceneDirectoryData = (SceneDirectoryData)typeof(WorldMapFlowController)
                            .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.NonPublic)
                            .GetValue(worldMapFlowController);
                        typeof(GameProgress)
                            .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                            .SetValue(gameSession1.Progress, sceneDirectoryData);
                        typeof(GameProgress)
                            .GetMethod("Awake", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                            .Invoke(gameSession1.Progress, null);

                        gameSession1.Progress.SetNGPlusDialogShown(gameSession1.Progress.SaveableData);
                        foreach (var level in gameSession1.Progress.SaveableData.Levels)
                        {
                            level.Purchased = true;
                            level.Revealed = true;
                            level.ObjectivesCompleted = true;
                            level.NGPEnabled = true;
                        }
                    }
                }

                editedMaterials.Clear();
                if (GameEditState == GameEditState.Game && stub.useDefault)
                    GenerateDefaultWorldMap();
                ResetAllPseudoPrefabs();
            }

            initializing = false;
        }

        // set all prefab ref in the scene
        protected override void SetAssetRef()
        {
            Component component;
            component = stub.AudioManagerGO.GetComponent<AudioManager>();
            AudioDirectoryData[] m_audioDirectories = new AudioDirectoryData[stub.worldMapInfo.audioDirectorySOs.Length];
            for (int i = 0; i < stub.worldMapInfo.audioDirectorySOs.Length; i++)
            {
                m_audioDirectories[i] = LoadAsset<AudioDirectoryData>(stub.worldMapInfo.audioDirectorySOs[i]);
                foreach (var audio in m_audioDirectories[i].LoopingAudio)
                    if (audio.Tag == GameLoopingAudioTag.Flamethrower)
                        audio.Volume = 0.5f;
            }
            typeof(AudioManager)
                .GetField("m_audioDirectories", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, m_audioDirectories);

            component = stub.OverlayGO.GetComponent<WorldMapOverlayUIController>();
            typeof(WorldMapOverlayUIController)
                .GetField("m_gameModeUIData", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset<GameModeUIData>(stub.GameModeUIDataSO));

            Font font = LoadAsset<Font>(stub.FontSO);
            foreach (var textGO in stub.TextGOs)
            {
                T17Text text = textGO.GetComponent<T17Text>();
                text.font = font;
            }

            WorldMapFlowController worldMapFlowController = stub.FlowManagerGO.GetComponent<WorldMapFlowController>();
            worldMapFlowController.m_hordeModeDialogPrefab = LoadAsset(stub.WorldMapInfoPopupSOs[0]).GetComponent<WorldMapInfoPopup>();
            worldMapFlowController.m_newGamePlusDialogPrefab = LoadAsset(stub.WorldMapInfoPopupSOs[1]).GetComponent<WorldMapInfoPopup>();
            worldMapFlowController.m_practiceModeDialogPrefab = LoadAsset(stub.WorldMapInfoPopupSOs[2]).GetComponent<WorldMapInfoPopup>();
            GameSession gameSession = GameUtils.GetGameSession();
            SceneDirectoryData sceneDirectoryData = 
                gameSession == null ?
                LevelConfigSetup.SetupSceneDirectoryData(stub.worldMapInfo.levelSetInfo) : 
                gameSession.Progress.GetSceneDirectory();
            typeof(WorldMapFlowController)
                .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(worldMapFlowController, sceneDirectoryData);

            component = stub.BootstrapManagerGO.GetComponent<BootstrapManager>();
            typeof(BootstrapManager)
                .GetField("m_gameMetaEnvironmentPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.GameMetaEnvironmentSO));

            AudioSource audioSource = stub.MapMusicGO.GetComponent<AudioSource>();
            AudioClip music =
                stub.worldMapInfo.mapMusic != null ? stub.worldMapInfo.mapMusic :
                stub.worldMapInfo.mapMusicSO != null ? LoadAsset<AudioClip>(stub.worldMapInfo.mapMusicSO) : null;
            audioSource.clip = music;
        }

        // unset all prefab ref in the scene
        protected override void UnSetAssetRef()
        {
            // fix: MissingReferenceException when opening another scene
            // during scene unload or destruction, GameObject teardown order is undefined
            // (ignoring DefaultExecutionOrder), so other GameObjects may already be destroyed
            if (stub.AudioManagerGO == null ||
                stub.OverlayGO == null ||
                stub.TextGOs.Any(x => x == null) ||
                stub.FlowManagerGO == null ||
                stub.BootstrapManagerGO == null ||
                stub.MapMusicGO == null)
                return;

            Component component;
            component = stub.AudioManagerGO.GetComponent<AudioManager>();
            AudioDirectoryData[] m_audioDirectories = (AudioDirectoryData[])typeof(AudioManager)
                .GetField("m_audioDirectories", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(component);
            for (int i = 0; i < m_audioDirectories.Length; i++)
            {
                m_audioDirectories[i] = null;
            }

            component = stub.OverlayGO.GetComponent<WorldMapOverlayUIController>();
            typeof(WorldMapOverlayUIController)
                .GetField("m_gameModeUIData", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(component, null);

            foreach (var textGO in stub.TextGOs)
            {
                T17Text text = textGO.GetComponent<T17Text>();
                text.font = null;
            }

            WorldMapFlowController worldMapFlowController = stub.FlowManagerGO.GetComponent<WorldMapFlowController>();
            worldMapFlowController.m_hordeModeDialogPrefab = null;
            worldMapFlowController.m_newGamePlusDialogPrefab = null;
            worldMapFlowController.m_practiceModeDialogPrefab = null;
            typeof(WorldMapFlowController)
                .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(worldMapFlowController, null);

            component = stub.BootstrapManagerGO.GetComponent<BootstrapManager>();
            typeof(BootstrapManager)
                .GetField("m_gameMetaEnvironmentPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);

            AudioSource audioSource = stub.MapMusicGO.GetComponent<AudioSource>();
            audioSource.clip = null;
        }

        private void GenerateDefaultWorldMap()
        {
            stub.tileGroupWest.SetActive(true);
            GameSession gameSession = GameUtils.GetGameSession();
            int numLevels = gameSession.Progress.GetSceneDirectory().Scenes.Length;
            if (numLevels > 1)
                stub.pathGroupWest.SetActive(true);
            for (int i = 1; i < numLevels; i += 2)
            {
                Vector3 offset = new Vector3(1.7320508f * 2 * (i - 1), 0f, 0f);
                GameObject tilegroup = Instantiate(stub.tileGroupNorth, offset, Quaternion.identity, stub.tileGroupNorth.transform.parent);
                var node = tilegroup.GetComponentInChildren<PseudoPrefabWorldMapNodeStub>(true);
                node.levelIndex = i;
                tilegroup.SetActive(true);
                GameObject pathGroup;
                if (i < numLevels - 1)
                    pathGroup = Instantiate(stub.pathGroupNorth, offset, Quaternion.identity, stub.pathGroupNorth.transform.parent);
                else
                    pathGroup = Instantiate(stub.pathGroupNorthEnd, offset, Quaternion.identity, stub.pathGroupNorthEnd.transform.parent);
                pathGroup.SetActive(true);
            }
            for (int i = 2; i < numLevels; i += 2)
            {
                Vector3 offset = new Vector3(1.7320508f * 2 * (i - 2), 0f, 0f);
                GameObject tilegroup = Instantiate(stub.tileGroupSouth, offset, Quaternion.identity, stub.tileGroupSouth.transform.parent);
                var node = tilegroup.GetComponentInChildren<PseudoPrefabWorldMapNodeStub>(true);
                node.levelIndex = i;
                tilegroup.SetActive(true);
                GameObject pathGroup;
                if (i < numLevels - 1)
                    pathGroup = Instantiate(stub.pathGroupSouth, offset, Quaternion.identity, stub.pathGroupSouth.transform.parent);
                else
                    pathGroup = Instantiate(stub.pathGroupSouthEnd, offset, Quaternion.identity, stub.pathGroupSouthEnd.transform.parent);
                pathGroup.SetActive(true);
            }
            Vector3 offsetEnd = new Vector3(1.7320508f * 2 * (numLevels - 3), 0f, 0f);
            GameObject tilegroupEnd = Instantiate(stub.tileGroupEast, offsetEnd, Quaternion.identity, stub.tileGroupEast.transform.parent);
            tilegroupEnd.SetActive(true);
        }
    }
}