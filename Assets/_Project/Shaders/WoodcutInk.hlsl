#ifndef GAMBIT_WOODCUT_INK
#define GAMBIT_WOODCUT_INK

// The only colours of the print. Change them here and the whole 3D world follows.
// Blue belongs to the player, red to danger and gold to the enemy's next moves.
// Each table may tint its paper through this global colour, see TableMood.
half4 _PaperTint;
#define PAPER lerp(half3(0.725, 0.603, 0.392), _PaperTint.rgb, _PaperTint.a)
#define BLACK half3(0.0070, 0.0050, 0.0044)
#define RED   half3(0.448, 0.0160, 0.0072)
#define GOLD  half3(0.708, 0.319, 0.0273)
#define BLUE  half3(0.0513, 0.171, 0.474)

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
float Cuts(float2 along, float dark, float pixels)
{
    float2 stretch = float2(ddx(along.x), ddy(along.x));
    float pixel = max(length(stretch), 1e-5);
    float level = log2(pixel * pixels * _ScreenParams.y / 1080.0);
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
