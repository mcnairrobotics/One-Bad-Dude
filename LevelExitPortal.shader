Shader "OneBadDude/Level Exit Portal"
{
    Properties
    {
        _RimColor ("Rim Color", Color) = (0.57, 0.20, 1, 1)
        _AccentColor ("Accent Color", Color) = (0.30, 0.95, 1, 1)
        _Distortion ("Distortion", Range(0, 0.05)) = 0.018
        _SpinSpeed ("Spin Speed", Range(-6, 6)) = 1.8
        [HideInInspector] _PortalLayerImage ("Layer Capture", 2D) = "black" {}
        [HideInInspector] _PortalCaptureWeight ("Capture Ready", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_PortalLayerImage);
            SAMPLER(sampler_PortalLayerImage);
            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor;
                half4 _AccentColor;
                float _Distortion;
                float _SpinSpeed;
                float _PortalCaptureWeight;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screen : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.screen = ComputeScreenPos(output.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                float time = _Time.y * _SpinSpeed;
                float angle = atan2(p.y, p.x + 0.00001);
                float arms = 0.5 + 0.5 * sin(angle * 5.0 - radius * 14.0 - time * 2.0);
                float filaments = pow(0.5 + 0.5 * sin(angle * 13.0 - radius * 31.0 - time * 3.0), 5.0);
                float rimRadius = 0.81 + 0.025 * sin(angle * 7.0 - time * 3.0);
                float rim = exp(-abs(radius - rimRadius) * 34.0);
                float glow = exp(-abs(radius - rimRadius) * 12.0);
                float core = 1.0 - smoothstep(0.45, 0.79, radius);
                float edge = 1.0 - smoothstep(0.85, 1.0, radius);

                float2 screen = input.screen.xy / input.screen.w;
                float2 warp = float2(-p.y, p.x) * (0.6 + 0.4 * sin(radius * 18.0 - time * 2.0));
                half4 sampleColor = SAMPLE_TEXTURE2D(_PortalLayerImage, sampler_PortalLayerImage,
                    saturate(screen + warp * _Distortion * core)) * (core * _PortalCaptureWeight);

                half3 rimColor = lerp(_RimColor.rgb, _AccentColor.rgb, saturate(arms * 0.65 + filaments * 0.35));
                half alpha = saturate(rim * 0.86 + glow * 0.29 + core * (0.12 + 0.14 * arms)) * edge;
                half3 color = (_RimColor.rgb * core * (0.09 + filaments * 0.10)
                    + rimColor * (rim * 1.08 + glow * 0.24)) * edge;
                return half4(color + sampleColor.rgb * (1.0 - alpha),
                    alpha + sampleColor.a * (1.0 - alpha));
            }
            ENDHLSL
        }
    }
}
