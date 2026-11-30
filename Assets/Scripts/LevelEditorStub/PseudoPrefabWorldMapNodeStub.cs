using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    public class PseudoPrefabWorldMapNodeStub : PseudoPrefabStub
    {
        [SerializeField] public int levelIndex;
        [HideInInspector]
        [SerializeField] public PseudoPrefabSO defaultMatSO;
        [HideInInspector]
        [SerializeField] public PseudoPrefabSO defaultMeshSO;
    }
}