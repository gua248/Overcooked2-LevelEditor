using LevelEditorStub;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace LevelEditor
{
    public class PseudoPrefabConveyor : PseudoPrefab
    {
        public override void Setup()
        {
            PseudoPrefabConveyorStub conveyorStub = (PseudoPrefabConveyorStub)stub;
            ConveyorStation conveyorStation = childGameObject.GetComponent<ConveyorStation>();
            conveyorStation.m_conveySpeed = conveyorStub.conveySpeed;
            if (GetComponent<Animator>() != null)
            {
                TriggerAnimationOnConveyor triggerAnimationOnConveyor = childGameObject.AddComponent<TriggerAnimationOnConveyor>();
                triggerAnimationOnConveyor.m_startTrigger = triggerAnimationOnConveyor.m_animationStartTrigger;
                foreach (var componet in gameObject.GetComponents<TriggerOnObject>())
                {
                    componet.m_targetObject = childGameObject;
                }
            }
        }

        public override void Cleanup()
        {
            foreach (var componet in gameObject.GetComponents<TriggerOnObject>())
            {
                componet.m_targetObject = null;
            }
        }
    }
}