Shader "CabaretClub/URP/AnimeEnv"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint("Anime Shadow Tint", Color) = (0.42, 0.28, 0.38, 1)
        _ShadowThreshold("Cel Threshold", Range(-0.5, 0.5)) = 0.02
        _ShadowSmooth("Cel Feathering", Range(0.01, 0.45)) = 0.14
        _RimColor("Warm Club Rim Color", Color) = (1.0, 0.78, 0.48, 1)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 3.5
        _RimStrength("Rim Strength", Range(0.0, 1.5)) = 0.25
        _SpecColor("Specular Color", Color) = (1.0, 0.92, 0.78, 1)
        _SpecStrength("Anime Specular Strength", Range(0.0, 1.5)) = 0.18
        _SpecSmooth("Specular Tightness", Range(4.0, 96.0)) = 32.0
        _AmbientLift("Anime Ambient Lift", Color) = (0.16, 0.10, 0.15, 1)
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionMap("Emission Map", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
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
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _EmissionMap_ST;
                half4  _BaseColor;
                half4  _ShadowTint;
                half   _ShadowThreshold;
                half   _ShadowSmooth;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half4  _SpecColor;
                half   _SpecStrength;
                half   _SpecSmooth;
                half4  _AmbientLift;
                half4  _EmissionColor;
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

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 albedo = texCol.rgb * _BaseColor.rgb;

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Soft 2-band stylized anime cel ramp with colored cabaret shadow tint
                Light mainLight = GetMainLight();
                half NdotL = dot(N, normalize(mainLight.direction));
                half cel = smoothstep(_ShadowThreshold - _ShadowSmooth, _ShadowThreshold + _ShadowSmooth, NdotL);
                half3 litCol = lerp(albedo * _ShadowTint.rgb, albedo * mainLight.color, cel);

                // Warm cabaret practical booth/bar/stage point lights with stylized cel pools
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addL = GetAdditionalLight(i, IN.positionWS);
                    half aNdotL = dot(N, normalize(addL.direction));
                    half aCel = smoothstep(-0.15, 0.38, aNdotL);
                    half atten = saturate(addL.distanceAttenuation);
                    litCol += albedo * addL.color * (atten * aCel * 0.65);

                    // Crisp stylized anime highlight from nearby booth lamps on marble/gold/glass
                    float3 aH = normalize(normalize(addL.direction) + V);
                    half aSpecRaw = pow(saturate(dot(N, aH)), _SpecSmooth);
                    half aSpec = smoothstep(0.35, 0.58, aSpecRaw) * _SpecStrength * atten * 0.55;
                    litCol += aSpec * _SpecColor.rgb * addL.color;
                }
                #endif

                // Main stylized stepped anime specular band (clean gloss on gold/marble/velvet)
                float3 H = normalize(normalize(mainLight.direction) + V);
                half specRaw = pow(saturate(dot(N, H)), _SpecSmooth);
                half spec = smoothstep(0.35, 0.55, specRaw) * _SpecStrength * cel;
                litCol += spec * _SpecColor.rgb * mainLight.color;

                // Subtle colored Fresnel rim light for crisp anime silhouette separation
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                litCol += _RimColor.rgb * (fresnel * _RimStrength);

                // Warm cabaret plum-tinted ambient fill (keeps shadows colorful, never dead black)
                litCol += albedo * _AmbientLift.rgb;

                // Preserve glowing lamps, neon strips, and trophy case emissives
                half3 emTex = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb;
                litCol += emTex * _EmissionColor.rgb;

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
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
