Shader "CabaretClub/URP/AnimeToon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint("Soft Shadow Tint", Color) = (0.78, 0.66, 0.70, 1)
        _ShadowThreshold("Cel Threshold", Range(-0.5, 0.5)) = 0.05
        _ShadowSmooth("Cel Feathering", Range(0.01, 0.45)) = 0.16
        _RimColor("Warm Club Rim Color", Color) = (1.0, 0.82, 0.52, 1)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimStrength("Rim Strength", Range(0.0, 1.5)) = 0.45
        _SpecStrength("Anime Specular Strength", Range(0.0, 1.0)) = 0.14
        _SpecSmooth("Specular Tightness", Range(4.0, 64.0)) = 24.0
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _ShadowTint;
                half   _ShadowThreshold;
                half   _ShadowSmooth;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half   _SpecStrength;
                half   _SpecSmooth;
                half   _Cutoff;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs  = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                clip(texCol.a - _Cutoff);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                float3 N = normalize(IN.normalWS) * (IS_FRONT_VFACE(facing, 1.0, -1.0));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Main directional / club key light with soft anime cel ramp (NEVER harsh plastic or black mud!)
                Light mainLight = GetMainLight();
                half NdotL = dot(N, normalize(mainLight.direction));
                half cel = smoothstep(_ShadowThreshold - _ShadowSmooth, _ShadowThreshold + _ShadowSmooth, NdotL);
                half3 litCol = lerp(albedo * _ShadowTint.rgb, albedo * mainLight.color, cel);

                // Warm cabaret practical booth point lights (soft-clamped so overlapping stage/portrait lights NEVER blow out white!)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                half3 addAccum = half3(0.0, 0.0, 0.0);
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addL = GetAdditionalLight(i, IN.positionWS);
                    half aNdotL = dot(N, normalize(addL.direction));
                    half aCel = smoothstep(-0.1, 0.35, aNdotL);
                    half atten = saturate(addL.distanceAttenuation);
                    atten *= smoothstep(0.0, 0.25, atten); // Zero-popping smooth edge fade
                    addAccum += albedo * addL.color * (atten * aCel * 0.48);
                }
                litCol += min(addAccum, albedo * 0.58);
                #endif

                // Subtle anime specular highlight (hair / satin sheen)
                float3 H = normalize(normalize(mainLight.direction) + V);
                half spec = pow(saturate(dot(N, H)), _SpecSmooth) * _SpecStrength * cel;
                litCol += min(spec * mainLight.color, half3(0.35, 0.32, 0.30));

                // Warm golden club Fresnel rim light (matching our 2D Persona-style benchmarks!)
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                litCol += _RimColor.rgb * (fresnel * _RimStrength);

                // Soft ambient lift so faces stay luminous and clean inside the dim cabaret club
                litCol += albedo * half3(0.16, 0.13, 0.15);

                // Gentle shoulder cap so pure-white dresses retain clean anime cel contours under ACES bloom
                litCol = min(litCol, half3(1.18, 1.15, 1.16));

                litCol = MixFog(litCol, IN.fogFactor);
                return half4(litCol, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
