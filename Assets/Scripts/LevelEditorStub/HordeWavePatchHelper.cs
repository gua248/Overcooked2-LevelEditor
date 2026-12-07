using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    public class HordeWavePatchHelper : MonoBehaviour
    {
        [SerializeField] public int[] waveIntervalLimits;

        [NonSerialized]
        public Dictionary<GameObject, int> enemyWaveDict = new Dictionary<GameObject, int>();

        [NonSerialized]
        public double allEnemySpawnedtime;

        [NonSerialized]
        public int lastWaveIndex = -1;

        [NonSerialized]
        public int waveIntervalLimit = 0;
    }
}