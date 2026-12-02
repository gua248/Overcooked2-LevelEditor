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

        [Header("Default World Map")]
        [SerializeField] public bool useDefault = false;
        [SerializeField] public GameObject tileGroupNorth;
        [SerializeField] public GameObject tileGroupSouth;
        [SerializeField] public GameObject tileGroupWest;
        [SerializeField] public GameObject tileGroupEast;
        [SerializeField] public GameObject pathGroupNorth;
        [SerializeField] public GameObject pathGroupNorthEnd;
        [SerializeField] public GameObject pathGroupSouth;
        [SerializeField] public GameObject pathGroupSouthEnd;
        [SerializeField] public GameObject pathGroupWest;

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