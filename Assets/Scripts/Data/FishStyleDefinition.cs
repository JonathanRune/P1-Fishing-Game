/// Defines the visual style shared by one or more fish.
/// Used to keep the game's art direction consistent.

/// Broad categories describing how fish are visually illustrated.
public enum FishStyleFamily
{
    /// <summary>Cartoon-like illustrations with expressive shapes and bold outlines.</summary>
    Cartoon,

    /// <summary>Hand-drawn artwork with rough lines and sketch-like details.</summary>
    Sketch,

    /// <summary>Painted artwork with visible brushwork, blending and organic textures.</summary>
    Painterly,

    /// <summary>Clean, precise artwork using geometric shapes and smooth edges.</summary>
    Irl,

    /// <summary>Artwork constructed from individual pixels with a limited resolution.</summary>
    PixelArt
}

/// Specific visual techniques or variations within a style family.
public enum FishStyleVariant
{
    None,
    Sticker,
    Doodle,
    CelShaded,
    Pencil,
    Watercolor,
    Flat,
    Animated,
    Shining,
}

public enum FishStyleTraits
{
    Calm,
    Aggressive,
    Cautious,
    Heavy,
    Chaotic,
}
