Shader "LaunchCar/LowPolyToon"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette Atlas", 2D) = "white" {}
        [MainColor] _BaseColor("Base Tint", Color) = (1, 1, 1, 1)

        [Header(Cel Shading)]
        _ShadowColor("Shadow Tint", Color) = (0.58, 0.68, 0.82, 1)
        _ShadowThreshold("Shadow Threshold", Range(0, 1)) = 0.42
        _ShadowSmooth("Shadow Smoothness", Range(0.001, 0.25)) = 0.04

        [Header(Fresnel Rim)]
        _RimColor("Rim Color", Color) = (1, 1, 1, 0.30)
        _RimPower("Rim Power", Range(1, 8)) = 3.5

        [Header(Gameplay Feedback)]
        _HitFlash("Hit Flash", Range(0, 1)) = 0
        [HDR] _HitFlashColor("Hit Flash Color", Color) = (1, 0.92, 0.75, 1)
        _ChargeGlow("Charge Glow", Range(0, 1)) = 0
        [HDR] _ChargeColor("Charge Color", Color) = (0.2, 1.8, 0.4, 1)

        [Header(Dissolve)]
        _DissolveAmount("Dissolve Amount", Range(0, 1)) = 0
        _DissolveScale("Dissolve Noise Scale", Float) = 12.0
        [HDR] _DissolveEdgeColor("Dissolve Edge Color", Color) = (1.5, 0.6, 0.1, 1)

        [Header(Optional Wind Sway)]
        [Toggle(_WIND_ON)] _WindEnabled("Enable Wind Sway", Float) = 0
        _WindSpeed("Wind Speed", Float) = 2.2
        _WindStrength("Wind Strength", Float) = 0.08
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
            half4 _BaseColor;
            half4 _ShadowColor;
            half _ShadowThreshold;
            half _ShadowSmooth;
            half4 _RimColor;
            half _RimPower;
            half _HitFlash;
            half4 _HitFlashColor;
            half _ChargeGlow;
            half4 _ChargeColor;
            half _DissolveAmount;
            half _DissolveScale;
            half4 _DissolveEdgeColor;
            half _WindSpeed;
            half _WindStrength;
        CBUFFER_END

        half Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float3 ApplyWind(float3 positionOS, float3 positionWS)
        {
        #if defined(_WIND_ON)
            half heightMask = saturate(positionOS.y);
            half sway = sin(_Time.y * _WindSpeed + positionWS.x * 0.5 + positionWS.z * 0.5);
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
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half4  color      : COLOR;
                half   fogFactor  : TEXCOORD3;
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

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                half dissolveEdge = 0.0h;
                if (_DissolveAmount > 0.001h)
                {
                    half noise = Hash21(floor(IN.positionWS.xz * _DissolveScale));
                    clip(noise - _DissolveAmount);
                    dissolveEdge = step(noise - _DissolveAmount, 0.08h);
                }

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor * IN.color;
                half3 normalWS = normalize(IN.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndl = dot(normalWS, mainLight.direction) * 0.5h + 0.5h;
                half cel = smoothstep(_ShadowThreshold - _ShadowSmooth, _ShadowThreshold + _ShadowSmooth, ndl * mainLight.shadowAttenuation);

                half3 ambient = SampleSH(normalWS) * 0.45h;
                half3 lighting = lerp(_ShadowColor.rgb, mainLight.color, cel) + ambient;
                half3 finalColor = albedo.rgb * lighting;

                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
                finalColor += _RimColor.rgb * (fresnel * _RimColor.a);

                finalColor += _ChargeColor.rgb * (_ChargeGlow * (0.35h + fresnel));
                finalColor = lerp(finalColor, _DissolveEdgeColor.rgb, dissolveEdge);
                finalColor = lerp(finalColor, _HitFlashColor.rgb, _HitFlash);

                finalColor = MixFog(finalColor, IN.fogFactor);
                return half4(finalColor, 1.0h);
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

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                if (_DissolveAmount > 0.001h)
                {
                    half noise = Hash21(floor(IN.positionWS.xz * _DissolveScale));
                    clip(noise - _DissolveAmount);
                }
                return 0;
            }
            ENDHLSL
        }
    }
}
