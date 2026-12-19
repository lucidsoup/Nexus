// LiveScreen.shader
// Projection surface for live video.
// _MainTex: any texture or RenderTexture. In VRChat: the output texture of a
// VRChat video player (live stream). In the standalone rig: the texture of a
// Spout or NDI receiver.
// When no video is present, a generative Julia-set field shows.
// Kaleidoscope, feedback-style warp and AudioLink reaction are built in.

Shader "FractalWorld/LiveScreen"
{
    Properties
    {
        _MainTex ("Live video (RenderTexture)", 2D) = "black" {}
        _VideoGain ("Video brightness", Range(0, 3)) = 1
        _Generative ("Generative layer amount", Range(0, 1)) = 1
        _Segments ("Kaleidoscope segments (0 = off)", Range(0, 16)) = 0
        _Warp ("Warp amount", Range(0, 1)) = 0.15
        _PalA ("Palette A", Color) = (0.22, 0.08, 0.32, 1)
        _PalB ("Palette B", Color) = (0.38, 0.30, 0.42, 1)
        _PalC ("Palette C", Color) = (1, 1, 1, 1)
        _PalD ("Palette D", Color) = (0.00, 0.33, 0.67, 1)
        _EdgeFade ("Edge fade", Range(0, 0.5)) = 0.04
        _AudioGain ("AudioLink gain", Range(0, 4)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _StencilRef ("Stencil ref", Int) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil compare", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull [_Cull]
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "FractalCommon.cginc"
            #include "FractalLive.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST, _MainTex_TexelSize;
            float4 _PalA, _PalB, _PalC, _PalD;
            float _VideoGain, _Generative, _Segments, _Warp, _EdgeFade, _AudioGain;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            float2 Kaleido(float2 p, float seg)
            {
                if (seg < 1.0) return p;
                float r = length(p);
                float a = atan2(p.y, p.x);
                float w = 6.2831853 / seg;
                a = abs(a - w * floor(a / w) - w * 0.5);
                return float2(cos(a), sin(a)) * r;
            }

            float3 Julia(float2 p, float4 bands, float t)
            {
                float2 c = float2(-0.745, 0.186) + 0.03 * float2(sin(t * 0.13), cos(t * 0.11)) + bands.x * 0.02;
                float2 z = p * 1.6;
                float m = 0.0;
                float trap = 10.0;
                [loop]
                for (int i = 0; i < 48; i++)
                {
                    z = float2(z.x * z.x - z.y * z.y, 2.0 * z.x * z.y) + c;
                    trap = min(trap, abs(z.x * z.y));
                    if (dot(z, z) > 16.0) break;
                    m += 1.0;
                }
                float v = m / 48.0;
                float3 col = CosPalette(v * 2.0 + trap + t * 0.03 + _UdonFractalHue + bands.z * 0.3, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb);
                return col * (0.15 + 0.85 * v) * (0.6 + bands.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y;
                float4 bands = FractalBands(_AudioGain);
                float2 p = i.uv * 2.0 - 1.0;
                p = Kaleido(p, _Segments);
                float warp = _Warp + _UdonFractalFeedback;
                p += warp * 0.08 * float2(sin(p.y * 6.0 + t), cos(p.x * 6.0 - t * 0.7)) * (1.0 + bands.x * 2.0);
                float2 uv = p * 0.5 + 0.5;

                float3 video = tex2D(_MainTex, uv).rgb * _VideoGain * (1.0 + bands.x * 0.5);
                float hasVideo = (_MainTex_TexelSize.z > 8.0) ? 1.0 : 0.0;
                float3 gen = Julia(p, bands, t) * _Generative;
                float3 col = video * hasVideo + gen * (1.0 - 0.6 * hasVideo * saturate(dot(video, 0.333)));

                float2 e = smoothstep(0.0, _EdgeFade + 1e-4, i.uv) * smoothstep(0.0, _EdgeFade + 1e-4, 1.0 - i.uv);
                col *= e.x * e.y;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
