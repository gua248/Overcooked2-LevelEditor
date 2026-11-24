using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    public class PseudoPrefabWorldMapPathStub : PseudoPrefabStub
    {
        [SerializeField] public PseudoPrefabSO meshSO;
        [SerializeField] public PseudoPrefabSO matSO;
        [SerializeField] public PseudoPrefabWorldMapNodeStub[] mapNodes;
    }
}