using GameModes.Horde;
using LevelEditorStub;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    [ExecuteInEditMode]
    [DefaultExecutionOrder(-100)]
    public class PseudoPrefabManager : PseudoPrefabManagerBase
    {
        public PseudoPrefabManagerStub stub;

        protected override void Awake()
        {
            stub = GetComponent<PseudoPrefabManagerStub>();
        }

        protected override string[] GetDependencies()
        {
            return stub.levelInfo.dependencies;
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
                    stub.BootstrapManagerGO.GetComponent<KitchenBootstrapManager>().EnsureSetup();
                    if (gameSession == null)
                    {
                        GameSession gameSession1 = GameUtils.GetGameSession();
                        typeof(GameProgress)
                            .GetField("m_sceneDirectory", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                            .SetValue(gameSession1.Progress, LevelConfigSetup.SetupSceneDirectoryData(stub.levelInfo));
                        var sceneDirectoryVarientEntry = gameSession1.Progress.GetSceneDirectory().Scenes[0].GetSceneVarient(4);
                        gameSession1.LevelSettings = new GameSession.GameLevelSettings() { SceneDirectoryVarientEntry = sceneDirectoryVarientEntry };
                    }
                }

                editedMaterials.Clear();
                CustomRecipeOptionalRegister.BuildMaxCompositionDict(stub.levelInfo);
                ResetAllPseudoPrefabs();
            }

            initializing = false;
        }

        // set all prefab ref in the scene
        protected override void SetAssetRef()
        {
            Component component = stub.FlowManagerGO.GetComponent<LevelIntroFlowroutine>();
            LevelIntroFlowroutineData m_data = (LevelIntroFlowroutineData)component.GetType()
                .GetField("m_data", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(component);
            m_data.GoUIPrefab = LoadAsset(stub.GoSO);
            m_data.ReadyUIPrefab = LoadAsset(stub.ReadySO);
            m_data.TutorialPopup.Prefab = LoadAsset(stub.TutorialSplashSO);

            component = stub.FlowManagerGO.GetComponent<FlowControllerBase>();
            if (component is KitchenFlowControllerBase)
            {
                KitchenFlowControllerBase kitchenFlowControllerBase = component as KitchenFlowControllerBase;
                kitchenFlowControllerBase.m_maxOrdersAllowed = stub.levelInfo.maxOrderCount;
            }
            if (component is HordeFlowController)
            {
                HordeFlowController hordeFlowController = component as HordeFlowController;
                hordeFlowController.m_uiPrefab = LoadAsset(stub.hordeModeUISO);
                hordeFlowController.m_waveNumberUIPrefab = LoadAsset(stub.hordeWaveNumberUISO);
            }

            if (stub.RecipeUIGO != null)
            {
                component = stub.RecipeUIGO.GetComponent<RecipeFlowGUI>();
                component.GetType()
                    .GetField("m_recipeWidgetPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, LoadAsset(stub.RecipeUISO).GetComponent<RecipeWidgetUIController>());
                component.GetType()
                    .GetField("m_maxOrdersAllowed", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, stub.levelInfo.maxOrderCount);
            }

            component = stub.AudioManagerGO.GetComponent<CampaignAudioManager>();
            AudioClip music = 
                stub.levelInfo.inLevelMusic != null ? stub.levelInfo.inLevelMusic :
                stub.levelInfo.inLevelMusicSO != null ? LoadAsset<AudioClip>(stub.levelInfo.inLevelMusicSO) : null;
            component.GetType()
                .GetField("m_inLevelMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, music);
            component.GetType()
                .GetField("m_inLevelAmbiences", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, stub.levelInfo.inLevelAmbiences.Select(x => (GameLoopingAudioTag)x).ToArray());
            component.GetType()
                .GetField("m_summaryScreenMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset<AudioClip>(stub.RoundResultsSO));
            AudioDirectoryData[] m_audioDirectories = new AudioDirectoryData[stub.levelInfo.audioDirectorySOs.Length];
            for (int i = 0; i < stub.levelInfo.audioDirectorySOs.Length; i++)
            {
                m_audioDirectories[i] = LoadAsset<AudioDirectoryData>(stub.levelInfo.audioDirectorySOs[i]);
                foreach (var audio in m_audioDirectories[i].LoopingAudio)
                    if (audio.Tag == GameLoopingAudioTag.Flamethrower)
                        audio.Volume = 0.5f;
            }
            typeof(AudioManager)
                .GetField("m_audioDirectories", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, m_audioDirectories);

            component = stub.PlayerSwitchingManagerGO.GetComponent<PlayerSwitchingManager>();
            component.GetType()
                .GetField("m_transitionParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.PFXSOs[0]).GetComponent<ParticleSystem>());
            component.GetType()
                .GetField("m_transitionStartParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.PFXSOs[1]).GetComponent<ParticleSystem>());
            component.GetType()
                .GetField("m_transitionEndParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.PFXSOs[2]).GetComponent<ParticleSystem>());

            component = stub.BootstrapManagerGO.GetComponent<KitchenBootstrapManager>();
            ChefAvatarData chefAvatarData = LoadAsset<ChefAvatarData>(stub.PlayerBlackCatSO);
            ChefColourData[] chefColourData = stub.PlayerColourSOs.Select(x => LoadAsset<ChefColourData>(x)).ToArray();
            component.GetType()
                .GetField("m_playerOneChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[0]));
            component.GetType()
                .GetField("m_playerTwoChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[1]));
            component.GetType()
                .GetField("m_playerThreeChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[2]));
            component.GetType()
                .GetField("m_playerFourChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(chefAvatarData, chefColourData[3]));
            typeof(BootstrapManager)
                .GetField("m_gameMetaEnvironmentPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LoadAsset(stub.GameMetaEnvironmentSO));
            component.GetType()
                .GetField("m_bootstrapConfig", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, LevelConfigSetup.SetupConfig(stub.levelInfo, 4));

            if (stub.KillPlaneGO != null)
            {
                component = stub.KillPlaneGO.GetComponent<RespawnCollider>();
                if (stub.levelInfo.onDeathEffectSO != null)
                    (component as RespawnCollider).m_onDeathEffect = LoadAsset(stub.levelInfo.onDeathEffectSO);
            }
        }

        // unset all prefab ref in the scene
        protected override void UnSetAssetRef()
        {
            // fix: MissingReferenceException when opening another scene
            // during scene unload or destruction, GameObject teardown order is undefined
            // (ignoring DefaultExecutionOrder), so other GameObjects may already be destroyed
            if (stub.FlowManagerGO == null ||
                stub.AudioManagerGO == null ||
                stub.PlayerSwitchingManagerGO == null ||
                stub.BootstrapManagerGO == null)
                return;

            Component component = stub.FlowManagerGO.GetComponent<LevelIntroFlowroutine>();
            LevelIntroFlowroutineData m_data = (LevelIntroFlowroutineData)component.GetType()
                .GetField("m_data", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(component);
            m_data.GoUIPrefab = null;
            m_data.ReadyUIPrefab = null;
            m_data.TutorialPopup.Prefab = null;

            component = stub.FlowManagerGO.GetComponent<FlowControllerBase>();
            if (component is HordeFlowController)
            {
                HordeFlowController hordeFlowController = component as HordeFlowController;
                hordeFlowController.m_uiPrefab = null;
                hordeFlowController.m_waveNumberUIPrefab = null;
            }

            if (stub.RecipeUIGO != null)
            {
                component = stub.RecipeUIGO.GetComponent<RecipeFlowGUI>();
                component.GetType()
                    .GetField("m_recipeWidgetPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(component, null);
            }

            component = stub.AudioManagerGO.GetComponent<CampaignAudioManager>();
            component.GetType()
                .GetField("m_inLevelMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);
            component.GetType()
                .GetField("m_inLevelAmbiences", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameLoopingAudioTag[0]);
            component.GetType()
                .GetField("m_summaryScreenMusic", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);
            AudioDirectoryData[] m_audioDirectories = (AudioDirectoryData[])typeof(AudioManager)
                .GetField("m_audioDirectories", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(component);
            for (int i = 0; i < m_audioDirectories.Length; i++)
            {
                m_audioDirectories[i] = null;
            }

            component = stub.PlayerSwitchingManagerGO.GetComponent<PlayerSwitchingManager>();
            component.GetType()
                .GetField("m_transitionParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);
            component.GetType()
                .GetField("m_transitionStartParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);
            component.GetType()
                .GetField("m_transitionEndParticlePrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);

            component = stub.BootstrapManagerGO.GetComponent<KitchenBootstrapManager>();
            component.GetType()
                .GetField("m_playerOneChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(null, null));
            component.GetType()
                .GetField("m_playerTwoChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(null, null));
            component.GetType()
                .GetField("m_playerThreeChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(null, null));
            component.GetType()
                .GetField("m_playerFourChef", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, new GameSession.SelectedChefData(null, null));
            typeof(BootstrapManager)
                .GetField("m_gameMetaEnvironmentPrefab", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);
            component.GetType()
                .GetField("m_bootstrapConfig", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(component, null);

            if (stub.KillPlaneGO != null)
            {
                component = stub.KillPlaneGO.GetComponent<RespawnCollider>();
                (component as RespawnCollider).m_onDeathEffect = null;
            }
        }
    }
}