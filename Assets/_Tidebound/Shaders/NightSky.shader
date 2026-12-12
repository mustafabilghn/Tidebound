// Night sky curtain behind the aquarium island: dark blue gradient that ends in a horizon line on the sea.
// Visible only at night (global _TideGlow) and in the hall view (_SkyFade).
Shader "Tidebound/NightSky"
{
    Properties
    {
        _Top ("Top", Color) = (0.016, 0.030, 0.085, 1)
        _Low ("Horizon", Color) = (0.085, 0.160, 0.340, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Low;
            CBUFFER_END

            float _TideGlow;
            float _SkyFade;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float up = saturate(input.uv.y);
                half3 color = lerp(_Low.rgb, _Top.rgb, saturate(up * 1.6));
                // Thin bright line where the sea meets the sky; below it the curtain fades into the water.
                float line0 = saturate(1.0 - abs(input.uv.y - 0.008) * 70.0);
                color += half3(0.10, 0.19, 0.32) * line0;
                float alpha = smoothstep(-0.11, 0.0, input.uv.y);
                return half4(color, alpha * saturate(_TideGlow) * saturate(_SkyFade));
            }
            ENDHLSL
        }
    }
}
