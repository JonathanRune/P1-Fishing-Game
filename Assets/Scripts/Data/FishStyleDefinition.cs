
using UnityEngine;

/// <summary>
/// Defines the visual style shared by one or more fish.
/// Used to keep the game's art direction consistent.
/// </summary>
[CreateAssetMenu(menuName = "Fishing/Fish Style")]
public class FishStyleDefinition : ScriptableObject
{
    [Header("Style Identity")]

    [Tooltip("The display name of this style, e.g. Cartoon Sticker or Watercolor.")]
    public string StyleName;

    [Tooltip("The main art style category. Determines the overall visual appearance.")]
    public FishStyleFamily Family;

    [Tooltip("The specific variation within the selected art style family.")]
    public FishStyleVariant Variant;


    [Header("Visual Assets")]

    [Tooltip("Material applied to fish using this style. Controls their visual rendering.")]
    public Material Material;

    [Tooltip("Reference sprite showing the intended outline and appearance of this style.")]
    public Sprite OutlineReference;
}

/// <summary>
/// Broad categories describing how fish are visually illustrated.
/// </summary>
public enum FishStyleFamily
{
    /// <summary>Cartoon-like illustrations with expressive shapes and bold outlines.</summary>
    Cartoon,

    /// <summary>Hand-drawn artwork with rough lines and sketch-like details.</summary>
    Sketch,

    /// <summary>Painted artwork with visible brushwork, blending and organic textures.</summary>
    Painterly,

    /// <summary>Clean, precise artwork using geometric shapes and smooth edges.</summary>
    Vector,

    /// <summary>Artwork constructed from individual pixels with a limited resolution.</summary>
    PixelArt
}

/// <summary>
/// Specific visual techniques or variations within a style family.
/// </summary>
public enum FishStyleVariant
{
    /// <summary>No specific variation. Uses the general family style.</summary>
    None,

    /// <summary>Sticker-like artwork with a prominent outline and often a white border.</summary>
    Sticker,

    /// <summary>Loose, playful hand-drawn illustrations with an informal appearance.</summary>
    Doodle,

    /// <summary>Shading in distinct color regions rather than smooth gradients.</summary>
    CelShaded,

    /// <summary>Artwork resembling pencil drawings with visible strokes.</summary>
    Pencil,

    /// <summary>Artwork resembling watercolor paintings with soft color transitions.</summary>
    Watercolor,

    /// <summary>Simple artwork using solid colors and minimal shading.</summary>
    Flat
}
