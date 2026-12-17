Shader "LaunchCar/SkyGradient"
{
    Properties
    {
        _TopColor("Zenith Sky Color", Color) = (0.16, 0.56, 0.94, 1)
        _MidColor("Mid Sky Color", Color) = (0.45, 0.80, 0.98, 1)
        _HorizonColor("Horizon Glow Color", Color) = (0.88, 0.96, 1.0, 1)
        _SunColor("Sun Disc Color", Color) = (1.0, 0.96, 0.82, 1)
        _SunDir("Sun Direction", Vector) = (0.35, 0.45, 0.82, 0)
        _SunSize("Sun Halo Power", Float) = 32.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor;
                float4 _MidColor;
                float4 _HorizonColor;
                float4 _SunColor;
                float4 _SunDir;
                float _SunSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                float h = saturate(dir.y);
                float3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.28, h));
                sky = lerp(sky, _TopColor.rgb, smoothstep(0.22, 0.85, h));

                float sunDot = saturate(dot(dir, normalize(_SunDir.xyz)));
                float sunHalo = pow(sunDot, _SunSize) * 0.45 + smoothstep(0.996, 0.999, sunDot);
                sky = lerp(sky, _SunColor.rgb, saturate(sunHalo));
                return float4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
