Shader "Gambit Defense/Pixel Look"
{
    Properties
    {
        _PixelRows ("Pixel Rows", Range(90, 1080)) = 540
        _ColorSteps ("Color Steps", Range(2, 64)) = 18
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
                color = floor(color * _ColorSteps + 0.5) / _ColorSteps;
                return half4(pow(color, 2.2), 1);
            }
            ENDHLSL
        }
    }
}
