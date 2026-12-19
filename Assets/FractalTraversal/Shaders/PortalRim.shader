// PortalRim.shader
// Transparent additive animated energy rim for non-Euclidean stencil doorways.
// Leaves the center completely clear so the stencil space behind the doorway
// renders crisply, while framing the threshold with living AudioLink energy.

Shader "FractalWorld/PortalRim"
{
    Properties
    {
        _ColorA ("Primary Rim Color", Color) = (0.35, 0.85, 1.0, 1)
        _ColorB ("Secondary Rim Color", Color) = (1.0, 0.25, 0.85, 1)
        _RimWidth ("Rim Width", Range(0.02, 0.3)) = 0.11
        _Speed ("Flow Speed", Range(0.2, 6)) = 1.8
        _Intensity ("Glow Intensity", Range(0.2, 4)) = 1.45
        _AudioGain ("AudioLink Gain", Range(0, 4)) = 1.2
        _Phase ("Phase Offset", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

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
            float _RimWidth;
            float _Speed;
            float _Intensity;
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

                // Distance from the nearest edge of the doorway opening
                float2 d2 = min(i.uv, 1.0 - i.uv);
                float edge = min(d2.x, d2.y);

                // Keep the center 100% clear for the non-Euclidean view
                float w = _RimWidth * (1.0 + bands.x * 0.35);
                if (edge > w * 1.45) discard;

                // Coordinate running around the doorway perimeter
                float2 p = i.uv * 2.0 - 1.0;
                float ang = atan2(p.y, p.x);

                // Travelling plasma tendrils & shimmer waves along the inner rim
                float wave1 = sin(ang * 8.0 - t * 2.6 + edge * 28.0);
                float wave2 = sin(ang * 14.0 + t * 3.4 - edge * 20.0);
                float wisp = 0.55 + 0.45 * (wave1 * 0.6 + wave2 * 0.4);

                // Sharp hot edge + softer wispy inner aura
                float hotEdge = exp(-edge / max(w * 0.22, 0.004));
                float softAura = smoothstep(w * (0.95 + 0.35 * wisp), 0.0, edge);

                // Corner flare accents
                float corner = exp(-length(d2) * 9.0);

                // Travelling chase pulse circling the doorway
                float chase = pow(0.5 + 0.5 * sin(ang * 2.0 - t * 2.2), 6.0);

                float mixT = 0.5 + 0.5 * sin(ang * 2.0 + t * 0.8 + _UdonFractalHue * 6.2831853);
                float3 col = lerp(_ColorA.rgb, _ColorB.rgb, mixT);
                col = lerp(col, float3(1.0, 1.0, 1.0), hotEdge * 0.45 + chase * 0.35);

                float boost = _Intensity * (1.0 + max(0.0, _UdonFractalGlow) * 0.35 + bands.x * 0.9 + bands.z * 0.45);
                float alpha = saturate((hotEdge * 0.95 + softAura * wisp * 0.45 + corner * 0.55) * (0.7 + 0.5 * chase));

                return fixed4(col * boost, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
