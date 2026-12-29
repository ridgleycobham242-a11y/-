Shader "StrikeZero/MechaOutline"
{
    Properties
    {
        _OutlineColor("Outline Color", Color) = (0.04, 0.08, 0.16, 1)
        _OutlineWidth("Outline Width", Range(0.0, 0.02)) = 0.0055
        _DistanceScale("Distance Scale", Range(0.0, 0.05)) = 0.012
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "SinglePassOutline"
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _OutlineWidth;
                float _DistanceScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float dist = distance(_WorldSpaceCameraPos, posWS);
                float width = clamp(_OutlineWidth + dist * _DistanceScale * 0.02, 0.002, 0.024);
                float3 extruded = IN.positionOS.xyz + normalize(IN.normalOS) * width;
                OUT.positionCS = TransformObjectToHClip(extruded);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
