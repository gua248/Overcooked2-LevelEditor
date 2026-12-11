using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    public class PseudoPrefabWorldMapTile : PseudoPrefab
    {
        public override void ResetChild()
        {
            deactivateBeforeInstantiating = true;
            base.ResetChild();
        }

        public override void Setup()
        {
            PseudoPrefabWorldMapTileStub mapTileStub = (PseudoPrefabWorldMapTileStub)stub;
            EditorGridSnap editorGridSnap = childGameObject.GetComponent<EditorGridSnap>();
            if (editorGridSnap != null && !Application.isPlaying)
            {
                editorGridSnap.GetType()
                    .GetField("m_constrainY", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(editorGridSnap, true);
            }

            if (mapTileStub.landType == PseudoPrefabWorldMapTileStub.LandType.Water)
            {
                childGameObject.name = "Rapids";
            }
            else if (mapTileStub.landType == PseudoPrefabWorldMapTileStub.LandType.Sky)
            {
                childGameObject.name = "Balloon";
            }
            else if (
                mapTileStub.landType == PseudoPrefabWorldMapTileStub.LandType.Snow ||
                mapTileStub.landType == PseudoPrefabWorldMapTileStub.LandType.Horde)
            {
                string name = mapTileStub.landType.ToString();
                childGameObject.name = name;
                TileCosmetics tileCosmetics = (TileCosmetics)typeof(WorldMapTileOptimizer)
                    .GetField("m_cosmetics", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(childGameObject.GetComponent<WorldMapTileOptimizer>());
                tileCosmetics.m_name = name;
            }

            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(mapTileStub.matSO);
            MeshRenderer meshRenderer = childGameObject.RequestComponentRecursive<MeshRenderer>();
            meshRenderer.sharedMaterials = new Material[] { material };
        }

        public override void LateSetup()
        {
            PseudoPrefabWorldMapTileStub mapTileStub = (PseudoPrefabWorldMapTileStub)stub;

            WorldMapTileFlip worldMapTileFlip = childGameObject.GetComponent<WorldMapTileFlip>();
            if (mapTileStub.mapNode != null)
            {
                typeof(WorldMapFlipperBase)
                    .GetField("m_startFlipped", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapTileFlip, false);
                worldMapTileFlip.m_flipOwnerData.m_levelMapNode = mapTileStub.mapNode
                    .GetComponent<PseudoPrefabWorldMapNode>().childGameObject.GetComponent<MapNode>();
            }
            else
            {
                typeof(WorldMapFlipperBase)
                    .GetField("m_startFlipped", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapTileFlip, true);
            }
            if (PseudoPrefabManagerBase.Instance.GameEditState == GameEditState.Game)
            {
                typeof(WorldMapTileFlip)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(worldMapTileFlip, null);
            }
        }
    }
}