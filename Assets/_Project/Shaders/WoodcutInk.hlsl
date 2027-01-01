#ifndef GAMBIT_WOODCUT_INK
#define GAMBIT_WOODCUT_INK

// Every surface is printed in its own colour. These inks are the ones all surfaces share.
#define PAPER half3(0.725, 0.603, 0.392)
#define BLACK half3(0.0070, 0.0050, 0.0044)

// How strongly the cuts darken a surface, and how much of it they may cover at most.
#define CUT_STRENGTH 0.88
#define CUT_WIDTH 1.45

// Each table may tint its print through this global colour, see TableMood.
// How much colour is washed out of the world, from 0 to 1.
#define WASH 0.72

half4 _PaperTint;

half3 Tinted(half3 color)
{
    return color * lerp(half3(1, 1, 1), _PaperTint.rgb / PAPER, _PaperTint.a * 0.5);
}

// Old, cold paper shows through every colour.
half3 Washed(half3 color)
{
    return lerp(color, dot(color, half3(0.3, 0.59, 0.11)) * half3(1.10, 1.0, 0.79), WASH);
}

float Hash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

float Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}

// Lines cut across "along", as a share of black from 0 to 1. The width of a cut follows the darkness,
// and their number follows the distance, so the cuts always look equally fine on screen.
// "stretch" says how much along.x changes from one pixel to the next, to the right and down.
float Cuts(float2 along, float2 stretch, float dark, float pixels)
{
    float pixel = max(length(stretch), 1e-5);
    float level = log2(pixel * pixels * _ScaledScreenParams.y / 1080.0);
    float blend = frac(level);
    float gap = exp2(floor(level));

    float2 wave = along / (gap * 13.0);
    float wobble = lerp((Noise(wave * float2(0.7, 1.0)) - 0.5) * gap, (Noise(wave * float2(0.35, 0.5)) - 0.5) * gap * 2.0, blend) * 2.4;
    float place = (along.x + wobble) / (gap * 2.0);

    // Every second cut fades out before the next level starts, while the others take over its width.
    float wide = abs(frac(place) - 0.5) * 2.0 * gap;
    float fading = abs(frac(place + 0.5) - 0.5) * 2.0 * gap;
    float soft = pixel * 0.9;
    float a = smoothstep(-soft, soft, dark * gap * (1.0 + blend) * 0.5 - wide);
    float b = smoothstep(-soft, soft, dark * gap * (1.0 - blend) * 0.5 - fading - soft * 0.5);
    return max(a, b);
}

#endif
