Shader "StrikeZero/BeamVolume"
{
    Properties
    {
        [HDR] _BeamColor("Beam Color", Color) = (0.14, 0.78, 0.37, 1)
        _Intensity("HDR Intensity", Float) = 2.6
        _Opacity("Opacity", Range(0,1)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;
                float _Intensity;
                float _Opacity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half radial = saturate(1.0 - abs(IN.uv.y - 0.5) * 2.0);
                half tipFade = smoothstep(0.0, 0.14, IN.uv.x) * (1.0 - smoothstep(0.86, 1.0, IN.uv.x));
                half3 core = lerp(_BeamColor.rgb * _Intensity, half3(1,1,1) * (_Intensity * 0.95), pow(radial, 2.4));
                half a = pow(radial, 0.7) * tipFade * _Opacity;
                return half4(core * a, a);
            }
            ENDHLSL
        }
    }
}
