// PsySurface.shader
// Cheap dark psychedelic surface for floors, walls and frames.
// World-space grid lines with a travelling palette wave. Reacts to AudioLink.
// Optional "cyber" patches: here and there, at random, a patch of the
// surface flickers into glowing circuit traces with flowing pulses and
// scanlines, holds for a few seconds, then fades back (_Cyber > 0).
// Stencil properties let the portal system mask it. Quest safe.

Shader "FractalWorld/PsySurface"
{
    Properties
    {
        _BaseColor ("Base colour", Color) = (0.025, 0.008, 0.045, 1)
        _GridScale ("Grid lines per metre", Float) = 1
        _LineWidth ("Line width (pixels)", Range(0.5, 4)) = 1.2
        _LineGlow ("Line glow", Range(0, 4)) = 1.4
        _PalA ("Palette A", Color) = (0.22, 0.08, 0.32, 1)
        _PalB ("Palette B", Color) = (0.38, 0.30, 0.42, 1)
        _PalC ("Palette C", Color) = (1, 1, 1, 1)
        _PalD ("Palette D", Color) = (0.00, 0.33, 0.67, 1)
        _PulseDir ("Pulse direction (xyz) and frequency (w, waves per metre)", Vector) = (0, 1, 0, 0.25)
        _PulseSpeed ("Pulse speed", Float) = 0.15
        _FogColor ("Fog colour", Color) = (0.02, 0.0, 0.05, 1)
        _FogDensity ("Fog density (per metre)", Range(0, 0.3)) = 0.02
        _AudioGain ("AudioLink gain", Range(0, 4)) = 1
        _Cyber ("Cyber patches (sporadic)", Range(0, 1)) = 0
        _CyberScale ("Cyber patch size (metres)", Float) = 2.5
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

            float4 _BaseColor, _PalA, _PalB, _PalC, _PalD, _PulseDir, _FogColor;
            float _GridScale, _LineWidth, _LineGlow, _PulseSpeed, _FogDensity, _AudioGain, _Cyber, _CyberScale;

            // Sporadic cyber-psychedelic patches. wuv: world-space face UV (metres).
            float3 CyberPatch(float3 col, float2 wuv, float3 n, float audio)
            {
                float2 pu = wuv / max(_CyberScale, 0.1);
                float2 cid = floor(pu);
                float h = Hash13(float3(cid, dot(n, float3(1.0, 7.0, 13.0))));
                // Each patch has its own slow clock; it is "on" ~15% of the time.
                float phase = _Time.y * (0.05 + 0.12 * h) + h * 37.0;
                float wave = 0.5 + 0.5 * sin(phase * 6.2831853);
                float on = smoothstep(0.8, 0.9, wave);
                // Glitchy flicker while switching.
                float flick = step(0.5, frac(sin(floor(_Time.y * 24.0) * 12.9898 + h * 78.233) * 43758.5453));
                on *= lerp(flick, 1.0, smoothstep(0.86, 0.9, wave));
                if (on <= 0.001) return col;
                float2 f = frac(pu);
                float edge = smoothstep(0.0, 0.06, f.x) * smoothstep(0.0, 0.06, 1.0 - f.x) * smoothstep(0.0, 0.06, f.y) * smoothstep(0.0, 0.06, 1.0 - f.y);

                // Circuit traces on a fine grid, with light pulses flowing along them.
                float2 cu = pu * 7.0;
                float2 ci = floor(cu);
                float2 cf = frac(cu);
                float r = Hash13(float3(ci, h * 9.0));
                float horiz = step(r, 0.5);
                float trace = 1.0 - smoothstep(0.03, 0.07, lerp(abs(cf.x - 0.5), abs(cf.y - 0.5), horiz));
                trace *= step(0.25, frac(r * 13.0));
                float node = (1.0 - smoothstep(0.08, 0.14, length(cf - 0.5))) * step(0.7, frac(r * 7.0));
                float along = lerp(cu.y, cu.x, horiz);
                float flow = pow(frac(along * 0.2 - _Time.y * (0.6 + r) + r), 10.0);
                float scan = 0.5 + 0.5 * sin(pu.y * 90.0 + _Time.y * 14.0);
                float hexish = abs(sin(pu.x * 20.0 + _Time.y) * sin(pu.y * 23.0 - _Time.y * 0.7));

                float3 c1 = CosPalette(h + _Time.y * 0.12 + pu.x * 0.15, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb + float3(0.15, 0.35, 0.55));
                float3 c2 = CosPalette(h * 3.0 - _Time.y * 0.2 + pu.y * 0.2, float3(0.5, 0.5, 0.5), float3(0.5, 0.5, 0.5), float3(1.0, 1.0, 1.0), float3(0.0, 0.33, 0.67));
                float3 cyb = c1 * trace * (0.5 + 2.0 * flow) + c2 * node * 1.8 + c2 * hexish * 0.08 + scan * 0.04;
                cyb *= 1.0 + audio * 1.5;
                return lerp(col, col * 0.25 + cyb * 1.6, on * edge * _Cyber);
            }

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 wnrm : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wnrm = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float GridLine(float2 uv)
            {
                float2 w = fwidth(uv) * _LineWidth;
                float2 g = abs(frac(uv - 0.5) - 0.5) / max(w, 1e-5);
                return 1.0 - saturate(min(g.x, g.y));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.wnrm);
                float3 an = abs(n);
                float2 wuv = (an.y > an.x && an.y > an.z) ? i.wpos.xz : ((an.x > an.z) ? i.wpos.zy : i.wpos.xy);
                float2 uv = wuv * _GridScale;
                float lines = GridLine(uv);
                float lines2 = GridLine(uv * 0.25) * 0.6;
                float4 bands = FractalBands(_AudioGain);

                float wave = dot(i.wpos, _PulseDir.xyz) * _PulseDir.w - _Time.y * _PulseSpeed;
                float3 pal = CosPalette(wave + _UdonFractalHue + bands.z * 0.2, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb);
                float pulse = pow(0.5 + 0.5 * sin(wave * 6.2831853), 4.0);

                float3 L = normalize(float3(0.4, 0.8, 0.3));
                float diff = 0.35 + 0.65 * saturate(dot(n, L));
                float3 col = _BaseColor.rgb * diff;
                col += pal * max(lines, lines2) * _LineGlow * (0.35 + 0.65 * pulse + bands.x * 1.2);
                if (_Cyber > 0.0) col = CyberPatch(col, wuv, n, bands.x);

                float dist = distance(i.wpos, _WorldSpaceCameraPos);
                col = lerp(col, _FogColor.rgb, saturate(1.0 - exp(-dist * _FogDensity)));
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
