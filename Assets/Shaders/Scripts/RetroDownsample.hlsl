#ifndef RETRO_DOWNSAMPLE_INCLUDED
#define RETRO_DOWNSAMPLE_INCLUDED

void RetroDownsample_float(
    float2 UV,
    float2 ScreenSize,
    float PixelScale,
    out float2 PixelUV)
{
    // PixelScale:
    // 1 = native resolution
    // 2 = half-res look
    // 4 = quarter-res look
    // 8 = very chunky

    PixelScale = max(PixelScale, 1.0);

    float2 virtualResolution = max(floor(ScreenSize / PixelScale), 1.0);

    // Snap the UV to the center of each virtual low-res pixel.
    PixelUV = (floor(UV * virtualResolution) + 0.5) / virtualResolution;
}

#endif