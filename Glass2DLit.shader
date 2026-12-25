Shader "OneBadDude/Glass 2D Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Glass Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Glass Tint", Color) = (0.51, 0.80, 0.84, 0.27)
        _ShineStrength("2D Light Shine", Range(0, 2)) = 0.6
        _ShineThreshold("Shine Threshold", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Name "Glass2D"
            Tags { "LightMode" = "Universal2D" }
            Blend One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex GlassVertex
            #pragma fragment GlassFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            #if USE_SHAPE_LIGHT_TYPE_0
                SHAPE_LIGHT(0)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_1
                SHAPE_LIGHT(1)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_2
                SHAPE_LIGHT(2)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_3
                SHAPE_LIGHT(3)
            #endif

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _ShineStrength;
                half _ShineThreshold;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 lightingUV : TEXCOORD1;
            };

            Varyings GlassVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.lightingUV = ComputeScreenPos(output.positionCS / output.positionCS.w).xy;
                return output;
            }

            half4 GlassFragment(Varyings input) : SV_Target
            {
                half4 glass = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 shine = 0;

                #if USE_SHAPE_LIGHT_TYPE_0 || USE_SHAPE_LIGHT_TYPE_1 || USE_SHAPE_LIGHT_TYPE_2 || USE_SHAPE_LIGHT_TYPE_3
                    SurfaceData2D surface = (SurfaceData2D)0;
                    surface.albedo = 1;
                    surface.alpha = 1;
                    surface.mask = 1;

                    InputData2D lighting = (InputData2D)0;
                    lighting.uv = input.uv;
                    lighting.lightingUV = input.lightingUV;

                    half3 light = CombinedShapeLightShared(surface, lighting).rgb;
                    half peak = max(light.r, max(light.g, light.b));
                    half highlight = smoothstep(_ShineThreshold, _ShineThreshold + 0.5h, peak);
                    shine = light * (highlight * _ShineStrength * glass.a);
                #endif

                return half4(glass.rgb * glass.a + shine, glass.a);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ForwardLit"
    }
}
