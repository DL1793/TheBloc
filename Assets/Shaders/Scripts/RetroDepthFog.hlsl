#ifndef RETRO_DEPTH_FOG_INCLUDED
#define RETRO_DEPTH_FOG_INCLUDED

void RetroDepthFog_float(
    float3 ColorIn,
    float EyeDepth,
    float3 FogColor,
    float FogStart,
    float FogEnd,
    float FogDensity,
    float FogMode,
    out float3 ColorOut,
    out float FogFactor)
{
    // EyeDepth comes from Shader Graph's Scene Depth node set to Eye mode.
    float depth = max(EyeDepth, 0.0);

    float linearFog = saturate((depth - FogStart) / max(FogEnd - FogStart, 0.0001));

    float expFog = 1.0 - exp(-depth * FogDensity);

    float exp2Fog = 1.0 - exp(-(depth * FogDensity) * (depth * FogDensity));

    // FogMode:
    // 0 = Linear
    // 1 = Exponential
    // 2 = Exponential Squared
    float fog = linearFog;

    if (FogMode > 0.5 && FogMode < 1.5)
    {
        fog = expFog;
    }
    else if (FogMode >= 1.5)
    {
        fog = exp2Fog;
    }

    FogFactor = saturate(fog);
    ColorOut = lerp(ColorIn, FogColor, FogFactor);
}

#endif