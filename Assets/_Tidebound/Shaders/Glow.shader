// Night glow: soft round light added on top of the scene. Invisible by day (global _TideGlow = 0).
// uv0 = quad corner (-1..1), uv1 = (radius, pull towards camera) for camera-facing halos.
Shader "Tidebound/Glow"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Billboard ("Face Camera", Float) = 0
        // 1 = add light, 2 = brighten what is underneath (DstColor).
        _SrcBlend ("Source Blend", Float) = 1
        // 1 = rectangle with soft edges, brighter towards the top (lit water in a tank, LED strips).
        _Box ("Box Shaped", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Billboard;
                float _SrcBlend;
                float _Box;
            CBUFFER_END

            float _TideGlow;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 corner : TEXCOORD0;
                float2 size : TEXCOORD1;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                float phase : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                if (_Billboard > 0.5)
                {
                    float3 positionVS = TransformWorldToView(positionWS);
                    positionVS.xy += input.corner * input.size.x;
                    positionVS.z += input.size.y;
                    output.positionCS = TransformWViewToHClip(positionVS);
                }
                else
                {
                    output.positionCS = TransformWorldToHClip(positionWS);
                }

                output.corner = input.corner;
                output.phase = positionWS.x * 1.7 + positionWS.z * 0.9;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float falloff = saturate(1.0 - dot(input.corner, input.corner));
                falloff *= falloff;
                if (_Box > 0.5)
                {
                    float2 c2 = input.corner * input.corner;
                    float2 edge = saturate(1.0 - c2 * c2 * c2);
                    falloff = edge.x * edge.y * lerp(0.6, 1.0, input.corner.y * 0.5 + 0.5);
                }

                float flicker = 0.94 + 0.06 * sin(_Time.y * 3.1 + input.phase);
                half3 light = _Color.rgb * input.color.rgb * (input.color.a * falloff * flicker * _TideGlow);
                return half4(light, 1.0);
            }
            ENDHLSL
        }
    }
}
