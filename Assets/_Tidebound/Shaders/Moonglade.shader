// Moonlight shimmering on the water (yakamoz): short bright dashes that twinkle, inside a soft path under the moon.
// uv.x across the path (0..1), uv.y from the horizon (0) towards the viewer (1).
Shader "Tidebound/Moonglade"
{
    Properties
    {
        _Color ("Color", Color) = (0.78, 0.88, 1.0, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-90" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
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
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float across = input.uv.x * 2.0 - 1.0;
                float column = saturate(1.0 - across * across);

                // Rows of dashes, each row drifting; a dash lights up and fades.
                float row = input.positionWS.z * 2.4;
                float shift = Hash(float2(floor(row), 3.0)) * 5.0 + sin(_Time.y * 0.7 + floor(row)) * 0.6;
                float cell = input.positionWS.x * 1.7 + shift;
                float2 id = float2(floor(cell), floor(row));
                float seed = Hash(id);
                float twinkle = saturate(sin(_Time.y * (1.2 + seed * 1.8) + seed * 40.0) * 0.75 + 0.45);
                float2 local = frac(float2(cell, row)) - 0.5;
                float dash = saturate(1.0 - abs(local.x) * 2.2) * saturate(1.0 - abs(local.y) * 3.4);
                float sparkle = step(0.42, seed) * dash * twinkle;

                float near = saturate(1.0 - input.uv.y);
                float light = column * (0.14 * column * near + sparkle * 2.4) * smoothstep(0.0, 0.02, input.uv.y) * lerp(1.0, 0.55, input.uv.y);
                return half4(_Color.rgb * (light * saturate(_TideGlow) * saturate(_SkyFade)), 1.0);
            }
            ENDHLSL
        }
    }
}
