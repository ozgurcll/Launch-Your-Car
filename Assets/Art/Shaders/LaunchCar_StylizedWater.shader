Shader "LaunchCar/StylizedWater"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.36, 0.89, 1.0, 1)
        _DeepColor("Deep Color", Color) = (0.20, 0.72, 0.94, 1)
        _WaveScale("Wave Scale", Float) = 0.08
        _WaveSpeed("Wave Speed", Float) = 0.8
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "WaterUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half _WaveScale;
                half _WaveSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half   fogFactor  : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float w1 = sin(IN.positionWS.x * _WaveScale + _Time.y * _WaveSpeed);
                float w2 = cos(IN.positionWS.z * _WaveScale * 0.7 - _Time.y * _WaveSpeed * 0.8);
                half band = step(0.25h, (w1 + w2) * 0.5h);
                half3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, band);
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
