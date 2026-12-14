using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    public class PseudoPrefabWorldMapPortalStub : PseudoPrefabStub
    {
        [SerializeField] public PseudoPrefabWorldMapPortalStub exitPortal;
        [SerializeField] public PseudoPrefabTeleportalStub.PortalColor portalColor;
        [SerializeField] public bool doubleSided = false;

        [HideInInspector]
        [SerializeField] public PseudoPrefabSO[] materialSOs;

        [HideInInspector]
        [SerializeField] public PseudoPrefabSO[] pfxMaterialSOs;

        [HideInInspector]
        [SerializeField] public Color[] pfxColors;
    }
}