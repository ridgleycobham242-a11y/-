Shader "StrikeZero/MechaURPToon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 1.0
        _MetallicGlossMap("Metallic Gloss Map", 2D) = "white" {}
        _Metallic("Metallic", Range(0,1)) = 0.25
        _Smoothness("Smoothness", Range(0,1)) = 0.45
        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0,1)
        _EmissionMap("Emission Map", 2D) = "black" {}

        [Header(RG Cel Shading and Earthshine)]
        _ShadowColor("Shadow Cosmic Blue", Color) = (0.086, 0.133, 0.267, 1)
        _PenumbraColor("Penumbra Cyan", Color) = (0.173, 0.298, 0.494, 1)
        _EarthshineColor("Earthshine Cyan", Color) = (0.220, 0.741, 0.973, 1)
        _EarthshineStrength("Earthshine Strength", Range(0,1)) = 0.24

        [Header(Dynamic Combat Uniforms via MaterialPropertyBlock)]
        _PsDeactivated("PS Deactivated Greyscale", Range(0,1)) = 0.0
        _HitFlash("Hit White Flash", Range(0,1)) = 0.0
        _RimColor("Rim Color", Color) = (0.729, 0.902, 0.992, 1)
        _RimPower("Rim Power", Range(1,6)) = 3.0
        _RimStrength("Rim Strength", Range(0,2)) = 0.55
        _CloakAmount("Mirage Colloid Cloak", Range(0,1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _BumpScale;
                float _Metallic;
                float _Smoothness;
                float4 _EmissionColor;
                float4 _ShadowColor;
                float4 _PenumbraColor;
                float4 _EarthshineColor;
                float _EarthshineStrength;
                float _PsDeactivated;
                float _HitFlash;
                float4 _RimColor;
                float _RimPower;
                float _RimStrength;
                float _CloakAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = float4(normInputs.tangentWS, IN.tangentOS.w);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Preserve 100% original .glb PBR maps!
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                half3 bitangentWS = cross(IN.normalWS, IN.tangentWS.xyz) * IN.tangentWS.w;
                half3 N = normalize(mul(normalTS, half3x3(IN.tangentWS.xyz, bitangentWS, IN.normalWS)));
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half NdotL = dot(N, mainLight.direction) * mainLight.shadowAttenuation;

                // Crisp 3-band RG cel shading
                half litBand = smoothstep(0.08, 0.14, NdotL);
                half midBand = smoothstep(-0.24, -0.18, NdotL);
                half penumbra = smoothstep(-0.02, 0.08, NdotL) * (1.0 - smoothstep(0.08, 0.18, NdotL));

                half3 baseRgb = baseSample.rgb;
                half3 shadowTint = lerp(_ShadowColor.rgb, baseRgb * 0.52, 0.55);
                half3 color = lerp(shadowTint, lerp(baseRgb * 0.80, baseRgb, litBand), midBand);
                color = lerp(color, _PenumbraColor.rgb * 0.9, penumbra * 0.30);

                // Lower-hemisphere Earthshine cyan bounce
                half earthFactor = saturate(-N.y * 0.5 + 0.5) * (1.0 - litBand * 0.5);
                color += _EarthshineColor.rgb * earthFactor * _EarthshineStrength;

                // Controlled anime specular chip using MetallicGlossMap
                half4 mg = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, IN.uv);
                half gloss = saturate(mg.a * _Smoothness);
                half3 H = normalize(mainLight.direction + V);
                half spec = step(lerp(0.95, 0.88, gloss), dot(N, H)) * litBand;
                color += half3(0.24, 0.26, 0.30) * spec * (0.4 + 0.6 * mg.r * _Metallic);

                // Rim light (cool white normal / amber gold during SEED Burst)
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                color += _RimColor.rgb * fresnel * _RimStrength * (0.45 + 0.55 * litBand);

                // Original emission map
                color += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb * _EmissionColor.rgb;

                // Phase Shift power-down greyscale desaturation
                half luma = dot(color, half3(0.299, 0.587, 0.114));
                color = lerp(color, half3(luma * 0.78, luma * 0.79, luma * 0.82), _PsDeactivated);

                // Mirage Colloid stealth scanline effect (Blitz boss)
                if (_CloakAmount > 0.01)
                {
                    half scan = 0.5 + 0.5 * sin(IN.positionWS.y * 42.0 - _Time.y * 12.0);
                    half3 cloakCol = lerp(half3(0.08, 0.10, 0.18), half3(0.95, 0.18, 0.22), fresnel * 0.85 + scan * 0.15);
                    color = lerp(color, cloakCol, _CloakAmount * 0.85);
                }

                // Soft clamped hit flash (never blows out into full-screen bloom whiteout!)
                color = lerp(color, half3(0.94, 0.97, 1.0), saturate(_HitFlash * 0.65));

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
