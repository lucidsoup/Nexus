// PortalMask.shader
// Doorway mask for the non-Euclidean portal system.
// Pass 1 marks the visible doorway pixels with the stencil ref of the space
// behind the door. Pass 2 resets depth to the far plane inside those pixels,
// so the hidden space can draw there. Draws no colour.
// Render order (set by NexusSpaceManager):
//   current space 2000  ->  masks 2050  ->  masked (neighbour) spaces 2100.

Shader "FractalWorld/PortalMask"
{
    Properties
    {
        _StencilRef ("Stencil ref of the space behind the door", Int) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Geometry+50" "RenderType"="Opaque" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull [_Cull]
        ColorMask 0

        CGINCLUDE
        #include "FractalCommon.cginc"
        struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
        v2f vert(appdata v)
        {
            v2f o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(v2f, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.pos = UnityObjectToClipPos(v.vertex);
            return o;
        }
        ENDCG

        Pass
        {
            ZWrite Off
            ZTest LEqual
            Stencil { Ref [_StencilRef] Comp Always Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragMark
            fixed4 fragMark(v2f i) : SV_Target { return 0; }
            ENDCG
        }

        Pass
        {
            ZWrite On
            ZTest Always
            Stencil { Ref [_StencilRef] Comp Equal Pass Keep }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragClear
            struct FragDepthOut { fixed4 color : SV_Target; float depth : SV_Depth; };
            FragDepthOut fragClear(v2f i)
            {
                FragDepthOut o;
                o.color = 0;
                o.depth = FarDepth();
                return o;
            }
            ENDCG
        }
    }
    Fallback Off
}
