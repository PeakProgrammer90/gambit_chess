Shader "Gambit Defense/Woodcut Outline"
{
    // Full-screen pass: draws the outlines around every shape and prints everything on rough paper.
    Properties
    {
        _Width ("Line Width At 1080p", Range(0.5, 6)) = 1.9
        _NormalEdge ("Edge Between Surfaces", Range(0.05, 2)) = 0.55
        _PaperGrain ("Paper Grain", Range(0, 0.3)) = 0.09
        _Wear ("Missing Ink", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "WoodcutOutline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "WoodcutInk.hlsl"

            float _Width;
            float _NormalEdge;
            float _PaperGrain;
            float _Wear;

            static const float2 Around[8] =
            {
                float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1),
                float2(0.7, 0.7), float2(-0.7, 0.7), float2(0.7, -0.7), float2(-0.7, -0.7)
            };

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 screen = _BlitTexture_TexelSize.zw;
                float scale = screen.y / 1080.0;
                float2 spot = uv * screen / scale;

                half4 here = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                float depth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float3 normal = SampleSceneNormals(uv);

                // The knife slips a little, so lines change their width.
                float width = _Width * scale * (0.7 + 0.75 * Noise(spot / 21.0));
                bool isSolid = here.a > 0.95;
                bool hasHalo = here.a > 0.75;
                float edge = 0.0;
                float halo = 0.0;

                for (int i = 0; i < 8; i++)
                {
                    float2 at = uv + Around[i] * width / screen;
                    half id = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, at).a;
                    float otherDepth = LinearEyeDepth(SampleSceneDepth(at), _ZBufferParams);
                    float3 otherNormal = SampleSceneNormals(at);
                    bool isBehind = otherDepth > depth * 0.995;

                    // Lines lie inside the nearer shape, so they are drawn once and stay sharp.
                    bool isFar = otherDepth - depth > depth * 0.03;
                    // Solid black shapes only get lines where one stands in front of another.
                    bool differs = isSolid ? isFar : abs(id - here.a) > 0.006 || isFar || dot(abs(normal - otherNormal), 1) > _NormalEdge;
                    edge = max(edge, differs && isBehind ? 1.0 : 0.0);

                    half wide = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + Around[i] * width * 1.5 / screen).a;
                    halo = max(halo, step(0.75, wide));
                }

                half3 color = here.rgb;
                half3 cutLine = lerp(BLACK, PAPER, 0.6);
                color = isSolid ? (edge > 0.5 && halo > 0.5 ? cutLine : color) : (halo > 0.5 && !hasHalo ? PAPER : lerp(color, BLACK, edge));

                // Ink does not reach every fibre of the paper.
                float grain = Noise(spot / 1.7) * 0.6 + Noise(spot / 60.0) * 0.4 - 0.5;
                float missing = step(1.0 - 0.09 * _Wear, Noise(spot / 1.5)) * step(0.62, Noise(spot / 34.0));
                bool isInk = dot(color, 1) < 0.1;
                color = isInk && !isSolid ? lerp(color, PAPER, missing * 0.25) : color * (1.0 + grain * _PaperGrain * 2.0);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
