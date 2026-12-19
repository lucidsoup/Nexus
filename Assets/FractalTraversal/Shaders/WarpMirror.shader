// WarpMirror.shader
// Funhouse mirror for VRChat's VRC Mirror Reflection. Same inputs as the
// SDK's FX/MirrorReflection (_ReflectionTex0/1, one per eye), but the
// reflection is warped in the mirror's own UV space, so the warp sticks to
// the glass: tall and thin, short and wide, bulging lens, ripples, swirl,
// kaleidoscope halves, colour-split echoes, hue drift. You still see
// yourself, moving with you, just strange.
// MirrorWarp.cs picks the modes: global _UdonMirrorWarp
//   x = mode A, y = mode B, z = blend A -> B, w = random seed.
// Stencil properties let the portal system mask it.

Shader "FractalWorld/WarpMirror"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Strength ("Warp strength", Range(0, 2)) = 1
        [HideInInspector] _ReflectionTex0 ("", 2D) = "white" {}
        [HideInInspector] _ReflectionTex1 ("", 2D) = "white" {}
        _StencilRef ("Stencil ref", Int) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil compare", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "UnityInstancing.cginc"

            sampler2D _ReflectionTex0;
            sampler2D _ReflectionTex1;
            float4 _Tint;
            float _Strength;
            float4 _UdonMirrorWarp;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 refl : TEXCOORD1;
                float4 pos : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.refl = ComputeNonStereoScreenPos(o.pos);
                return o;
            }

            // One warp mode. Returns the warped mirror UV; fx.x = colour split,
            // fx.y = hue turn (radians).
            float2 Warp(float2 uv, int mode, float seed, float t, out float2 fx)
            {
                fx = 0;
                float2 c = float2(0.5, 0.5);
                float2 d = uv - c;
                float r2 = dot(d, d);
                float wob = sin(t * 0.7 + seed);
                if (mode == 1)      // tall and thin
                    return c + d * float2(1.55 + 0.15 * wob, 0.78);
                if (mode == 2)      // short and wide
                    return c + d * float2(0.62, 1.3 + 0.1 * wob);
                if (mode == 3)      // bulging lens that wanders over your face
                {
                    float2 lc = c + 0.18 * float2(sin(t * 0.4 + seed), cos(t * 0.31 + seed * 2.0));
                    float2 ld = uv - lc;
                    return lc + ld * (1.0 - 0.55 * exp(-dot(ld, ld) / 0.03));
                }
                if (mode == 4)      // ripples
                    return uv + float2(0.025 * sin(uv.y * 28.0 + t * 3.0 + seed), 0.012 * sin(uv.x * 22.0 + t * 2.2));
                if (mode == 5)      // swirl
                {
                    float a = 2.6 * exp(-r2 / 0.09) * sin(t * 0.5 + seed);
                    float s = sin(a), co = cos(a);
                    return c + float2(d.x * co - d.y * s, d.x * s + d.y * co);
                }
                if (mode == 6)      // kaleidoscope: one half, twice
                {
                    float side = frac(seed) > 0.5 ? 1.0 : -1.0; // which half gets copied
                    return float2(0.5 + side * abs(d.x), uv.y);
                }
                if (mode == 7)      // colour-split ghost echoes, slight sway
                {
                    fx.x = 0.012 + 0.01 * sin(t * 1.3 + seed);
                    return uv + float2(0.01 * sin(t * 0.9 + uv.y * 6.0), 0);
                }
                if (mode == 8)      // hue drift and a gentle melt
                {
                    fx.y = t * 0.8 + seed;
                    return uv + float2(0, 0.03 * sin(uv.x * 9.0 + t) * smoothstep(0.3, 0.0, uv.y));
                }
                return uv;          // 0: plain reflection
            }

            float3 HueTurn(float3 col, float a)
            {
                const float3 k = float3(0.57735, 0.57735, 0.57735);
                float ca = cos(a);
                return col * ca + cross(k, col) * sin(a) + k * dot(k, col) * (1.0 - ca);
            }

            float3 Sample(float2 s)
            {
                s = saturate(s);
                return unity_StereoEyeIndex == 0 ? tex2D(_ReflectionTex0, s).rgb : tex2D(_ReflectionTex1, s).rgb;
            }

            half4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y;
                float2 s = i.refl.xy / i.refl.w;

                float2 fxA, fxB;
                float2 wA = Warp(i.uv, (int)round(_UdonMirrorWarp.x), _UdonMirrorWarp.w, t, fxA);
                float2 wB = Warp(i.uv, (int)round(_UdonMirrorWarp.y), _UdonMirrorWarp.w, t, fxB);
                float k = saturate(_UdonMirrorWarp.z);
                float2 du = (lerp(wA, wB, k) - i.uv) * _Strength;
                float2 fx = lerp(fxA, fxB, k) * _Strength;

                // Turn the UV offset into a screen offset with this pixel's
                // derivatives (screen = S * inverse(U) * uv), so the warp
                // follows the glass.
                float2 dsx = ddx(s), dsy = ddy(s);
                float2 dux = ddx(i.uv), duy = ddy(i.uv);
                float det = dux.x * duy.y - dux.y * duy.x;
                float2 ds = 0;
                if (abs(det) > 1e-12)
                {
                    float2 dp = float2(duy.y * du.x - duy.x * du.y, -dux.y * du.x + dux.x * du.y) / det;
                    ds = dsx * dp.x + dsy * dp.y;
                }
                // The split offset is along the mirror's U direction.
                float2 dsSplit = 0;
                if (abs(det) > 1e-12)
                {
                    float2 dp = float2(duy.y * fx.x, -dux.y * fx.x) / det;
                    dsSplit = dsx * dp.x + dsy * dp.y;
                }

                float2 p = s + ds;
                float3 col;
                if (fx.x != 0)
                    col = float3(Sample(p + dsSplit).r, Sample(p).g, Sample(p - dsSplit).b);
                else
                    col = Sample(p);
                if (fx.y != 0) col = max(0, HueTurn(col, fx.y));
                return half4(col * _Tint.rgb, 1);
            }
            ENDCG
        }
    }
}
