using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    [CreateAssetMenu(menuName = "LevelEditor/WorldMapInfoSO", order = -1000)]
    public class WorldMapInfoSO : ScriptableObject
    {
        [SerializeField] public LevelSetInfoSO levelSetInfo;
        [SerializeField] public string sceneName;

        [Header("Audio Settings")]
        [PseudoPrefabSOCategory("Music")]
        [SerializeField] public PseudoPrefabSO mapMusicSO;
        [SerializeField] public AudioClip mapMusic;
        [PseudoPrefabSOCategory("AudioDirectory")]
        [SerializeField] public PseudoPrefabSO[] audioDirectorySOs = new PseudoPrefabSO[0];

        [SerializeField] public string[] dependencies;
    }
}