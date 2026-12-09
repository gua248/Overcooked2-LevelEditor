using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    public class PseudoPrefabWorldMapDressing : PseudoPrefab
    {
        public override void ResetChild()
        {
            deactivateBeforeInstantiating = true;
            base.ResetChild();
        }

        public override void Setup()
        {
            DestroyImmediate(childGameObject.RequestComponentRecursive<GridAutoParenting>());
            DestroyImmediate(childGameObject.RequestComponentRecursive<WorldMapTileFlip>());
            DestroyImmediate(childGameObject.RequestComponentRecursive<WorldMapSceneryOptimizer>());

            SpecificPseudoPrefabTag specificPseudoPrefabTag = GetComponent<SpecificPseudoPrefabTag>();
            if (specificPseudoPrefabTag != null && !string.IsNullOrEmpty(specificPseudoPrefabTag.prefabTag))
            {
                switch (specificPseudoPrefabTag.prefabTag)
                {
                    case "map_cloud_04":
                        {
                            PseudoPrefabSO pseudoPrefabSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
                            pseudoPrefabSO.bundleName = "bundle33";
                            pseudoPrefabSO.assetPath = "Assets/models/map/meshes/textures/t_map_clouds_03.tga";
                            Texture texture = PseudoPrefabManagerBase.LoadAsset<Texture>(pseudoPrefabSO);
                            pseudoPrefabSO.assetPath = "Assets/models/map/meshes/materials/mat_map_cloud_04.mat";
                            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(pseudoPrefabSO);
                            material.SetTexture("_DiffuseMap", texture);
                            childGameObject.RequestComponentRecursive<Renderer>().sharedMaterial = material;
                            break;
                        }
                    case "map_cloud_01":
                    case "map_mine_track_01":
                        {
                            DestroyImmediate(childGameObject.GetComponent<Collider>());
                            break;
                        }
                    case "map_space_plants_01":
                        {
                            PseudoPrefabSO pseudoPrefabSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
                            pseudoPrefabSO.bundleName = "bundle33";
                            pseudoPrefabSO.assetPath = "Assets/models/map/meshes/materials/mat_map_space_plants_02.mat";
                            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(pseudoPrefabSO);
                            childGameObject.RequestComponentRecursive<Renderer>().sharedMaterial = material;
                            break;
                        }
                    case "map_space_plants_02":
                    case "map_space_plants_03":
                        {
                            PseudoPrefabSO pseudoPrefabSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
                            pseudoPrefabSO.bundleName = "bundle33";
                            pseudoPrefabSO.assetPath = "Assets/models/map/meshes/materials/mat_map_space_plants_01.mat";
                            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(pseudoPrefabSO);
                            childGameObject.RequestComponentRecursive<Renderer>().sharedMaterial = material;
                            break;
                        }

                    case "map_planet":
                        {
                            Transform meshTransform = childGameObject.transform.Find("Scenery_Optimizer/Mesh");
                            Rigidbody rigidbody = meshTransform.GetComponent<Rigidbody>();
                            if (rigidbody == null)
                                rigidbody = meshTransform.gameObject.AddComponent<Rigidbody>();
                            rigidbody.useGravity = false;
                            rigidbody.constraints = RigidbodyConstraints.FreezeAll & ~RigidbodyConstraints.FreezeRotationY;

                            PseudoPrefabSO pseudoPrefabSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
                            pseudoPrefabSO.bundleName = "bundle1";
                            pseudoPrefabSO.assetPath = "Assets/animations/worldmap/Map_Rotator.controller";
                            RuntimeAnimatorController controller = PseudoPrefabManagerBase.LoadAsset<RuntimeAnimatorController>(pseudoPrefabSO);
                            Animator animator = childGameObject.GetComponent<Animator>();
                            if (animator == null)
                                animator = childGameObject.AddComponent<Animator>();
                            animator.runtimeAnimatorController = controller;
                            break;
                        }

                    default:
                        break;
                }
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