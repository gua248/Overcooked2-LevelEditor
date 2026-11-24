using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    public class PseudoPrefabWorldMapPath : PseudoPrefab
    {
        public override void ResetChild()
        {
            deactivateBeforeInstantiating = true;
            base.ResetChild();
        }

        public override void Setup()
        {
            PseudoPrefabWorldMapPathStub mapPathStub = (PseudoPrefabWorldMapPathStub)stub;
            EditorGridSnap editorGridSnap = childGameObject.GetComponent<EditorGridSnap>();
            if (editorGridSnap != null && !Application.isPlaying)
            {
                editorGridSnap.GetType()
                    .GetField("m_constrainY", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(editorGridSnap, true);
            }

            Mesh mesh = PseudoPrefabManagerBase.LoadAsset<Mesh>(mapPathStub.meshSO);
            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(mapPathStub.matSO);
            MeshRenderer meshRenderer = childGameObject.RequestComponentRecursive<MeshRenderer>();
            meshRenderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer.sharedMaterials = new Material[] { material };
        }

        public override void LateSetup()
        {
            PseudoPrefabWorldMapPathStub mapPathStub = (PseudoPrefabWorldMapPathStub)stub;

            WorldMapPathFlip worldMapPathFlip = childGameObject.GetComponent<WorldMapPathFlip>();
            if (!mapPathStub.mapNodes.IsEmpty())
            {
                typeof(WorldMapFlipperBase)
                    .GetField("m_startFlipped", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapPathFlip, false);
                typeof(WorldMapPathFlip)
                    .GetField("m_levelPortalMapNode", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapPathFlip, mapPathStub.mapNodes.Select(
                        x => x.GetComponent<PseudoPrefabWorldMapNode>().childGameObject.GetComponent<MapNode>())
                    .ToArray());
            }
            else
            {
                typeof(WorldMapFlipperBase)
                    .GetField("m_startFlipped", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapPathFlip, true);
            }
            if (PseudoPrefabManagerBase.Instance.GameEditState == GameEditState.Game)
            {
                typeof(WorldMapPathFlip)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(worldMapPathFlip, null);
            }
        }
    }
}