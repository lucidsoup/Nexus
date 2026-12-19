// LabLiquid.shader
// Transparent glowing liquid / flame shader for Chemistry Lab flasks, precipitates,
// and Bunsen burner flames. Responds to _Color and _Cloud (LabFlask.cs / LabBurner.cs)
// and supports NexusSpaceManager stencil masking. Quest safe.

Shader "FractalWorld/LabLiquid"
{
    Properties
    {
        _Color ("Color", Color) = (0.25, 0.45, 1.0, 0.75)
        _Cloud ("Cloudiness", Range(0, 1)) = 0
        _Glow ("Emission Glow", Range(0, 3)) = 0.65
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _StencilRef ("Stencil ref", Int) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil compare", Float) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull [_Cull]
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass Keep }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 nrm : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float _Cloud;
            float _Glow;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.nrm = UnityObjectToWorldNormal(v.normal);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos - wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float ndv = saturate(abs(dot(normalize(i.nrm), normalize(i.viewDir))));
                float fresnel = pow(1.0 - ndv, 2.2);
                float3 baseCol = lerp(_Color.rgb, lerp(_Color.rgb, float3(0.95, 0.96, 0.98), 0.55), saturate(_Cloud));
                float3 col = baseCol * (0.75 + _Glow * (0.45 + 0.55 * fresnel));
                float alpha = saturate(_Color.a + _Cloud * 0.35 + fresnel * 0.25);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
