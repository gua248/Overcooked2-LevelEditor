using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    public class PseudoPrefabWorldMapTileStub : PseudoPrefabStub
    {
        [PseudoPrefabSOCategory("WorldMapTileMaterial")]
        [SerializeField] public PseudoPrefabSO matSO;
        [SerializeField] public LandType landType = LandType.Land;
        [SerializeField] public PseudoPrefabWorldMapNodeStub mapNode;

        public enum LandType
        {
            Land,
            Water,
            Sky,
            Snow,
            Horde,
        }
    }
}