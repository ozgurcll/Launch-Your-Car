Shader "LaunchCar/LowPolyToon"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette Atlas", 2D) = "white" {}
        [MainColor] _BaseColor("Base Tint", Color) = (1, 1, 1, 1)

        [Header(Poly Matte Studio Shading)]
        _ShadowColor("Ambient Bounce Tint", Color) = (0.48, 0.54, 0.64, 1)
        _ShadowThreshold("Direct Light Weight", Range(0, 1)) = 0.78
        _ShadowSmooth("Ambient Weight", Range(0, 1)) = 0.46

        [Header(Subtle Rim)]
        _RimColor("Rim Color", Color) = (1, 1, 1, 0.04)
        _RimPower("Rim Power", Range(1, 8)) = 4.0

        [Header(Gameplay Feedback)]
        _HitFlash("Hit Flash", Range(0, 1)) = 0
        [HDR] _HitFlashColor("Hit Flash Color", Color) = (1, 0.92, 0.75, 1)
        _ChargeGlow("Charge Glow", Range(0, 1)) = 0
        [HDR] _ChargeColor("Charge Color", Color) = (0.2, 1.4, 0.4, 1)

        [Header(Dissolve)]
        _DissolveAmount("Dissolve Amount", Range(0, 1)) = 0
        _DissolveScale("Dissolve Noise Scale", Float) = 12.0
        [HDR] _DissolveEdgeColor("Dissolve Edge Color", Color) = (1.2, 0.5, 0.1, 1)

        [Header(Optional Wind Sway)]
        [Toggle(_WIND_ON)] _WindEnabled("Enable Wind Sway", Float) = 0
        _WindSpeed("Wind Speed", Float) = 2.0
        _WindStrength("Wind Strength", Float) = 0.06
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _ShadowColor;
            float _ShadowThreshold;
            float _ShadowSmooth;
            float4 _RimColor;
            float _RimPower;
            float _HitFlash;
            float4 _HitFlashColor;
            float _ChargeGlow;
            float4 _ChargeColor;
            float _DissolveAmount;
            float _DissolveScale;
            float4 _DissolveEdgeColor;
            float _WindSpeed;
            float _WindStrength;
        CBUFFER_END

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float3 ApplyWind(float3 positionOS, float3 positionWS)
        {
        #if defined(_WIND_ON)
            float heightMask = saturate(positionOS.y);
            float sway = sin(_Time.y * _WindSpeed + positionWS.x * 0.5 + positionWS.z * 0.5);
            positionOS.x += sway * _WindStrength * heightMask;
        #endif
            return positionOS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _WIND_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 color      : COLOR;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 baseWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posOS = ApplyWind(IN.positionOS.xyz, baseWS);

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.color      = IN.color;
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float dissolveEdge = 0.0;
                if (_DissolveAmount > 0.001)
                {
                    float noise = Hash21(floor(IN.positionWS.xz * _DissolveScale));
                    clip(noise - _DissolveAmount);
                    dissolveEdge = step(noise - _DissolveAmount, 0.08);
                }

                float4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor * IN.color;
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Clean Poly-Matte Lambertian + Hemisphere Bounce (Zero harsh toon step, zero plastic glare!)
                float ndl = saturate(dot(n, mainLight.direction)) * mainLight.shadowAttenuation;
                float hemi = saturate(n.y * 0.5 + 0.5);
                float3 ambient = lerp(_ShadowColor.rgb * 0.68, _ShadowColor.rgb * 1.12, hemi) * _ShadowSmooth;
                float3 direct = min(mainLight.color, float3(1.05, 1.05, 1.05)) * ndl * _ShadowThreshold;

                // Very subtle matte sheen
                float3 h = normalize(mainLight.direction + v);
                float spec = pow(saturate(dot(n, h)), 28.0) * 0.035;

                float3 finalColor = albedo.rgb * (direct + ambient) + spec;

                float fresnel = pow(1.0 - saturate(dot(n, v)), _RimPower);
                finalColor += _RimColor.rgb * (fresnel * _RimColor.a);

                finalColor += _ChargeColor.rgb * (_ChargeGlow * (0.35 + fresnel));
                finalColor = lerp(finalColor, _DissolveEdgeColor.rgb, dissolveEdge);
                finalColor = lerp(finalColor, _HitFlashColor.rgb, _HitFlash);

                finalColor = MixFog(finalColor, IN.fogFactor);
                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _WIND_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 baseWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 posOS = ApplyWind(IN.positionOS.xyz, baseWS);
                float3 posWS = TransformObjectToWorld(posOS);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }

            float4 ShadowFrag(Varyings IN) : SV_Target
            {
                if (_DissolveAmount > 0.001)
                {
                    float noise = Hash21(floor(IN.positionWS.xz * _DissolveScale));
                    clip(noise - _DissolveAmount);
                }
                return 0;
            }
            ENDHLSL
        }
    }
}
