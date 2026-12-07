# Texture3D Fog: standalone Unity 6 / URP package

A **self-contained** folder with two high-quality, tileable 3D noise volumes, a Unity Editor importer, and an optional GPU noise generator. Drop the *Texture3D Fog* folder directly into your Unity project's **Assets** folder. No other repository, scene, ScriptableObject, or package is required.

**Important origin note:** These are newly generated noise textures and a standalone implementation of the Worley/cloud-noise approach discussed in [Sebastian Lague's Clouds repository](https://github.com/SebLague/Clouds). This is **not** an unmodified copy of that repository's scripts/assets. Because it is standalone, the prior SebLagueNoiseBaker script is **not** needed.

## Install, easiest path

1. Unzip and copy the **Texture3D Fog** folder to `YourUnityProject/Assets/Texture3D Fog` (do not copy an extra parent folder).
2. Let Unity finish importing and compiling (the first import may take a few seconds).
3. Choose **Tools > Texture3D Fog > Import Included Noise Textures**.
4. Find **Assets/Texture3D Fog/Generated/FogShapeNoise.asset** and **FogDetailNoise.asset**.
5. Assign them to **Texture3D** slots on your own volumetric fog material/shader.

The ready-made textures in `Source Data` are raw **RGBA32 voxels in Unity's x-fastest order**, not PNG textures. The Editor menu converts them to native `Texture3D` `.asset` files with **Repeat wrap** and **Trilinear filtering**. Leave `Source Data` in the folder if you want to reimport the preset volumes later. Existing generated `.asset` files are *not overwritten* by the preset import command.

## Textures

| Asset | Resolution | What it looks like | Contents |
|---|---|---|---|
| FogShapeNoise | 128 x 128 x 128 | Broad, soft cloudlike transitions | R: smoothed value-noise / Worley blend; G/B/A: progressively finer Worley |
| FogDetailNoise | 64 x 64 x 64 | Small gaps and wisps | R/G/B/A: 4 Worley scales |

Both volumes repeat across **all three axes**. RGB slice preview PNGs are in `Previews`; the actual data is 3D and must be imported via the menu above.

## Generate other variations (optional)

Choose **Tools > Texture3D Fog > Generate Custom Noise...** to change seeds, resolutions and RGBA-channel frequencies and generate new native Texture3D assets with the included GPU compute shader. Requires GPU support for compute shaders, R16G16B16A16_SFloat 3D render targets, and GPU readback. It is intended for Unity 6 on desktop hardware. Generated custom assets use unique names and do not overwrite your included presets.

The provided 128³/64³ presets do **not** require the compute shader or GPU readback, just the Unity Editor importer.

## Use with your volumetric fog shader

Your URP HLSL shader needs a 3D texture property for each asset:

```
_FogShapeNoise("Shape Noise", 3D) = "white" {}
_FogDetailNoise("Detail Noise", 3D) = "white" {}
```

See `Samples/FogNoiseSampling.hlsl` for the declarations, sample calls and an example density function. Sample 3D noise using **world-space XYZ coordinates**. Move sampling coordinates slowly over time for drifting fog. Noise sampling by itself does **not** render volumetric fog. Your shader also needs a valid URP fullscreen pass and integration of density along the view ray.

## Troubleshooting

- If the Tools menu is absent, fix errors in Unity's Console, then let Unity recompile.
- If the material is pink, fix the fog shader's compilation/URP fullscreen setup. The 3D texture package does not repair other shaders.
- If custom generation fails on your GPU, use the included preset import command instead.
- If you relocate the folder, keep `Editor/FogNoiseTools.cs` directly under the folder named `Texture3D Fog`; the importer discovers the folder automatically.
- The noise textures are grayscale *per channel*. Preview them by sampling a slice; a regular 2D Image component cannot display the whole 3D volume.

## Acknowledgement

Noise design inspired by Sebastian Lague's [Clouds](https://github.com/SebLague/Clouds), released under the MIT License. This package's code and data are independently produced and do not include original repository code.
