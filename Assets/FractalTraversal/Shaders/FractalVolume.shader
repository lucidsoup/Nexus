// FractalVolume.shader
// Raymarched fractal (Mandelbulb, Mandelbox, Menger) inside a cube mesh.
// - Put this material on a unit cube (Unity built-in Cube). Scale the cube to
//   set the volume size. The camera can be inside or outside the cube.
// - Writes correct depth, so avatars, mirrors and world geometry sort right.
// - Single-pass stereo instanced VR: supported.
// - Stencil properties let the portal system show it only through doorways.
// - Reacts to AudioLink and to the live control globals (FractalLive.cginc).
// Built-in Render Pipeline. No textures. No external data.

Shader "FractalWorld/FractalVolume"
{
    Properties
    {
        [Header(Fractal)]
        [KeywordEnum(Mandelbulb, Mandelbox, Menger)] _Fractal ("Fractal type", Float) = 0
        _Power ("Mandelbulb power", Range(2, 16)) = 8
        _BoxScale ("Mandelbox scale", Range(-3, 3)) = 2
        _Morph ("Morph amplitude", Range(0, 4)) = 1
        _MorphSpeed ("Morph speed", Range(0, 1)) = 0.05
        _Iterations ("Iterations", Range(2, 16)) = 10
        _FractalCenter ("Fractal center (object space)", Vector) = (0, 0, 0, 0)
        _FractalZoom ("Fractal units per object unit", Float) = 3
        _BoundRadius ("Bounding radius (fractal units)", Float) = 1.3
        _Spin ("Spin speed (rad/s)", Float) = 0.02

        [Header(Chamber mode)]
        [Toggle] _Chamber ("Chamber (turn the fractal inside-out around the core point)", Float) = 0
        _ChamberCore ("Core point (fractal units, inside the solid)", Vector) = (0, 0, 0, 0)
        _ChamberWander ("Core wander distance (fractal units)", Float) = 0
        [Toggle] _ChamberWanderAxis ("Wander along one axis at a time", Float) = 0
        _ChamberSpeed ("Wander speed", Float) = 1
        [Toggle] _Fold ("Fold the room onto itself (half-turn symmetry)", Float) = 0
        _FoldSpeed ("Fold line turn speed (rad/s)", Float) = 0.03
        _Breathe ("Walls breathe in and out (0-0.4)", Range(0, 0.4)) = 0
        [Toggle] _Roots ("Grow roots up to the paths (Udon anchors)", Float) = 0
        _RootSpace ("Space id that owns the anchors", Float) = -1
        _RootBlend ("Root blend into the walls (metres)", Float) = 4

        [Header(Raymarch)]
        _MaxSteps ("Max steps (High quality)", Range(16, 300)) = 140
        _DetailScale ("Detail (pixel cone angle)", Range(0.0002, 0.01)) = 0.0015
        _StateQuality ("State quality (set by Udon)", Range(0.1, 1)) = 1

        [Header(Colour)]
        _PalA ("Palette A", Color) = (0.22, 0.08, 0.32, 1)
        _PalB ("Palette B", Color) = (0.38, 0.30, 0.42, 1)
        _PalC ("Palette C", Color) = (1, 1, 1, 1)
        _PalD ("Palette D", Color) = (0.00, 0.33, 0.67, 1)
        _PaletteScale ("Palette scale", Float) = 1.2
        _PaletteSpeed ("Palette drift speed", Float) = 0.02
        _GlowColor ("Glow colour", Color) = (1, 0.1, 0.8, 1)
        _GlowStrength ("Glow strength", Range(0, 3)) = 0.7
        _LightDir ("Light direction", Vector) = (0.4, 0.8, 0.3, 0)

        [Header(Atmosphere)]
        [Toggle] _Background ("Draw sky when the ray misses (enclosing volume)", Float) = 1
        _SkyTop ("Sky top", Color) = (0.05, 0.0, 0.09, 1)
        _SkyBottom ("Sky bottom", Color) = (0.0, 0.0, 0.01, 1)
        _FogColor ("Fog colour", Color) = (0.02, 0.0, 0.05, 1)
        _FogDensity ("Fog density (per metre)", Range(0, 0.2)) = 0.006

        [Header(Audio)]
        _AudioGain ("AudioLink gain", Range(0, 4)) = 1

        [Header(Stencil set by the portal system)]
        _StencilRef ("Stencil ref", Int) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil compare", Float) = 8
    }


    // PC (Direct3D 11): conservative depth keeps early depth and stencil
    // rejection. Pixels outside a doorway mask then cost almost nothing.
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" "IgnoreProjector"="True" }
        Cull Front
        ZWrite On
        ZTest LEqual
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 5.0
            #pragma only_renderers d3d11
            #pragma shader_feature_local _FRACTAL_MANDELBULB _FRACTAL_MANDELBOX _FRACTAL_MENGER
            #if defined(UNITY_REVERSED_Z)
                #define FRACTAL_CONSERVATIVE_DEPTH
            #endif
            #include "FractalVolumeCore.cginc"
            ENDCG
        }
    }

    // All other platforms (Quest / Android, Vulkan, OpenGL).
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" "IgnoreProjector"="True" }
        Cull Front
        ZWrite On
        ZTest LEqual
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma shader_feature_local _FRACTAL_MANDELBULB _FRACTAL_MANDELBOX _FRACTAL_MENGER
            #include "FractalVolumeCore.cginc"
            ENDCG
        }
    }
    Fallback Off
}
