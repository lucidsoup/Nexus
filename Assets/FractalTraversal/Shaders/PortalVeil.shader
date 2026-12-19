// PortalVeil.shader
// Animated swirling dimensional vortex curtain for Gallery Floor 2 portals,
// dimension return gates, and WarpFrames. AudioLink + DJ FX reactive.
// Supports NexusSpaceManager stencil masking and single-pass stereo VR.

Shader "FractalWorld/PortalVeil"
{
    Properties
    {
        _ColorA ("Primary Color", Color) = (0.18, 0.92, 0.88, 1)
        _ColorB ("Secondary Color", Color) = (0.72, 0.22, 1.0, 1)
        _CoreColor ("Core Dark Color", Color) = (0.02, 0.01, 0.06, 1)
        _Speed ("Animation Speed", Range(0.1, 4)) = 1.0
        _Swirl ("Swirl Twist", Range(0.5, 8)) = 3.2
        _EdgeGlow ("Edge Glow", Range(0, 4)) = 1.8
        _AudioGain ("AudioLink Gain", Range(0, 4)) = 1.3
        _Phase ("Phase Offset", Float) = 0.0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        _StencilRef ("Stencil ref", Int) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil compare", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull [_Cull]
        ZWrite On
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "FractalCommon.cginc"
            #include "FractalLive.cginc"

            fixed4 _ColorA;
            fixed4 _ColorB;
            fixed4 _CoreColor;
            float _Speed;
            float _Swirl;
            float _EdgeGlow;
            float _AudioGain;
            float _Phase;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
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
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float4 bands = FractalBands(_AudioGain);
                float t = _Time.y * _Speed + _Phase;
                float2 p = i.uv * 2.0 - 1.0;

                // Polar coordinates for swirling dimensional vortex
                float r = length(p);
                float ang = atan2(p.y, p.x);

                // Multi-arm spiral filaments twisting inward
                float twist = _Swirl + _UdonFractalTwist * 0.4 + bands.x * 1.4;
                float s1 = sin(ang * 5.0 + r * twist * 2.6 - t * 2.4);
                float s2 = sin(ang * 3.0 - r * twist * 1.9 + t * 1.7 + sin(r * 6.0 - t));
                float spiral = pow(saturate(0.5 + 0.5 * (s1 * 0.65 + s2 * 0.35)), 2.6);

                // Expanding concentric energy ripples
                float ripple = sin(r * 16.0 - t * 4.2 + s2 * 1.1) * 0.5 + 0.5;
                ripple = pow(ripple, 3.0) * smoothstep(1.35, 0.1, r);

                // Swirling dark portal eye at the center
                float eye = smoothstep(0.05, 0.42, r);
                float coreRing = exp(-pow((r - (0.28 + 0.05 * sin(t * 2.1 + bands.x * 2.0))) * 7.5, 2.0));

                // Electric energy border hugging the doorway frame edges
                float2 e = min(i.uv, 1.0 - i.uv);
                float borderDist = min(e.x, e.y);
                float border = exp(-borderDist * 14.0);
                float perimeter = (i.uv.x + i.uv.y) * 2.0;
                float spark = 0.65 + 0.35 * sin(perimeter * 18.0 - t * 5.5 + bands.z * 3.0);

                // Hue-shifted palette blend
                float hueShift = 0.5 + 0.5 * sin(r * 2.5 - t * 0.9 + _UdonFractalHue * 6.2831853);
                float3 energyCol = lerp(_ColorA.rgb, _ColorB.rgb, hueShift);
                float3 accentCol = CosPalette(
                    r * 0.45 - t * 0.14 + _UdonFractalHue,
                    float3(0.5, 0.5, 0.5),
                    float3(0.5, 0.5, 0.5),
                    float3(1.0, 1.0, 1.0),
                    float3(0.0, 0.33, 0.67)
                );
                energyCol = lerp(energyCol, accentCol, 0.25 + bands.y * 0.2);

                float glowBoost = 1.0 + max(0.0, _UdonFractalGlow) * 0.45 + bands.x * 0.85;
                float3 col = _CoreColor.rgb * (0.4 + 0.6 * eye);
                col += energyCol * spiral * (0.55 + 0.65 * eye) * glowBoost;
                col += _ColorA.rgb * ripple * (0.45 + bands.y * 0.9);
                col += lerp(_ColorB.rgb, float3(1.0, 1.0, 1.0), 0.35) * coreRing * (0.85 + bands.x * 1.1);
                col += lerp(_ColorA.rgb, float3(1.0, 1.0, 1.0), 0.3) * border * spark * _EdgeGlow * (0.85 + bands.z * 0.8);

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
