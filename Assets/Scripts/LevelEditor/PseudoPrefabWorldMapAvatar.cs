using LevelEditorStub;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace LevelEditor
{
    public class PseudoPrefabWorldMapAvatar : PseudoPrefab
    {
        public override void Setup()
        {
            PseudoPrefabWorldMapAvatarStub mapAvatarStub = (PseudoPrefabWorldMapAvatarStub)stub;
            if (mapAvatarStub.cameraGO != null)
            {
                Transform cameraTransform = mapAvatarStub.cameraGO.transform;
                cameraTransform.position = new Vector3(
                    childGameObject.transform.position.x,
                    cameraTransform.position.y,
                    childGameObject.transform.position.z - 13f);
                WorldMapCamera worldMapCamera = mapAvatarStub.cameraGO.GetComponent<WorldMapCamera>();
                typeof(WorldMapCamera)
                    .GetField("m_avatar", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapCamera, childGameObject);
            }

            childGameObject.GetComponent<MapAvatarControls>().m_bStartOnFirstNode = false;

            GameObject hordeTrail = PseudoPrefabManagerBase.LoadAsset(mapAvatarStub.hordeTrailSO);
            MapAvatarTrail mapAvatarTrail = childGameObject.GetComponent<MapAvatarTrail>();
            var field = typeof(MapAvatarTrail).GetField("m_configs", BindingFlags.Instance | BindingFlags.NonPublic);
            var configs = (Array)field.GetValue(mapAvatarTrail);
            var type = configs.GetType().GetElementType();
            var result = Array.CreateInstance(type, configs.Length * 2);
            Array.Copy(configs, result, configs.Length);
            var clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = 0; i < configs.Length; i++)
            {
                object copy = clone.Invoke(configs.GetValue(i), null);
                type.GetField("m_prefab").SetValue(copy, hordeTrail);
                type.GetField("m_trailableTiles").SetValue(copy, new[] { "Horde" });
                result.SetValue(copy, configs.Length + i);
            }
            field.SetValue(mapAvatarTrail, result);

            // fix: Assertion failure caused by distance sorting and scale 0 in animation
            ParticleSystemRenderer[] particleSystemRenderers = childGameObject.GetComponentsInChildren<ParticleSystemRenderer>(true);
            foreach (ParticleSystemRenderer particleSystemRenderer in particleSystemRenderers)
            {
                if (particleSystemRenderer.sortMode == ParticleSystemSortMode.Distance)
                    particleSystemRenderer.sortMode = ParticleSystemSortMode.None;
            }
        }

        public override void Cleanup()
        {
            PseudoPrefabWorldMapAvatarStub mapAvatarStub = (PseudoPrefabWorldMapAvatarStub)stub;
            if (mapAvatarStub.cameraGO != null)
            {
                WorldMapCamera worldMapCamera = mapAvatarStub.cameraGO.GetComponent<WorldMapCamera>();
                typeof(WorldMapCamera)
                    .GetField("m_avatar", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(worldMapCamera, null);
            }
        }
    }
}