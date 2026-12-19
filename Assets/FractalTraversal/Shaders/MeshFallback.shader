// MeshFallback.shader
// Cheap shader for the pre-built fractal meshes (Quest / Android mode).
// UV.x = orbit trap (palette index), UV.y = ambient occlusion.

Shader "FractalWorld/MeshFallback"
{
    Properties
    {
        _PalA ("Palette A", Color) = (0.22, 0.08, 0.32, 1)
        _PalB ("Palette B", Color) = (0.38, 0.30, 0.42, 1)
        _PalC ("Palette C", Color) = (1, 1, 1, 1)
        _PalD ("Palette D", Color) = (0.00, 0.33, 0.67, 1)
        _PaletteScale ("Palette scale", Float) = 1.2
        _PaletteSpeed ("Palette drift speed", Float) = 0.02
        _GlowColor ("Rim colour", Color) = (1, 0.1, 0.8, 1)
        _FogColor ("Fog colour", Color) = (0.02, 0.0, 0.05, 1)
        _FogDensity ("Fog density (per metre)", Range(0, 0.2)) = 0.006
        _AudioGain ("AudioLink gain", Range(0, 4)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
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

            float4 _PalA, _PalB, _PalC, _PalD, _GlowColor, _FogColor;
            float _PaletteScale, _PaletteSpeed, _FogDensity, _AudioGain;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 col : TEXCOORD0;
                float fog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 bands = FractalBands(_AudioGain);
                float3 wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 n = UnityObjectToWorldNormal(v.normal);
                float3 V = normalize(_WorldSpaceCameraPos - wpos);
                float diff = 0.3 + 0.7 * saturate(dot(n, normalize(float3(0.4, 0.8, 0.3))));
                float fres = pow(1.0 - saturate(abs(dot(n, V))), 3.0);
                float t = v.uv.x * _PaletteScale + _Time.y * _PaletteSpeed + _UdonFractalHue + bands.z * 0.25;
                float3 base = CosPalette(t, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb);
                o.col = base * diff * (0.35 + 0.65 * v.uv.y) + _GlowColor.rgb * fres * (0.4 + bands.x);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.fog = saturate(1.0 - exp(-distance(wpos, _WorldSpaceCameraPos) * _FogDensity));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return fixed4(lerp(i.col, _FogColor.rgb, i.fog), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
