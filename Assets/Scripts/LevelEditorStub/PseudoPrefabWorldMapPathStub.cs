using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    public class PseudoPrefabWorldMapPathStub : PseudoPrefabStub
    {
        [PseudoPrefabSOCategory("WorldMapPathMesh")]
        [SerializeField] public PseudoPrefabSO meshSO;
        [PseudoPrefabSOCategory("WorldMapPathMaterial")]
        [SerializeField] public PseudoPrefabSO matSO;
        [SerializeField] public PseudoPrefabWorldMapNodeStub[] mapNodes;
    }
}