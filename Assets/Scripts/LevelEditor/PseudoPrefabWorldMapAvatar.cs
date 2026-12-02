using LevelEditorStub;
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
            Transform cameraTransform = mapAvatarStub.cameraGO.transform;
            cameraTransform.position = new Vector3(
                childGameObject.transform.position.x,
                cameraTransform.position.y,
                childGameObject.transform.position.z - 13f);
            WorldMapCamera worldMapCamera = mapAvatarStub.cameraGO.GetComponent<WorldMapCamera>();
            typeof(WorldMapCamera)
                .GetField("m_avatar", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(worldMapCamera, childGameObject);
            childGameObject.GetComponent<MapAvatarControls>().m_bStartOnFirstNode = false;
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