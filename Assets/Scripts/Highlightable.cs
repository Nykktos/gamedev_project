using System.Collections.Generic;
using UnityEngine;

public class Highlightable : MonoBehaviour
{
    [Header("3D meshes (emission glow)")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private float intensity = 0.3f;

    [Header("2D sprites (tint)")]
    [SerializeField] private Color spriteTint = new Color(1f, 0.95f, 0.5f);

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Material[] materials;
    private Color[] originalEmission;
    private bool[] hadEmission;

    private SpriteRenderer[] sprites;
    private Color[] originalSpriteColors;

    void Awake()
    {
        // Sprites
        sprites = GetComponentsInChildren<SpriteRenderer>();
        originalSpriteColors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            originalSpriteColors[i] = sprites[i].color;

        // Mesh materials (skip sprites so we don't instance their materials needlessly)
        var list = new List<Material>();
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is SpriteRenderer) continue;
            list.AddRange(r.materials);
        }

        materials = list.ToArray();
        originalEmission = new Color[materials.Length];
        hadEmission = new bool[materials.Length];

        for (int i = 0; i < materials.Length; i++)
        {
            if (!materials[i].HasProperty(EmissionColorId)) continue;
            hadEmission[i] = materials[i].IsKeywordEnabled("_EMISSION");
            originalEmission[i] = materials[i].GetColor(EmissionColorId);
        }
    }

    public void SetHighlight(bool on)
    {
        // Sprites: multiply the original color by the tint
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            sprites[i].color = on ? originalSpriteColors[i] * spriteTint : originalSpriteColors[i];
        }

        // Meshes: emission glow
        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] == null || !materials[i].HasProperty(EmissionColorId)) continue;

            if (on)
            {
                materials[i].EnableKeyword("_EMISSION");
                materials[i].SetColor(EmissionColorId, highlightColor * intensity);
            }
            else
            {
                if (!hadEmission[i]) materials[i].DisableKeyword("_EMISSION");
                materials[i].SetColor(EmissionColorId, originalEmission[i]);
            }
        }
    }
}