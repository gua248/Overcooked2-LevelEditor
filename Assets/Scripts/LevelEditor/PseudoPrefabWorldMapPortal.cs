using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    public class PseudoPrefabWorldMapPortal : PseudoPrefab
    {
        public override void ResetChild()
        {
            deactivateBeforeInstantiating = true;
            base.ResetChild();
        }

        public override void Setup()
        {
            PseudoPrefabWorldMapPortalStub teleportalStub = (PseudoPrefabWorldMapPortalStub)stub;
            EditorGridSnap editorGridSnap = childGameObject.GetComponent<EditorGridSnap>();
            if (editorGridSnap != null && !Application.isPlaying)
            {
                editorGridSnap.GetType()
                    .GetField("m_constrainY", BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(editorGridSnap, true);
            }

            DestroyImmediate(childGameObject.RequestComponentRecursive<GridAutoParenting>());
            DestroyImmediate(childGameObject.RequestComponentRecursive<WorldMapTileFlip>());
            DestroyImmediate(childGameObject.RequestComponentRecursive<WorldMapSceneryOptimizer>());

            Material material = PseudoPrefabManagerBase.LoadAsset<Material>(teleportalStub.materialSOs[(int)teleportalStub.portalColor]);
            childGameObject.transform.Find("SceneryOptimizer/Mesh/Portal/m_wizard_portal_02").GetComponent<Renderer>().sharedMaterial = material;
            Material material1 = PseudoPrefabManagerBase.LoadAsset<Material>(teleportalStub.pfxMaterialSOs[(int)teleportalStub.portalColor]);
            Color color = teleportalStub.pfxColors[(int)teleportalStub.portalColor];
            if (teleportalStub.portalColor == PseudoPrefabTeleportalStub.PortalColor.Blue || teleportalStub.portalColor == PseudoPrefabTeleportalStub.PortalColor.Tree)
            {
                material1 = new Material(material1);
                material1.SetColor("_colour", color);
            }
            childGameObject.transform.Find("SceneryOptimizer/Mesh/Portal/ms_pfx_Teleport_1").GetComponent<Renderer>().sharedMaterial = material1;

            GameObject portal = childGameObject.transform.Find("SceneryOptimizer/Mesh/Portal").gameObject;
            var colorOverLifetime = portal.transform.Find("pfx_EnergyOrbs").GetComponent<ParticleSystem>().colorOverLifetime;
            var newGradient = colorOverLifetime.color;
            var newColorKeys = newGradient.gradient.colorKeys;
            newColorKeys[1] = new GradientColorKey(color, newColorKeys[1].time);
            newColorKeys[2] = new GradientColorKey(color, newColorKeys[2].time);
            newGradient.gradient.SetKeys(newColorKeys, newGradient.gradient.alphaKeys);
            colorOverLifetime.color = newGradient;

            if (teleportalStub.doubleSided)
            {
                GameObject portalBack = Instantiate(portal, portal.transform.parent);
                portalBack.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                portalBack.transform.Find("pfx_EnergyOrbs").gameObject.SetActive(false);
                portalBack.transform.Find("ms_pfx_Teleport_1").gameObject.SetActive(false);
            }
        }

        public override void LateSetup()
        {
            PseudoPrefabWorldMapPortalStub teleportalStub = (PseudoPrefabWorldMapPortalStub)stub;
            WorldMapTeleportal portal = childGameObject.transform.Find("Teleportal").GetComponent<WorldMapTeleportal>();
            WorldMapTeleportal portalExit = teleportalStub.exitPortal.GetComponent<PseudoPrefab>().childGameObject.transform.Find("Teleportal").GetComponent<WorldMapTeleportal>();
            portal.m_exitPortal = portalExit.gameObject;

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