// FractalVolumeCore.cginc
// Vertex and fragment code for FractalVolume.shader.
// Define FRACTAL_CONSERVATIVE_DEPTH before you include this file to use
// SV_DepthGreaterEqual (Direct3D 11 with reversed Z only).

#ifndef FRACTAL_VOLUME_CORE_INCLUDED
#define FRACTAL_VOLUME_CORE_INCLUDED
#include "FractalCommon.cginc"
#include "FractalDE.cginc"
#include "FractalLive.cginc"

float _Power, _BoxScale, _Morph, _MorphSpeed, _Iterations, _FractalZoom, _BoundRadius, _Spin;
float4 _FractalCenter;
float _Chamber, _ChamberWander, _ChamberWanderAxis, _ChamberSpeed;
float4 _ChamberCore;
float _Fold, _FoldSpeed, _Breathe, _Roots, _RootSpace, _RootBlend;
// Root anchors, set by FractalRoots (Udon). xyz = world top point, w = radius (0 = off).
float _UdonRootSpace;
float4 _UdonRoot0, _UdonRoot1, _UdonRoot2, _UdonRoot3, _UdonRoot4, _UdonRoot5, _UdonRoot6, _UdonRoot7;
float4 _UdonRoot8, _UdonRoot9, _UdonRoot10, _UdonRoot11, _UdonRoot12, _UdonRoot13, _UdonRoot14, _UdonRoot15;
float _MaxSteps, _DetailScale, _StateQuality;
float4 _PalA, _PalB, _PalC, _PalD, _GlowColor, _LightDir, _SkyTop, _SkyBottom, _FogColor;
float _PaletteScale, _PaletteSpeed, _GlowStrength, _Background, _FogDensity, _AudioGain;

struct appdata
{
    float4 vertex : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f
{
    float4 pos : SV_POSITION;
    float3 objPos : TEXCOORD0;
    float3 objCam : TEXCOORD1;
    float objScale : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

v2f vert(appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = UnityObjectToClipPos(v.vertex);
    o.objPos = v.vertex.xyz;
    o.objCam = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1.0)).xyz;
    o.objScale = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x));
    return o;
}

// Live state, computed once per pixel.
static float g_power;
static float g_boxScale;
static int g_iters;
static float g_twist;

float2 MapFractal(float3 p)
{
    if (abs(g_twist) > 1e-4)
    {
        float a = p.y * g_twist;
        float s = sin(a), c = cos(a);
        p.xz = float2(c * p.x - s * p.z, s * p.x + c * p.z);
    }
    #if defined(_FRACTAL_MANDELBOX)
        return DE_Mandelbox(p, g_boxScale, g_iters);
    #elif defined(_FRACTAL_MENGER)
        return DE_Menger(p, g_iters);
    #else
        return DE_Mandelbulb(p, g_power, g_iters);
    #endif
}

// Chamber mode: sphere inversion (radius 1) around g_core, a point inside
// the fractal's solid. The fractal's surface then wraps all the way around
// the viewer, like a cavern. Inside the ball of radius g_rho nothing can be
// hit (it maps to space outside the bounding sphere), so it is skipped.
static float3 g_core;
static float g_rho;
static float g_r2;        // inversion radius squared (breathes)
static float2 g_foldN;    // fold line direction (turns slowly)
static bool g_roots;
static float g_zoom, g_ang, g_mToU;

float SMin(float a, float b, float k)
{
    float h = saturate(0.5 + 0.5 * (b - a) / k);
    return lerp(b, a, h) - k * h * (1.0 - h);
}

// One root: a sphere cap at the anchor, flaring wider as it goes down.
float RootOne(float3 wp, float4 a)
{
    if (a.w <= 0.0) return 1e9;
    float3 q = wp - a.xyz;
    if (q.y > 0.0) return length(q) - a.w;
    return (length(q.xz) - (a.w - q.y * 0.12)) * 0.99;
}

// Distance in metres from a world point to the nearest root.
float RootDist(float3 wp)
{
    float d = RootOne(wp, _UdonRoot0);
    d = min(d, RootOne(wp, _UdonRoot1));  d = min(d, RootOne(wp, _UdonRoot2));
    d = min(d, RootOne(wp, _UdonRoot3));  d = min(d, RootOne(wp, _UdonRoot4));
    d = min(d, RootOne(wp, _UdonRoot5));  d = min(d, RootOne(wp, _UdonRoot6));
    d = min(d, RootOne(wp, _UdonRoot7));  d = min(d, RootOne(wp, _UdonRoot8));
    d = min(d, RootOne(wp, _UdonRoot9));  d = min(d, RootOne(wp, _UdonRoot10));
    d = min(d, RootOne(wp, _UdonRoot11)); d = min(d, RootOne(wp, _UdonRoot12));
    d = min(d, RootOne(wp, _UdonRoot13)); d = min(d, RootOne(wp, _UdonRoot14));
    d = min(d, RootOne(wp, _UdonRoot15));
    return d;
}

