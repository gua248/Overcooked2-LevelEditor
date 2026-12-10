using System;
using System.Collections.Generic;
using UnityEngine;

namespace LevelEditorStub
{
    [ExecuteInEditMode]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WorldTextMesh : MonoBehaviour
    {
        [Tooltip("0-9 and -. Use * for the bone icon and ! for the bread icon.")]
        public string text = "*!1-1";

        [Tooltip("Height of a digit quad, in local units.")]
        [Range(0.01f, 10f)]
        public float characterHeight = 2f;

        [Tooltip("Space between character quads, in local units.")]
        [Range(0f, 2f)]
        public float spacing = 0.35f;

        public bool centered = true;

        private const float AtlasWidth = 4096f;
        private const float AtlasHeight = 2048f;
        private const int MaxGlyphs = 16000; // Stay within 16-bit mesh indices.

        [NonSerialized] private MeshFilter meshFilter;
        [NonSerialized] private Mesh generatedMesh;

#if UNITY_EDITOR
        [NonSerialized] private bool previewDirty;
#endif

        private struct Glyph
        {
            // Pixel coordinates use the PNG's top-left origin, with 4px padding.
            public Rect pixels;
            public float heightScale;

            public Glyph(int x, int y, int width, int height, float scale = 1f)
            {
                pixels = new Rect(x, y, width, height);
                heightScale = scale;
            }
        }

        private static bool TryGetGlyph(char c, out Glyph glyph)
        {
            switch (c)
            {
                case '0': glyph = new Glyph(3298, 979, 524, 559); return true;
                case '1': glyph = new Glyph(123, 117, 422, 478); return true;
                case '2': glyph = new Glyph(817, 39, 442, 557); return true;
                case '3': glyph = new Glyph(1527, 45, 421, 548); return true;
                case '4': glyph = new Glyph(15, 982, 552, 548); return true;
                case '5': glyph = new Glyph(773, 972, 508, 558); return true;
                case '6': glyph = new Glyph(1454, 972, 566, 557); return true;
                case '7': glyph = new Glyph(2275, 51, 518, 558); return true;
                case '8': glyph = new Glyph(3298, 50, 520, 560); return true;
                case '9': glyph = new Glyph(2274, 978, 504, 560); return true;
                case '-': glyph = new Glyph(162, 1797, 258, 145, 0.25f); return true;
                case '*': glyph = new Glyph(591, 1553, 905, 472, 0.85f); return true;
                case '!': glyph = new Glyph(2854, 1560, 437, 448, 1.1f); return true;
                default: glyph = default(Glyph); return false;
            }
        }

        private void Awake()
        {
            if (Application.isPlaying)
                Rebuild();
        }

#if UNITY_EDITOR
        private void OnEnable()
        {
            previewDirty = true;
        }

        private void OnValidate()
        {
            previewDirty = true;
        }

        private void Update()
        {
            if (Application.isPlaying || !previewDirty)
                return;

            previewDirty = false;

            // Preview scene instances only, not prefab assets in the Project.
            if (!gameObject.scene.IsValid())
                return;

            Rebuild();
        }
#endif

        private void Rebuild()
        {
            if (meshFilter == null)
                meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null)
                return;

            if (generatedMesh == null)
            {
                generatedMesh = new Mesh();
                generatedMesh.name = "WorldTextMesh (Generated)";
                generatedMesh.hideFlags = HideFlags.HideAndDontSave;
            }

            var glyphs = new List<Glyph>();
            bool hasUnsupportedCharacters = false;
            string content = text ?? string.Empty;
            for (int i = 0; i < content.Length; i++)
            {
                Glyph glyph;
                if (!TryGetGlyph(content[i], out glyph))
                {
                    hasUnsupportedCharacters = true;
                    continue;
                }
                if (glyphs.Count == MaxGlyphs)
                {
                    Debug.LogWarning("WorldTextMesh: text truncated to 16000 glyphs.", this);
                    break;
                }
                glyphs.Add(glyph);
            }
            if (hasUnsupportedCharacters)
                Debug.LogWarning("WorldTextMesh: skipped unsupported characters; use 0-9, -, * or !.", this);

            float totalWidth = 0f;
            for (int i = 0; i < glyphs.Count; i++)
                totalWidth += GetWidth(glyphs[i]);
            if (glyphs.Count > 1)
                totalWidth += spacing * (glyphs.Count - 1);

            var vertices = new Vector3[glyphs.Count * 4];
            var normals = new Vector3[vertices.Length];
            var tangents = new Vector4[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[glyphs.Count * 6];

            float cursor = centered ? -totalWidth * 0.5f : 0f;
            Vector4 tangent = new Vector4(-1f, 0f, 0f, -1f);

            for (int i = 0; i < glyphs.Count; i++)
            {
                Glyph glyph = glyphs[i];
                float width = GetWidth(glyph);
                float halfHeight = characterHeight * glyph.heightScale * 0.5f;
                int v = i * 4;

                vertices[v] = new Vector3(-cursor, 0f, halfHeight);
                vertices[v + 1] = new Vector3(-cursor, 0f, -halfHeight);
                vertices[v + 2] = new Vector3(-(cursor + width), 0f, -halfHeight);
                vertices[v + 3] = new Vector3(-(cursor + width), 0f, halfHeight);

                float uMin = glyph.pixels.xMin / AtlasWidth;
                float uMax = glyph.pixels.xMax / AtlasWidth;
                // PNG Y grows downwards, while Unity V grows upwards.
                float vMin = 1f - glyph.pixels.yMax / AtlasHeight;
                float vMax = 1f - glyph.pixels.yMin / AtlasHeight;
                uv[v] = new Vector2(uMin, vMin);
                uv[v + 1] = new Vector2(uMin, vMax);
                uv[v + 2] = new Vector2(uMax, vMax);
                uv[v + 3] = new Vector2(uMax, vMin);

                for (int j = 0; j < 4; j++)
                {
                    normals[v + j] = Vector3.up;
                    tangents[v + j] = tangent;
                }

                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
                cursor += width + spacing;
            }

            generatedMesh.Clear();
            generatedMesh.vertices = vertices;
            generatedMesh.uv = uv;
            generatedMesh.normals = normals;
            generatedMesh.tangents = tangents;
            generatedMesh.triangles = triangles;
            if (vertices.Length > 0)
                generatedMesh.RecalculateBounds();
            else
                generatedMesh.bounds = new Bounds(Vector3.zero, Vector3.zero);
            meshFilter.sharedMesh = generatedMesh;
        }

        private float GetWidth(Glyph glyph)
        {
            return characterHeight * glyph.heightScale *
                glyph.pixels.width / glyph.pixels.height;
        }

#if UNITY_EDITOR
        private void OnDisable()
        {
            previewDirty = false;
            // Runtime disable/enable preserves the mesh built in Awake.
            if (!Application.isPlaying)
                ReleaseMesh();
        }
#endif

        private void OnDestroy()
        {
            ReleaseMesh();
        }

        private void ReleaseMesh()
        {
            if (generatedMesh == null)
                return;
            if (meshFilter != null && meshFilter.sharedMesh == generatedMesh)
                meshFilter.sharedMesh = null;

            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(generatedMesh);

            generatedMesh = null;
        }
    }
}

