Shader "Your Move, Stranger/Woodcut"
{
    // A colour woodcut: light falls in a few printed steps, and fine cuts darken the shadows.
    // The outlines come from WoodcutOutline.shader.
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [Toggle] _Solid ("Light Outline Instead Of Black", Float) = 0
        _Halo ("Light Line Around It", Range(0, 1)) = 0
        [Toggle] _Fine ("Thin Lines For Small Things", Float) = 0
        [Toggle] _Parts ("Texture Coordinates Number The Parts", Float) = 0
        _Glow ("Glow", Range(0, 1)) = 0
        _Cuts ("Cuts In The Shadows", Range(0, 1)) = 1
        _CutSize ("Pixels Between Cuts", Range(4, 24)) = 9
        _CutAngle ("Cut Angle", Range(0, 180)) = 90
        _AngleSpread ("Angle Spread Between Objects", Range(0, 180)) = 30
        [HideInInspector] _Seed ("Set By SteadyInk", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _Solid;
            float _Halo;
            float _Fine;
            float _Parts;
            half _Glow;
            half _Cuts;
            float _CutSize;
            float _CutAngle;
            float _AngleSpread;
            float _Seed;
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
                // The same calculation as in the depth pass below, because only what has exactly that depth is drawn.
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half3 Lighting(float3 positionWS, half3 normalWS, float4 positionCS)
            {
                Light sun = GetMainLight();
                half sunlight = saturate(dot(normalWS, sun.direction));

                // Shadows are by far the most expensive part of a light, so they are only looked up where its light falls.
                UNITY_BRANCH
                if (sunlight > 0.0)
                {
                    sunlight *= MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
                }

                half3 light = SampleSH(normalWS) + sun.color * sunlight;

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    #if USE_CLUSTER_LIGHT_LOOP
                    int index = lightIndex;
                    #else
                    int index = GetPerObjectLightIndex(lightIndex);
                    #endif
                    Light lamp = GetAdditionalPerObjectLight(index, positionWS);
                    half lamplight = saturate(dot(normalWS, lamp.direction)) * lamp.distanceAttenuation;

                    UNITY_BRANCH
                    if (lamplight > 0.0)
                    {
                        lamplight *= AdditionalLightShadow(index, positionWS, lamp.direction, half4(1, 1, 1, 1), half4(0, 0, 0, 0));
                        light += lamp.color * lamplight;
                    }
                LIGHT_LOOP_END
                #endif

                return light;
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

            // Light falls in a few steps with short transitions, as if every step had its own printing block.
            half Printed(half tone)
            {
                half steps = tone * 5.0;
                half stepped = (floor(steps) + smoothstep(0.3, 0.7, frac(steps))) / 5.0;
                return lerp(tone, stepped, 0.65);
            }

            half4 Frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS) * (isFront ? 1.0 : -1.0);
                float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                // Every object is cut in its own direction. Things that move keep the one they started with.
                float random = _Seed >= 0.0 ? _Seed : Hash(origin.xz * 7.13 + origin.y * 3.7 + 11.0);
                // Carved models number their parts, so each one gets its own cuts and outline.
                random = _Parts > 0.5 ? frac(random + input.uv.x) : random;

                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                half3 light = Lighting(input.positionWS, normalWS, input.positionCS);
                half brightness = max(dot(light, half3(0.3, 0.59, 0.11)), 0.0001);
                // Lamps warm the paper, but do not paint it.
                half3 hue = lerp(light / brightness, 1.0, max(_Glow, 0.5));
                half tone = Printed(saturate(lerp(sqrt(brightness), 1.0, _Glow)));
                // Paper stays fairly even. The shape of things is drawn with ink, which also hides plain models.
                half paper = lerp(0.5, 1.0, tone);
                half3 lit = Washed(Tinted(color * hue)) * (paper * paper * lerp(tone, 1.0, 0.45));

                half dark = saturate((1.0 - tone) * 1.5 - 0.18) * CUT_WIDTH * _Cuts;
                float3 place = input.positionWS - origin;
                float2 along = CutPlace(place, normalWS, random);
                // The deepest shadows are hatched a second time, across the first cuts.
                half deep = saturate(dark - 0.72) * 0.8;
                float2 across = along.yx * float2(1.0, -1.0) + place.y * 0.35;
                // Derivatives have to be taken outside of the branches.
                float2 stretch = float2(ddx(along.x), ddy(along.x));
                float2 acrossStretch = float2(ddx(across.x), ddy(across.x));
                float cuts = 0.0;

                // Most of a picture has no cuts or only the first ones.
                UNITY_BRANCH
                if (dark >= 0.05)
                {
                    cuts = Cuts(along, stretch, dark, _CutSize);

                    UNITY_BRANCH
                    if (deep >= 0.05)
                    {
                        cuts = max(cuts, Cuts(across, acrossStretch, deep, _CutSize * 1.3));
                    }
                }

                lit = lerp(lit, BLACK, cuts * CUT_STRENGTH);

                half id = _Solid > 0.5 ? 1.0 : _Halo > 0.0 ? 0.76 + 0.09 * _Halo : _Fine > 0.5 ? 0.60 + random * 0.10 : 0.05 + random * 0.40;
                return half4(lit, id);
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
