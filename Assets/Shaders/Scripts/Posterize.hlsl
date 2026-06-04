#ifndef RETRO_POSTERIZE_INCLUDED
#define RETRO_POSTERIZE_INCLUDED

// Helper function to convert RGB to HSV color space
float3 RGBtoHSV(float3 c)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
    float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));

    float d = q.x - min(q.w, q.y);
    float e = 1.0e-10;
    return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

// Helper function to convert HSV back to RGB color space
float3 HSVtoRGB(float3 c)
{
    float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
    return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
}

void AdvancedPosterize_float(
    float3 ColorIn, 
    float HueSteps,
    float SaturationSteps,
    out float3 ColorOut)
{
    // 1. Transform the input pixel from RGB into HSV space
    float3 hsv = RGBtoHSV(ColorIn);
    
    // 2. Quantize the Chroma components (Hue and Saturation)
    // This explicitly limits the number of distinct color tones available
    if (HueSteps > 0.0)        hsv.x = floor(hsv.x * HueSteps) / HueSteps;
    if (SaturationSteps > 0.0) hsv.y = floor(hsv.y * SaturationSteps) / SaturationSteps;
    
    // NOTE: hsv.z (the lighting/value channel) is left completely untouched.
    
    // 3. Transform back to RGB space for the final display
    ColorOut = HSVtoRGB(hsv);
}

#endif