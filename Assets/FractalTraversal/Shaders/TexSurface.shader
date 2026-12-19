// TexSurface.shader
// Lightweight textured surface with subtle directional shading, optional emission tint,
// UV tiling, and NexusSpaceManager stencil masking. Used for SciFi / CyberPop packs.

Shader "FractalWorld/TexSurface"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Emission ("Emission", Color) = (0.08, 0.08, 0.12, 1)
        _Tile ("UV Tiling (xy)", Vector) = (1, 1, 0, 0)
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
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 nrm : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _Emission;
            float4 _Tile;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * _Tile.xy + _Tile.zw;
                o.nrm = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv) * _Color;
                float3 n = normalize(i.nrm);
                float hemi = 0.55 + 0.45 * saturate(n.y * 0.5 + 0.5);
                float3 lightDir = normalize(float3(0.4, 0.85, 0.35));
                float diff = 0.72 + 0.28 * saturate(dot(n, lightDir));
                float3 col = tex.rgb * hemi * diff + _Emission.rgb * tex.rgb;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
