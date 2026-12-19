// FractalCommon.cginc
// Shared helpers for the Fractal Traversal world shaders.
// Built-in Render Pipeline. Safe for single-pass stereo instanced VR.
// No textures, no external data.

#ifndef FRACTAL_COMMON_INCLUDED
#define FRACTAL_COMMON_INCLUDED

#include "UnityCG.cginc"

// Global quality from Udon (VRCShader.SetGlobalFloat). Name must start with _Udon.
// 0 (never set) means "use material values" = full quality.
uniform float _UdonFractalQuality;

float FractalQuality()
{
    return (_UdonFractalQuality <= 0.0) ? 1.0 : saturate(_UdonFractalQuality);
}

// Cosine palette (Inigo Quilez). Dark psychedelic defaults live in the materials.
float3 CosPalette(float t, float3 a, float3 b, float3 c, float3 d)
{
    return a + b * cos(6.2831853 * (c * t + d));
}

float Hash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

// Dark psychedelic sky: deep gradient, slow spiral bands, twinkling stars.
float3 PsySky(float3 rd, float3 skyTop, float3 skyBottom, float3 pa, float3 pb, float3 pc, float3 pd, float time)
{
    float h = rd.y * 0.5 + 0.5;
    float3 col = lerp(skyBottom, skyTop, smoothstep(0.0, 1.0, h));

    float ang = atan2(rd.z, rd.x);
    float band = sin(ang * 6.0 + h * 14.0 - time * 0.15) * sin(h * 26.0 + ang * 2.0 + time * 0.07);
    band = pow(saturate(band), 6.0);
    col += CosPalette(h * 0.7 + ang * 0.0796 + time * 0.015, pa, pb, pc, pd) * band * 0.18;

    float3 cell = floor(rd * 220.0);
    float n = Hash13(cell);
    float star = step(0.9965, n) * (0.55 + 0.45 * sin(time * 2.3 + n * 91.0));
    col += star * CosPalette(n, pa, pb, pc, pd) * 0.9;
    return col;
}

// Converts a clip-space position to the value for SV_Depth on every graphics API.
float ClipToDepth(float4 clipPos)
{
    float d = clipPos.z / clipPos.w;
    #if !defined(UNITY_REVERSED_Z) && (defined(SHADER_API_GLES3) || defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES))
        d = d * 0.5 + 0.5;
    #endif
    return d;
}

// Depth value of the far plane on this API.
float FarDepth()
{
    #if defined(UNITY_REVERSED_Z)
        return 0.0;
    #else
        return 1.0;
    #endif
}

#endif // FRACTAL_COMMON_INCLUDED