float2 MapScene(float3 u)
{
    if (_Chamber < 0.5) return MapFractal(u);

    // Fold: a point and its half-turn twin (around the vertical axis through
    // the centre) see the same walls, so the room folds onto itself.
    float3 uf = u;
    if (_Fold > 0.5 && dot(uf.xz, g_foldN) < 0.0) uf.xz = -uf.xz;

    float uu = max(dot(uf, uf), 1e-8);
    float ru = sqrt(uu);
    float2 r;
    if (ru < g_rho * 0.98)
    {
        r = float2(g_rho - ru, 0.0);
    }
    else
    {
        r = MapFractal(g_core + uf * (g_r2 / uu));
        r.x *= uu / g_r2; // inversion scales distances by |u|^2 / R^2
    }

    if (g_roots)
    {
        // Back to world metres (roots live in the real, unfolded room).
        float3 v = u / g_zoom;
        float sa = sin(-g_ang), ca = cos(-g_ang);
        float3 obj = float3(ca * v.x - sa * v.z, v.y, sa * v.x + ca * v.z) + _FractalCenter.xyz;
        float3 wp = mul(unity_ObjectToWorld, float4(obj, 1.0)).xyz;
        float dr = RootDist(wp) * g_mToU;
        r.x = SMin(r.x, dr, _RootBlend * g_mToU);
    }
    return r;
}

float3 FractalNormal(float3 p, float e)
{
    const float2 k = float2(1.0, -1.0);
    return normalize(k.xyy * MapScene(p + k.xyy * e).x +
                     k.yyx * MapScene(p + k.yyx * e).x +
                     k.yxy * MapScene(p + k.yxy * e).x +
                     k.xxx * MapScene(p + k.xxx * e).x);
}

float2 BoxHit(float3 ro, float3 rd, float h)
{
    float3 sgn = step(0.0, rd) * 2.0 - 1.0;
    float3 inv = 1.0 / (max(abs(rd), 1e-6) * sgn);
    float3 t0 = (-h - ro) * inv;
    float3 t1 = ( h - ro) * inv;
    float3 tmin = min(t0, t1);
    float3 tmax = max(t0, t1);
    return float2(max(max(tmin.x, tmin.y), tmin.z), min(min(tmax.x, tmax.y), tmax.z));
}

float2 SphereHit(float3 ro, float3 rd, float r)
{
    float b = dot(ro, rd);
    float c = dot(ro, ro) - r * r;
    float h = b * b - c;
    if (h < 0.0) return float2(1e9, -1e9);
    h = sqrt(h);
    return float2(-b - h, -b + h);
}

float3 RotY(float3 v, float a)
{
    float s = sin(a), c = cos(a);
    return float3(c * v.x - s * v.z, v.y, s * v.x + c * v.z);
}

struct FragOut
{
    float4 color : SV_Target;
    #if defined(FRACTAL_CONSERVATIVE_DEPTH)
        float depth : SV_DepthGreaterEqual;
    #else
        float depth : SV_Depth;
    #endif
};

