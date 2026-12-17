Shader "LaunchCar/ChunkBlocky"
{
    Properties
    {
        _StudMask("Stud Mask", 2D) = "white" {}
        _TopColor("Top Biome Color", Color) = (0.494, 0.902, 0.200, 1)
        _CliffColor("Cliff Biome Color", Color) = (0.714, 0.467, 0.259, 1)
        _StudTiling("Stud World Tiling", Float) = 0.65
        _StudStrength("Stud Strength", Range(0, 1)) = 0.65
        _ShadowColor("Shadow Tint", Color) = (0.58, 0.68, 0.82, 1)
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

        TEXTURE2D(_StudMask);
        SAMPLER(sampler_StudMask);

        CBUFFER_START(UnityPerMaterial)
            float4 _StudMask_ST;
            float4 _TopColor;
            float4 _CliffColor;
            float _StudTiling;
            float _StudStrength;
            float4 _ShadowColor;
        CBUFFER_END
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 n = normalize(IN.normalWS);
                float isTop = step(0.65, n.y);

                float2 uvTop = IN.positionWS.xz * _StudTiling;
                float2 uvSide = float2(IN.positionWS.z + IN.positionWS.x, IN.positionWS.y) * _StudTiling;
                float stud = SAMPLE_TEXTURE2D(_StudMask, sampler_StudMask, lerp(uvSide, uvTop, isTop)).r;
                stud = lerp(1.0, stud, _StudStrength);

                float3 baseCol = lerp(_CliffColor.rgb, _TopColor.rgb, isTop) * stud;

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = dot(n, mainLight.direction) * 0.5 + 0.5;
                float cel = smoothstep(0.38, 0.46, ndl * mainLight.shadowAttenuation);

                float3 ambient = SampleSH(n) * 0.45;
                float3 col = baseCol * (lerp(_ShadowColor.rgb, mainLight.color, cel) + ambient);
                col = MixFog(col, IN.fogFactor);
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
