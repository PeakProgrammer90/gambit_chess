Shader "Gambit Defense/Pixel Look"
{
    Properties
    {
        _PixelRows ("Pixel Rows", Range(90, 1080)) = 360
        _ColorSteps ("Color Steps", Range(2, 64)) = 20
        _Dither ("Dither", Range(0, 1)) = 0.8
        _Grain ("Film Grain", Range(0, 0.2)) = 0.03
        _Vignette ("Dark Corners", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "PixelLook"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _PixelRows;
            float _ColorSteps;
            float _Dither;
            float _Grain;
            float _Vignette;

            // Fixed 4 x 4 pattern of old consoles that hides the steps between colours.
            static const float Bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            half4 Fragment(Varyings input) : SV_Target
            {
                // Whole screen pixels per block keep every block the same size.
                float2 screen = _BlitTexture_TexelSize.zw;
                float block = max(1.0, round(screen.y / _PixelRows));
                float2 corner = floor(input.texcoord * screen / block) * block;

                half3 color = 0;
                for (int i = 0; i < 4; i++)
                {
                    float2 offset = (float2(i & 1, i >> 1) * 0.5 + 0.25) * block;
                    color += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, (corner + offset) / screen).rgb;
                }
                color *= 0.25;

                // Steps are spread in gamma space, otherwise the dark colours would merge.
                color = pow(saturate(color), 1.0 / 2.2);
                float2 cell = corner / block;
                float2 fromCenter = corner / screen - 0.5;
                color *= 1.0 - _Vignette * saturate(dot(fromCenter, fromCenter) * 2.2);
                color += (frac(sin(dot(cell + floor(_Time.y * 12.0) * 7.0, float2(12.9898, 78.233))) * 43758.5453) - 0.5) * _Grain;
                float threshold = (Bayer[(uint)cell.y % 4 * 4 + (uint)cell.x % 4] + 0.5) / 16.0 - 0.5;
                color = saturate(floor(color * _ColorSteps + 0.5 + threshold * _Dither) / _ColorSteps);
                return half4(pow(color, 2.2), 1);
            }
            ENDHLSL
        }
    }
}
