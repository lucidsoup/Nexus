// PsySky.shader
// Dark psychedelic sky for an inverted sphere (sky dome). Cull Front.
// Use one dome per space so each space has its own sky. Quest safe.

Shader "FractalWorld/PsySky"
{
    Properties
    {
        _SkyTop ("Sky top", Color) = (0.05, 0.0, 0.09, 1)
        _SkyBottom ("Sky bottom", Color) = (0.0, 0.0, 0.01, 1)
        _PalA ("Palette A", Color) = (0.22, 0.08, 0.32, 1)
        _PalB ("Palette B", Color) = (0.38, 0.30, 0.42, 1)
        _PalC ("Palette C", Color) = (1, 1, 1, 1)
        _PalD ("Palette D", Color) = (0.00, 0.33, 0.67, 1)
        _AudioGain ("AudioLink gain", Range(0, 4)) = 0.5
        _StencilRef ("Stencil ref", Int) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil compare", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Front
        ZWrite On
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

            float4 _SkyTop, _SkyBottom, _PalA, _PalB, _PalC, _PalD;
            float _AudioGain;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 rd = normalize(i.wpos - _WorldSpaceCameraPos);
                float4 bands = FractalBands(_AudioGain);
                float3 col = PsySky(rd, _SkyTop.rgb * (1.0 + bands.x), _SkyBottom.rgb, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb, _Time.y + _UdonFractalHue * 20.0);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
