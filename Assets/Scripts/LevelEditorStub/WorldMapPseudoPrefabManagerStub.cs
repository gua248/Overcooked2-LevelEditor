using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    [DefaultExecutionOrder(-100)]
    public class WorldMapPseudoPrefabManagerStub : MonoBehaviour
    {
        [SerializeField] public WorldMapInfoSO worldMapInfo;

        [SerializeField] public GameObject AudioManagerGO;

        [SerializeField] public GameObject OverlayGO;
        [HideInInspector]
        [SerializeField] public PseudoPrefabSO GameModeUIDataSO;
        [SerializeField] public GameObject[] TextGOs;
        [HideInInspector]
        [SerializeField] public PseudoPrefabSO FontSO;

        [SerializeField] public GameObject FlowManagerGO;
        [HideInInspector]
        [SerializeField] public PseudoPrefabSO[] WorldMapInfoPopupSOs;

        [SerializeField] public GameObject BootstrapManagerGO;
        [HideInInspector]
        [SerializeField] public PseudoPrefabSO GameMetaEnvironmentSO;

        [SerializeField] public GameObject MapMusicGO;

        private void Awake()
        {
            // entry for bepinex plugin patch
        }

        private void OnDestroy()
        {
            // entry for bepinex plugin patch
        }
    }
}