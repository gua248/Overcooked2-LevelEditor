using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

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
            PseudoPrefabWorldMapDressingStub dressingStub = (PseudoPrefabWorldMapDressingStub)stub;

            DestroyImmediate(childGameObject.RequestComponentRecursive<GridAutoParenting>());
            DestroyImmediate(childGameObject.RequestComponentRecursive<WorldMapTileFlip>());
            DestroyImmediate(childGameObject.RequestComponentRecursive<WorldMapSceneryOptimizer>());

            Renderer renderer = childGameObject.RequestComponentRecursive<Renderer>();
            if (dressingStub.replaceMatSO != null && renderer != null)
            {
                Material material = PseudoPrefabManagerBase.LoadAsset<Material>(dressingStub.replaceMatSO);
                renderer.sharedMaterial = material;
            }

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
                            renderer.sharedMaterial = material;
                            break;
                        }
                    case "map_space_plants_02":
                    case "map_space_plants_03":
                        {
                            PseudoPrefabSO pseudoPrefabSO = ScriptableObject.CreateInstance<PseudoPrefabSO>();
                            pseudoPrefabSO.bundleName = "bundle33";
                            pseudoPrefabSO.assetPath = "Assets/models/map/meshes/materials/mat_map_space_plants_01.mat";
                            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(pseudoPrefabSO);
                            renderer.sharedMaterial = material;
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

                    case "p_dlc5_map_fog":
                        {
                            renderer.receiveShadows = false;
                            renderer.shadowCastingMode = ShadowCastingMode.Off;
                            break;
                        }

                    case "p_dlc5_map_citybuilding_01":
                        {
                            Material[] materials = GetComponent<PseudoPrefabSOArray>().pseudoPrefabSOs
                                .Select(x => PseudoPrefabManagerBase.LoadAsset<Material>(x)).ToArray();
                            Renderer[] renderers = childGameObject.RequestComponentsRecursive<Renderer>();
                            renderers[1].sharedMaterials = new Material[] { materials[0], materials[2] };
                            renderers[2].sharedMaterials = new Material[] { materials[0], materials[1] };
                            renderers[3].sharedMaterials = new Material[] { materials[3], renderers[3].sharedMaterials[1] };
                            renderers[4].sharedMaterials = new Material[] { materials[3], renderers[4].sharedMaterials[1] };
                            renderers[5].sharedMaterials = new Material[] { materials[0], materials[1] };
                            renderers[7].sharedMaterials = new Material[] { materials[3], renderers[7].sharedMaterials[1] };
                            renderers[8].sharedMaterials = new Material[] { materials[3], renderers[8].sharedMaterials[1] };
                            break;
                        }

                    case "p_dlc07_map_bread_path_02":
                        {
                            Transform path = childGameObject.transform.Find("Scenery_Optimizer/Mesh/WalkingBread_Walking_Map_01 (1)/Path");
                            path.Find("m_breadMap_01").gameObject.SetActive(true);
                            path.Find("m_breadMap_02").gameObject.SetActive(false);
                            break;
                        }

                    case "p_dlc08_map_citybuilding_01":
                        {
                            Material[] materials = GetComponent<PseudoPrefabSOArray>().pseudoPrefabSOs
                                .Select(x => PseudoPrefabManagerBase.LoadAsset<Material>(x)).ToArray();
                            Renderer[] renderers = childGameObject.RequestComponentsRecursive<Renderer>();
                            renderers[1].sharedMaterials = new Material[] { renderers[1].sharedMaterials[0], materials[0] };
                            renderers[2].sharedMaterials = new Material[] { materials[0], materials[1] };
                            renderers[5].sharedMaterials = new Material[] { materials[0], materials[1] };
                            break;
                        }

                    case "p_dlc4_map_river_02":
                        {
                            Transform t = childGameObject.transform.Find("Scenery_Optimizer/Mesh/ripples");
                            t.localPosition = new Vector3(0f, 0.016f, 0f);
                            break;
                        }

                    case "map_beachball":
                        {
                            Transform t = childGameObject.transform.Find("Scenery_Optimizer/Mesh");
                            t.gameObject.layer = LayerMask.NameToLayer("Attachments");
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