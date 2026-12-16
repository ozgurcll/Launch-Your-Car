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
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _SunColor;
                float4 _SunDir;
                half _SunSize;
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

            half4 frag(Varyings IN) : SV_Target
            {
                half3 dir = normalize((half3)IN.dirWS);
                half h = saturate(dir.y);
                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0h, 0.28h, h));
                sky = lerp(sky, _TopColor.rgb, smoothstep(0.22h, 0.85h, h));

                half sunDot = saturate(dot(dir, normalize((half3)_SunDir.xyz)));
                half sunHalo = pow(sunDot, _SunSize) * 0.45h + smoothstep(0.996h, 0.999h, sunDot);
                sky = lerp(sky, _SunColor.rgb, saturate(sunHalo));
                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
