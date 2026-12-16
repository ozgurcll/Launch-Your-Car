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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RoadColor;
                half4 _RoadEdgeColor;
                half4 _TerrainColor;
                half4 _CliffColor;
                half4 _StripeColor;
                half4 _CurbColorA;
                half4 _CurbColorB;
                half _RoadHalfWidth;
                half _CurbWidth;
                half4 _ShadowColor;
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
                half3  normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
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

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 n = normalize(IN.normalWS);
                half isTop = step(0.65h, n.y);

                float ax = abs(IN.positionWS.x);
                float z = IN.positionWS.z;

                // Subtle road asphalt/dirt band + subtle tire-track shading
                half trackShade = smoothstep(2.0h, 6.5h, (half)ax);
                half3 roadCol = lerp(_RoadColor.rgb, _RoadEdgeColor.rgb, trackShade * 0.5h);

                // Dashed center & dual lane speed lines (strong leading lines!)
                half dash = step(0.45h, frac(z * 0.08));
                half centerLine = step((half)ax, 0.22h) * dash;
                half sideLane = step(abs((half)ax - (_RoadHalfWidth - 0.55h)), 0.16h);
                roadCol = lerp(roadCol, _StripeColor.rgb, saturate(centerLine + sideLane * 0.85h));

                // Red-white (or biome) racing curbs along road edges
                half isCurb = step(_RoadHalfWidth, (half)ax) * step((half)ax, _RoadHalfWidth + _CurbWidth);
                half curbAlt = step(0.5h, frac(z * 0.25));
                half3 curbCol = lerp(_CurbColorA.rgb, _CurbColorB.rgb, curbAlt);

                // Side terrain with subtle world-space low-poly color variation
                half checker = step(0.5h, frac((floor(IN.positionWS.x * 0.12) + floor(z * 0.12)) * 0.5));
                half3 terrCol = _TerrainColor.rgb * lerp(0.95h, 1.03h, checker);

                half isRoad = step((half)ax, _RoadHalfWidth);
                half3 topCol = lerp(terrCol, roadCol, isRoad);
                topCol = lerp(topCol, curbCol, isCurb);

                half3 baseCol = lerp(_CliffColor.rgb, topCol, isTop);

                // Crisp stylized cel lighting (no shadow map needed on mobile)
                Light mainLight = GetMainLight();
                half ndl = dot(n, mainLight.direction) * 0.5h + 0.5h;
                half cel = smoothstep(0.38h, 0.48h, ndl);
                half3 ambient = SampleSH(n) * 0.42h;
                half3 col = baseCol * (lerp(_ShadowColor.rgb, mainLight.color, cel) + ambient);

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
