Shader "Your Move, Stranger/Woodcut Outline"
{
    // Full-screen pass: draws the outlines around every shape and prints everything on rough paper.
    Properties
    {
        _Width ("Line Width At 1080p", Range(0.5, 6)) = 2.1
        _NormalEdge ("Edge Between Surfaces", Range(0.05, 2)) = 0.55
        _PaperGrain ("Paper Grain", Range(0, 0.3)) = 0.09
        _Slip ("How Far The Hand Slips In Pixels", Range(0, 4)) = 1.7
        _Vignette ("Dark Corners", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        ENDHLSL

        Pass
        {
            Name "WoodcutOutline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "WoodcutInk.hlsl"

            TEXTURE2D(_Hand);

            float _Width;
            float _NormalEdge;
            float _PaperGrain;
            float _Slip;
            float _Vignette;

            // How bright the light line around enemy pieces and around the player is.
            static const half SOLID_HALO = 0.5;
            static const half PERSON_HALO = 0.3;

            // The line around a person gets weaker in the dark. Woodcut.shader writes its strength between these two.
            static const half FAINT = 0.76;
            static const half FULL = 0.85;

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
                float2 page = uv - 0.5;

                // Nobody draws a straight line by hand, so the whole picture wavers a little.
                float4 hand = LOAD_TEXTURE2D(_Hand, uint2(input.positionCS.xy));
                uv += hand.xy * 2.0 * _Slip * scale / screen;

                half4 here = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                float depth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float3 normal = SampleSceneNormals(uv);

                // The knife slips a little, so lines change their width.
                float width = _Width * scale * (0.45 + 1.1 * hand.z);
                bool isFine = here.a > 0.55 && here.a < 0.72;
                width = isFine ? _Width * scale * 0.5 : width;
                bool isSolid = here.a > 0.95;
                bool hasHalo = here.a > 0.75;
                float edge = 0.0;
                half halo = 0.0;
                half shine = 0.0;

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

                    half wide = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + Around[i] * width * 1.2 / screen).a;
                    half strength = wide > 0.95 ? 1.0 : wide > 0.75 ? saturate((wide - FAINT) / (FULL - FAINT)) : 0.0;
                    shine = max(shine, strength);
                    halo = max(halo, (wide > 0.95 ? SOLID_HALO : PERSON_HALO) * strength);
                }

                half3 color = here.rgb;
                // Black lines hold the picture together, but keep a little of the colour they lie on.
                half3 blackLine = lerp(BLACK, color, 0.06);
                color = isSolid ? (edge > 0.5 && halo > 0.5 ? PAPER * 0.6 : color)
                    : halo > 0.0 && !hasHalo ? lerp(lerp(color, blackLine, edge * (1.0 - shine)), PAPER, halo)
                    : lerp(color, blackLine, edge);

                color *= 1.0 + hand.w * _PaperGrain * 2.0;
                color *= 1.0 - _Vignette * smoothstep(0.12, 0.5, dot(page, page));
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            // What stays the same in every picture: how the hand slips, how wide the knife cuts, and the grain of the paper.
            // WoodcutOutlineFeature draws it once for each picture size and hands it to the pass above.
            Name "WoodcutHand"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "WoodcutInk.hlsl"

            float4 Frag(Varyings input) : SV_Target
            {
                float2 screen = _ScaledScreenParams.xy;
                float2 spot = input.texcoord * screen / (screen.y / 1080.0);
                float2 slip = float2(Noise(spot / 31.0) + 0.4 * Noise(spot / 9.0), Noise(spot / 31.0 + 57.0) + 0.4 * Noise(spot / 9.0 + 23.0)) - 0.7;
                float grain = Noise(spot / 1.7) * 0.6 + Noise(spot / 60.0) * 0.4 - 0.5;
                return float4(slip, Noise(spot / 21.0), grain);
            }
            ENDHLSL
        }
    }
}
