// FractalDE.cginc
// Distance estimators. Each returns float2(distance, orbitTrap).
// Distances are in fractal units.

#ifndef FRACTAL_DE_INCLUDED
#define FRACTAL_DE_INCLUDED

float2 DE_Mandelbulb(float3 p, float power, int iterations)
{
    float3 z = p;
    float dr = 1.0;
    float r = 0.0;
    float trap = 1e10;
    [loop]
    for (int i = 0; i < iterations; i++)
    {
        r = length(z);
        if (r > 2.0) break;
        float theta = acos(clamp(z.z / max(r, 1e-6), -1.0, 1.0)) * power;
        float phi = atan2(z.y, z.x) * power;
        float zr = pow(max(r, 1e-6), power);
        dr = pow(max(r, 1e-6), power - 1.0) * power * dr + 1.0;
        z = zr * float3(sin(theta) * cos(phi), sin(phi) * sin(theta), cos(theta)) + p;
        trap = min(trap, dot(z, z));
    }
    float d = 0.5 * log(max(r, 1e-6)) * r / dr;
    return float2(d, sqrt(trap));
}

float2 DE_Mandelbox(float3 p, float scale, int iterations)
{
    const float minR2 = 0.25;
    const float fixedR2 = 1.0;
    float3 z = p;
    float dr = 1.0;
    float trap = 1e10;
    [loop]
    for (int i = 0; i < iterations; i++)
    {
        z = clamp(z, -1.0, 1.0) * 2.0 - z;          // box fold
        float r2 = dot(z, z);
        if (r2 < minR2)                              // sphere fold
        {
            float t = fixedR2 / minR2;
            z *= t; dr *= t;
        }
        else if (r2 < fixedR2)
        {
            float t = fixedR2 / r2;
            z *= t; dr *= t;
        }
        z = z * scale + p;
        dr = dr * abs(scale) + 1.0;
        trap = min(trap, r2);
    }
    return float2(length(z) / abs(dr), sqrt(trap));
}

float SdBox(float3 p, float3 b)
{
    float3 q = abs(p) - b;
    return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0);
}

float3 FloorMod(float3 x, float y)
{
    return x - y * floor(x / y);
}

float2 DE_Menger(float3 p, int iterations)
{
    float d = SdBox(p, float3(1.0, 1.0, 1.0));
    float s = 1.0;
    float trap = 0.0;
    [loop]
    for (int i = 0; i < iterations; i++)
    {
        float3 a = FloorMod(p * s, 2.0) - 1.0;
        s *= 3.0;
        float3 r = abs(1.0 - 3.0 * abs(a));
        float da = max(r.x, r.y);
        float db = max(r.y, r.z);
        float dc = max(r.z, r.x);
        float c = (min(da, min(db, dc)) - 1.0) / s;
        if (c > d)
        {
            d = c;
            trap = (float)i + length(a) * 0.5;
        }
    }
    return float2(d, trap * 0.25);
}

#endif // FRACTAL_DE_INCLUDED
