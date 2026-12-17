Shader "LaunchCar/FestivalRoad"
{
    Properties
    {
        _RoadColor("Road Center Color", Color) = (0.20, 0.24, 0.30, 1)
        _RoadEdgeColor("Road Shoulder Color", Color) = (0.25, 0.29, 0.36, 1)
        _TerrainColor("Side Terrain Color", Color) = (0.43, 0.83, 0.23, 1)
        _CliffColor("Slope / Cliff Color", Color) = (0.61, 0.42, 0.25, 1)
        _StripeColor("Center Dash Color", Color) = (0.96, 0.98, 1.0, 1)
        _CurbColorA("Curb Color A", Color) = (0.90, 0.22, 0.27, 1)
        _CurbColorB("Curb Color B", Color) = (0.97, 0.98, 1.0, 1)
        _RoadHalfWidth("Road Half Width (m)", Float) = 10.5
        _CurbWidth("Curb Width (m)", Float) = 0.85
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

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _RoadColor;
                float4 _RoadEdgeColor;
                float4 _TerrainColor;
                float4 _CliffColor;
                float4 _StripeColor;
                float4 _CurbColorA;
                float4 _CurbColorB;
                float _RoadHalfWidth;
                float _CurbWidth;
                float4 _ShadowColor;
            CBUFFER_END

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

                float ax = abs(IN.positionWS.x);
                float z = IN.positionWS.z;

                float trackShade = smoothstep(2.0, 6.5, ax);
                float3 roadCol = lerp(_RoadColor.rgb, _RoadEdgeColor.rgb, trackShade * 0.5);

                float dash = step(0.45, frac(z * 0.08));
                float centerLine = step(ax, 0.22) * dash;
                float sideLane = step(abs(ax - (_RoadHalfWidth - 0.55)), 0.16);
                roadCol = lerp(roadCol, _StripeColor.rgb, saturate(centerLine + sideLane * 0.85));

                float isCurb = step(_RoadHalfWidth, ax) * step(ax, _RoadHalfWidth + _CurbWidth);
                float curbAlt = step(0.5, frac(z * 0.25));
                float3 curbCol = lerp(_CurbColorA.rgb, _CurbColorB.rgb, curbAlt);

                float checker = step(0.5, frac((floor(IN.positionWS.x * 0.12) + floor(z * 0.12)) * 0.5));
                float3 terrCol = _TerrainColor.rgb * lerp(0.95, 1.03, checker);

                float isRoad = step(ax, _RoadHalfWidth);
                float3 topCol = lerp(terrCol, roadCol, isRoad);
                topCol = lerp(topCol, curbCol, isCurb);

                float3 baseCol = lerp(_CliffColor.rgb, topCol, isTop);

                Light mainLight = GetMainLight();
                float ndl = dot(n, mainLight.direction) * 0.5 + 0.5;
                float cel = smoothstep(0.38, 0.48, ndl);
                float3 ambient = SampleSH(n) * 0.42;
                float3 col = baseCol * (lerp(_ShadowColor.rgb, mainLight.color, cel) + ambient);

                col = MixFog(col, IN.fogFactor);
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
