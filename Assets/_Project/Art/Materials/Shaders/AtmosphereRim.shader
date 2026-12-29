Shader "StrikeZero/AtmosphereRim"
{
    Properties
    {
        _GlowColor("Atmosphere Glow", Color) = (0.22, 0.74, 0.97, 1)
        _DeepColor("Deep Rayleigh", Color) = (0.11, 0.31, 0.85, 1)
        _SunDir("Sun Direction", Vector) = (0.55, 0.50, 0.65, 0)
        _RimPower("Rim Power", Range(1.5, 6.0)) = 3.4
        _Intensity("Intensity", Float) = 1.5
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Front

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GlowColor;
                float4 _DeepColor;
                float4 _SunDir;
                float _RimPower;
                float _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 posWS : TEXCOORD1; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vp = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = vp.positionCS;
                OUT.posWS = vp.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                half rim = pow(saturate(1.0 - max(dot(-N, V), 0.0)), _RimPower);
                half sun = smoothstep(-0.35, 0.65, dot(-N, normalize(_SunDir.xyz)));
                half3 col = lerp(_DeepColor.rgb, _GlowColor.rgb, 0.6 + 0.4 * sun) * _Intensity;
                return half4(col, rim * (0.28 + 0.72 * sun));
            }
            ENDHLSL
        }
    }
}
