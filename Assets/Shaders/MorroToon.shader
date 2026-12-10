// Morro's own cel (toon) shader for URP. Replaces the Unity Toon Shader package, whose 0.13.4-preview
// fails to compile on this Unity (6000.6 / URP 17.6: "redefinition of '_Surface'"), which made every
// toon material pink.
//
// Look: two flat bands of light (lit / shade) with a soft edge, a thin dark outline, a small rim light,
// torch/lantern point lights banded the same way, ambient light and fog. Uses _BaseMap / _BaseColor,
// the same names as URP Lit, so materials can switch between the two without losing their texture or colour.
Shader "Morro/Toon"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Tint", Color) = (0.5, 0.47, 0.6, 1)
        _ShadeStep ("Shade Step", Range(0, 1)) = 0.5
        _ShadeSoftness ("Shade Edge Softness", Range(0.001, 0.3)) = 0.03
        _RimColor ("Rim Light (alpha = strength)", Color) = (1, 1, 1, 0.2)
        _OutlineWidth ("Outline Width", Range(0, 0.02)) = 0.003
        _OutlineColor ("Outline Color", Color) = (0.15, 0.13, 0.1, 1)
    }

    SubShader
    {
        // (no "RenderPipeline" tag on purpose: with it, Unity dropped the whole shader when it imported it
        //  at a moment URP wasn't active yet, "All subshaders removed", and the materials fell back to plain white)
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadeColor;
            half _ShadeStep;
            half _ShadeSoftness;
            half4 _RimColor;
            float _OutlineWidth;
            half4 _OutlineColor;
        CBUFFER_END
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        // ---------------- main pass: banded lighting ----------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half Band(half x) { return smoothstep(_ShadeStep - _ShadeSoftness, _ShadeStep + _ShadeSoftness, x); }

            half4 frag(Varyings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = normalize(i.normalWS);

                // Sun: lit or shaded, nothing in between (soft edge only)
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half sunLit = Band((dot(n, sun.direction) * 0.5h + 0.5h) * sun.shadowAttenuation);
                half3 colour = lerp(albedo.rgb * _ShadeColor.rgb, albedo.rgb, sunLit) * sun.color;

                // Point lights (torches, lanterns): banded too
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    half k = saturate(dot(n, l.direction)) * l.distanceAttenuation;
                    colour += albedo.rgb * l.color * smoothstep(0.02h, 0.06h, k) * min(1.0h, k * 4.0h);
                LIGHT_LOOP_END

                // Ambient (sky / scene light) so shaded sides are never pure black
                colour += albedo.rgb * SampleSH(n) * 0.35h;

                // Thin rim light on the edges facing away from the camera
                half3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = step(0.6h, pow(1.0h - saturate(dot(viewDir, n)), 3.0h));
                colour += _RimColor.rgb * _RimColor.a * rim * sunLit;

                colour = MixFog(colour, i.fogFactor);
                return half4(colour, 1);
            }
            ENDHLSL
        }

        // ---------------- outline: back faces pushed out a little in screen space ----------------
        // (screen space, so the line is the same thickness whatever a model's import scale is)
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half fogFactor : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float4 pos = TransformObjectToHClip(i.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(i.normalOS);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                float len = max(length(nCS), 1e-5);
                pos.xy += (nCS / len) * _OutlineWidth * pos.w * 2.0;
                o.positionCS = pos;
                o.fogFactor = ComputeFogFactor(pos.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, i.fogFactor), 1);
            }
            ENDHLSL
        }

        // ---------------- shadows: so toon objects still cast shadows ----------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                float3 toLight = _MainLightPosition.xyz;      // shadows from the sun (torches don't cast shadows)
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, toLight));
            #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
            #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return c;
            }

            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        // ---------------- depth (used by URP for some effects) ----------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            float4 vert(Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
