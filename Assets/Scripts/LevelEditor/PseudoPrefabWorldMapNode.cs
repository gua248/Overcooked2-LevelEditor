using GameModes.Horde;
using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    public class PseudoPrefabWorldMapNode : PseudoPrefab
    {
        public override void ResetChild()
        {
            deactivateBeforeInstantiating = true;
            base.ResetChild();
        }

        public override void Setup()
        {
            PseudoPrefabWorldMapNodeStub nodeStub = (PseudoPrefabWorldMapNodeStub)stub;
            childGameObject.GetComponent<LevelPortalMapNode>().m_levelIndex = nodeStub.levelIndex;
            WorldMapPseudoPrefabManager manager = PseudoPrefabManagerBase.Instance as WorldMapPseudoPrefabManager;
            if (manager == null) return;
            SceneDirectoryData sceneDirectoryData = manager.stub.FlowManagerGO.GetComponent<WorldMapFlowController>().GetSceneDirectory();
            if (sceneDirectoryData != null &&
                sceneDirectoryData.Scenes[nodeStub.levelIndex].SceneVarients[0].LevelConfig is HordeLevelConfig)
            {
                Material defaultMat = PseudoPrefabManagerBase.LoadAsset<Material>(nodeStub.defaultMatSO);
                Mesh defaultMesh = PseudoPrefabManagerBase.LoadAsset<Mesh>(nodeStub.defaultMeshSO);
                FlagHandler flagHandler = childGameObject.transform.Find("MapFlag").GetComponent<FlagHandler>();
                typeof(FlagHandler)
                    .GetField("m_unCompleteMesh", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(flagHandler, defaultMesh);
                Mesh[] m_completeMeshs = (Mesh[])typeof(FlagHandler)
                    .GetField("m_completeMeshs", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(flagHandler);
                typeof(FlagHandler)
                    .GetField("m_completeMeshs", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(flagHandler, m_completeMeshs.Take(4).ToArray());
                Transform flag = childGameObject.transform.Find("MapFlag/Skyscraper_A/Mesh");
                flag.GetComponent<MeshFilter>().sharedMesh = defaultMesh;
                flag.GetComponent<MeshRenderer>().sharedMaterial = defaultMat;
            }
        }

        public override void LateSetup()
        {
            if (PseudoPrefabManagerBase.Instance.GameEditState == GameEditState.Game)
            {
                foreach (GridAutoParenting gridAutoParenting in childGameObject.GetComponentsInChildren<GridAutoParenting>())
                {
                    typeof(GridAutoParenting)
                        .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(gridAutoParenting, null);
                }
            }
        }
    }
}