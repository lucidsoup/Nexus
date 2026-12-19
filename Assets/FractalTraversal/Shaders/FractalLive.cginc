// FractalLive.cginc
// Live input for the fractal shaders.
//  1) Audio: reads the AudioLink texture layout (_AudioTexture, 128 x 64).
//     In VRChat the AudioLink package writes it. In the standalone
//     performance rig, FractalAudioInput.cs writes the same layout.
//  2) Live control: global floats. In VRChat, FractalLiveControl (Udon)
//     writes them. In the standalone rig, FractalPerformanceControl writes them.
//     All names start with _Udon so that VRChat allows them.
//  A global that is never set reads 0. 0 always means "no change".

#ifndef FRACTAL_LIVE_INCLUDED
#define FRACTAL_LIVE_INCLUDED

uniform sampler2D _AudioTexture;
uniform float4 _AudioTexture_TexelSize;

uniform float _UdonFractalPower;   // added to Mandelbulb power / Mandelbox scale
uniform float _UdonFractalMorph;   // extra morph amplitude
uniform float _UdonFractalGlow;    // added glow strength
uniform float _UdonFractalHue;     // palette offset 0..1
uniform float _UdonFractalZoom;    // log2 zoom offset (0 = none)
uniform float _UdonFractalTwist;   // twist around Y, radians per fractal unit
uniform float _UdonFractalAudio;   // audio gain offset (-1..+3)
uniform float _UdonFractalFeedback;// projection screen warp amount

bool FractalAudioAvailable()
{
    return _AudioTexture_TexelSize.z > 16.0;
}

// Smoothed band level. band: 0 bass, 1 low mid, 2 high mid, 3 treble. Returns 0..~1.
float FractalBand(int band)
{
    if (!FractalAudioAvailable()) return 0.0;
    // ALPASS_FILTEREDAUDIOLINK = (0,28), 16 x 4. Column 4 = medium smoothing.
    float2 uv = (float2(4.0, 28.0 + band) + 0.5) * _AudioTexture_TexelSize.xy;
    return saturate(tex2Dlod(_AudioTexture, float4(uv, 0, 0)).r);
}

// Raw band history. x = 0 is newest, 127 is oldest.
float FractalBandHistory(int band, float x)
{
    if (!FractalAudioAvailable()) return 0.0;
    float2 uv = (float2(x, band) + 0.5) * _AudioTexture_TexelSize.xy;
    return saturate(tex2Dlod(_AudioTexture, float4(uv, 0, 0)).r);
}

float4 FractalBands(float materialGain)
{
    float g = max(0.0, materialGain * (1.0 + _UdonFractalAudio));
    return float4(FractalBand(0), FractalBand(1), FractalBand(2), FractalBand(3)) * g;
}

#endif // FRACTAL_LIVE_INCLUDED
