Shader "Gambit Defense/Woodcut"
{
    // Turns light and shadow into cuts of a printing block. The outlines come from WoodcutOutline.shader.
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tone", Color) = (1, 1, 1, 1)
        [Enum(Paper, 0, Red, 1, Gold, 2, Blue, 3, From Picture, 4, From Picture Without Blue, 5)] _Ink ("Ink", Float) = 0
        [Toggle] _Solid ("Solid Black With Light Outline", Float) = 0
        [Toggle] _Halo ("Light Line Around It", Float) = 0
        [Toggle] _Parts ("Texture Coordinates Number The Parts", Float) = 0
        _Glow ("Glow", Range(0, 1)) = 0
        _CutSize ("Pixels Between Cuts", Range(4, 24)) = 9
        _CutAngle ("Cut Angle", Range(0, 180)) = 90
        _AngleSpread ("Angle Spread Between Objects", Range(0, 180)) = 30
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _Ink;
            float _Solid;
            float _Halo;
            float _Parts;
            half _Glow;
            float _CutSize;
            float _CutAngle;
            float _AngleSpread;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Cuts"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WoodcutInk.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half Brightness(float3 positionWS, half3 normalWS, float4 positionCS)
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS));
                half3 light = SampleSH(normalWS) + sun.color * (saturate(dot(normalWS, sun.direction)) * sun.shadowAttenuation);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
                    light += lamp.color * (saturate(dot(normalWS, lamp.direction)) * lamp.distanceAttenuation * lamp.shadowAttenuation);
                LIGHT_LOOP_END
                #endif

                return dot(light, half3(0.3, 0.59, 0.11));
            }

            // Where on the surface a point lies: x across the cuts, y along them.
            float2 CutPlace(float3 fromOrigin, half3 normalWS, float random)
            {
                half3 size = abs(normalWS);
                float2 place = size.y > 0.75 ? fromOrigin.xz : float2(dot(fromOrigin, normalize(float3(normalWS.z, 0, -normalWS.x) + 1e-4)), fromOrigin.y);
                float angle = radians(_CutAngle + (random - 0.5) * _AngleSpread);
                float s, c;
                sincos(angle, s, c);
                return float2(place.x * c + place.y * s, place.y * c - place.x * s);
            }

            half3 PickInk(half3 picture, out bool isSpot)
            {
                float ink = _Ink;

                if (ink > 3.5)
                {
                    // Linear colours: strong ones become the matching ink, the rest stays black on paper.
                    bool isBlue = picture.b > picture.r * 1.7 && picture.b > 0.03;
                    ink = isBlue ? (_Ink > 4.5 ? 0.0 : 3.0)
                        : picture.r > picture.g * 4.0 && picture.r > 0.08 ? 1.0
                        : picture.r > 0.5 && picture.g > 0.18 && picture.b < picture.g * 0.35 ? 2.0 : 0.0;
                }

                isSpot = ink > 0.5;
                return ink < 0.5 ? PAPER : ink < 1.5 ? RED : ink < 2.5 ? GOLD : BLUE;
            }

            half4 Frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS) * (isFront ? 1.0 : -1.0);
                float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float random = Hash(origin.xz * 7.13 + origin.y * 3.7 + 11.0);
                // Carved models number their parts, so each one gets its own cuts and outline.
                random = _Parts > 0.5 ? frac(random + input.uv.x) : random;
                half3 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                bool isSpot;
                half3 ink = PickInk(picture, isSpot);
                half bright = sqrt(max(picture.r, max(picture.g, picture.b)));
                half own = isSpot ? 0.35 + 0.5 * bright : bright;
                half light = Brightness(input.positionWS, normalWS, input.positionCS);
                half tone = saturate(own * lerp(sqrt(light), 1.0, _Glow) * 1.12);

                // Alpha tells the outline pass where one object ends and the next begins.
                half id = _Halo > 0.5 ? 0.80 : 0.05 + random * 0.40;

                if (_Solid > 0.5)
                {
                    // Black wood stays black, only the brightest side gets a few thin cuts.
                    float glint = tone > 0.93 ? 1.0 - Cuts(CutPlace(input.positionWS - origin, normalWS, random), 0.80, _CutSize * 0.8) : 0.0;
                    return half4(lerp(BLACK, ink, glint * 0.8), 1.0);
                }

                half dark = 1.0 - tone;
                dark = isSpot ? saturate(dark * 1.25 - 0.32) : saturate(dark * 1.32 - 0.16);
                float2 place = CutPlace(input.positionWS - origin, normalWS, random);
                float cuts = dark < 0.07 ? 0.0 : Cuts(place, dark, _CutSize);
                cuts = dark > 0.86 ? 1.0 : cuts;
                return half4(lerp(ink, BLACK, cuts), id);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - positionWS);
                #else
                float3 direction = _LightDirection;
                #endif

                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, direction)));
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