FragOut frag(v2f i)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float time = _Time.y;
    float q = FractalQuality() * _StateQuality;
    float4 bands = FractalBands(_AudioGain);

    // Live state.
    float morph = (_Morph + _UdonFractalMorph) * sin(time * _MorphSpeed * 6.2831853);
    g_power = _Power + morph + _UdonFractalPower + bands.x * 1.5;
    g_boxScale = _BoxScale + morph * 0.15 + _UdonFractalPower * 0.25 + bands.x * 0.2;
    g_twist = _UdonFractalTwist + bands.y * 0.15;
    float iters = _Iterations * lerp(0.6, 1.0, q);
    float steps = max(16.0, _MaxSteps * q);
    #if defined(SHADER_API_MOBILE)
        iters = min(iters, 6.0);
        steps = min(steps, 48.0);
    #endif
    g_iters = (int)max(2.0, round(iters));

    float3 ro = i.objCam;
    float3 rd = normalize(i.objPos - i.objCam);
    float2 tb = BoxHit(ro, rd, 0.5);
    float tStart = max(tb.x, 0.0);
    float tEnd = max(tb.y, tStart);

    // Object space -> fractal space.
    float zoom = _FractalZoom * exp2(_UdonFractalZoom) * (1.0 + bands.x * 0.04);
    float ang = time * _Spin;
    float3 fro = RotY(ro - _FractalCenter.xyz, ang) * zoom;
    float3 frd = RotY(rd, ang);
    float2 ts = SphereHit(fro, frd, _BoundRadius);
    float t0 = max(tStart * zoom, ts.x);
    float t1 = min(tEnd * zoom, ts.y);

    bool chamber = _Chamber > 0.5;
    float marchScale = 0.9;
    if (chamber)
    {
        // The core point drifts inside the solid, so the cavern walls reshape.
        float ct = time * 0.05 * _ChamberSpeed;
        float3 w;
        if (_ChamberWanderAxis > 0.5)
        {
            // One axis at a time, out and back (for thin solids like Menger).
            float ph = fmod(ct, 6.0);
            float idx = floor(ph);
            float s = sin(frac(ph) * 3.14159265) * (idx < 3.0 ? 1.0 : -1.0);
            float ax = fmod(idx, 3.0);
            w = float3(ax < 0.5 ? s : 0.0, (ax > 0.5 && ax < 1.5) ? s : 0.0, ax > 1.5 ? s : 0.0);
        }
        else
        {
            w = float3(sin(ct * 2.6), sin(ct * 1.8 + 1.7), sin(ct * 2.2 + 3.1));
        }
        g_core = _ChamberCore.xyz + w * _ChamberWander;
        // Breathing: the inversion radius swells and shrinks, so the walls
        // fold in toward you and back out.
        g_r2 = 1.0 + _Breathe * sin(time * 0.21);
        g_rho = g_r2 / (_BoundRadius + length(g_core));
        float fa = time * _FoldSpeed;
        g_foldN = float2(cos(fa), sin(fa));
        g_zoom = zoom;
        g_ang = ang;
        g_mToU = zoom / max(i.objScale, 1e-4);
        g_roots = _Roots > 0.5 && abs(_UdonRootSpace - _RootSpace) < 0.5;
        // The whole volume is the cavern. The inverted distance is approximate.
        t0 = tStart * zoom;
        t1 = tEnd * zoom;
        marchScale = 0.6;
    }

    float coneAngle = _DetailScale * (2.0 - q);
    float t = max(t0, 0.0);
    bool hit = false;
    float2 res = float2(1e9, 0.0);
    float minRatio = 1e9;
    float stepsUsed = 0.0;

    if (t0 < t1)
    {
        [loop]
        for (int s = 0; s < 300; s++)
        {
            if ((float)s >= steps) break;
            float3 p = fro + frd * t;
            res = MapScene(p);
            float eps = max(1e-5, t * coneAngle);
            minRatio = min(minRatio, res.x / max(t, 1e-4));
            if (res.x < eps) { hit = true; break; }
            t += res.x * marchScale;
            stepsUsed += 1.0;
            if (t > t1) break;
        }
        // A cavern has no sky. If the steps run out, draw the wall we are near.
        if (chamber && !hit) { hit = true; t = min(t, t1); }
    }

    float3 col;
    float tObj;
    float palT = time * _PaletteSpeed + _UdonFractalHue + bands.z * 0.25;
    float glowAmt = (_GlowStrength + _UdonFractalGlow + bands.y * 0.8) * exp(-max(minRatio, 0.0) * 40.0);

    FragOut o;
    if (hit)
    {
        float3 p = fro + frd * t;
        float3 n = FractalNormal(p, max(1e-5, t * coneAngle));
        float3 L = normalize(_LightDir.xyz);
        float diff = saturate(dot(n, L)) * 0.75 + 0.25;
        float ao = saturate(1.0 - stepsUsed / max(steps, 1.0));
        ao = ao * ao;
        float fres = pow(1.0 - saturate(dot(n, -frd)), 3.0);
        float3 base = CosPalette(res.y * _PaletteScale + palT, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb);
        float3 rim = CosPalette(res.y * _PaletteScale + palT + 0.5, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb);
        col = base * diff * (0.35 + 0.65 * ao) + rim * fres * (0.6 + bands.w * 1.5);
        col += _GlowColor.rgb * glowAmt * 0.25;
        tObj = t / zoom;
    }
    else
    {
        if (_Background < 0.5) discard;
        col = PsySky(RotY(rd, -ang), _SkyTop.rgb, _SkyBottom.rgb, _PalA.rgb, _PalB.rgb, _PalC.rgb, _PalD.rgb, time);
        col += _GlowColor.rgb * glowAmt;
        tObj = tEnd;
    }

    float worldDist = tObj * i.objScale;
    float fog = 1.0 - exp(-worldDist * _FogDensity);
    col = lerp(col, _FogColor.rgb, saturate(fog) * (hit ? 1.0 : 0.35));

    float3 hitObj = ro + rd * tObj;
    o.color = float4(col, 1.0);
    o.depth = ClipToDepth(UnityObjectToClipPos(float4(hitObj, 1.0)));
    return o;
}

#endif // FRACTAL_VOLUME_CORE_INCLUDED
