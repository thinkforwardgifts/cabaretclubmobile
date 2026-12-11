Shader "CabaretClub/URP/AnimeEnv"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0.0, 2.0)) = 1.0
        _ShadowTint("Anime Shadow Tint", Color) = (0.46, 0.28, 0.52, 1)
        _ShadowThreshold("Cel Threshold", Range(-0.5, 0.5)) = 0.02
        _ShadowSmooth("Cel Feathering", Range(0.01, 0.45)) = 0.16
        _RimColor("Warm Club Rim Color", Color) = (1.0, 0.78, 0.46, 1)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimStrength("Rim Strength", Range(0.0, 1.5)) = 0.34
        _SpecColor("Specular Color", Color) = (1.0, 0.90, 0.72, 1)
        _SpecStrength("Anime Specular Strength", Range(0.0, 1.5)) = 0.28
        _SpecSmooth("Specular Tightness", Range(4.0, 96.0)) = 36.0
        _CoatStrength("Clearcoat Strength", Range(0.0, 1.0)) = 0.22
        _CoatSmooth("Clearcoat Tightness", Range(16.0, 160.0)) = 84.0
        _AmbientLift("Anime Ambient Lift", Color) = (0.24, 0.14, 0.28, 1)
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionMap("Emission Map", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        // Shared CBUFFER across ForwardLit, ShadowCaster, and DepthOnly for 100% URP SRP Batcher compatibility
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);
        TEXTURE2D(_EmissionMap);
        SAMPLER(sampler_EmissionMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _EmissionMap_ST;
            half4  _BaseColor;
            half   _BumpScale;
            half4  _ShadowTint;
            half   _ShadowThreshold;
            half   _ShadowSmooth;
            half4  _RimColor;
            half   _RimPower;
            half   _RimStrength;
            half4  _SpecColor;
            half   _SpecStrength;
            half   _SpecSmooth;
            half   _CoatStrength;
            half   _CoatSmooth;
            half4  _AmbientLift;
            half4  _EmissionColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                half4  color      : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs  = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS   = NormalizeNormalPerVertex(normInputs.normalWS);
                real sign = IN.tangentOS.w * GetOddNegativeScale();
                OUT.tangentWS  = float4(NormalizeNormalPerVertex(normInputs.tangentWS), sign);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                OUT.color      = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half3 vCol = dot(IN.color.rgb, half3(1, 1, 1)) > 0.01 ? IN.color.rgb : half3(1, 1, 1);
                half3 albedo = texCol.rgb * _BaseColor.rgb * vCol;

                float3 geomN = normalize(IN.normalWS);
                float3 T = normalize(IN.tangentWS.xyz);
                float3 B = cross(geomN, T) * IN.tangentWS.w;
                half3 tangentN = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3 N = normalize(T * tangentN.x + B * tangentN.y + geomN * tangentN.z);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Soft 2-band stylized anime cel ramp with rich royal-plum cabaret shadow tint
                Light mainLight = GetMainLight();
                half NdotL = (half)dot(N, mainLight.direction);
                half cel = smoothstep(_ShadowThreshold - _ShadowSmooth, _ShadowThreshold + _ShadowSmooth, NdotL);
                half3 litCol = lerp(albedo * _ShadowTint.rgb, albedo * (half3)mainLight.color, cel);

                // Warm cabaret practical booth/bar/stage point lights
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addL = GetAdditionalLight(i, IN.positionWS);
                    half aWrap = saturate((half)dot(N, addL.direction) * 0.5h + 0.5h);
                    half atten = saturate((half)addL.distanceAttenuation);
                    atten *= smoothstep(0.0h, 0.25h, atten);
                    litCol += albedo * (half3)addL.color * (atten * aWrap * 0.42h);
                }
                #endif

                // Glossy leather / marble / brass specular highlight + Clearcoat glaze
                float3 H = normalize(mainLight.direction + V);
                half NdotH = saturate((half)dot(N, H));
                half spec = pow(NdotH, _SpecSmooth) * (_SpecStrength * cel);
                half coat = pow(NdotH, _CoatSmooth) * _CoatStrength;
                litCol += spec * _SpecColor.rgb * (half3)mainLight.color + coat * (half3)mainLight.color;

                // Subtle colored Fresnel rim light for crisp silhouette separation
                half fresnel = pow(1.0h - saturate((half)dot(N, V)), _RimPower);
                litCol += _RimColor.rgb * (fresnel * _RimStrength);

                // Midnight-plum ambient fill + emissives (feeds URP Bloom)
                litCol += albedo * _AmbientLift.rgb;
                litCol += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb * _EmissionColor.rgb;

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
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDir));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
