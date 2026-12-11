Shader "CabaretClub/URP/AnimeToon"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Strength", Range(0.0, 2.0)) = 1.0
        _ShadowTint("Soft Shadow Tint", Color) = (0.64, 0.46, 0.64, 1)
        _ShadowThreshold("Cel Threshold", Range(-0.5, 0.5)) = 0.04
        _ShadowSmooth("Cel Feathering", Range(0.01, 0.45)) = 0.14
        _RimColor("Warm Club Rim Color", Color) = (1.0, 0.80, 0.48, 1)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 2.8
        _RimStrength("Rim Strength", Range(0.0, 2.0)) = 0.72
        _RimMask("Rim Mask", 2D) = "white" {}
        _SpecStrength("Anime Specular Strength", Range(0.0, 1.5)) = 0.28
        _SpecSmooth("Specular Tightness", Range(4.0, 96.0)) = 32.0
        _MatCapMap("MatCap Highlight Map", 2D) = "black" {}
        _MatCapStrength("MatCap Strength", Range(0.0, 1.5)) = 0.0
        _SubsurfaceColor("Skin Subsurface Color", Color) = (0.98, 0.42, 0.34, 1)
        _SubsurfaceStrength("Skin Subsurface Wrap", Range(0.0, 0.6)) = 0.0
        _OutlineColor("Anime Ink Outline Color", Color) = (0.16, 0.08, 0.14, 1)
        _OutlineWidth("Anime Ink Outline Width", Range(0.0, 0.005)) = 0.0012
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionMap("Emission Map", 2D) = "black" {}
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.35
        _ZOffsetFactor("Z Offset Factor", Float) = 0
        _ZOffsetUnits("Z Offset Units", Float) = 0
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
        TEXTURE2D(_RimMask);
        SAMPLER(sampler_RimMask);
        TEXTURE2D(_MatCapMap);
        SAMPLER(sampler_MatCapMap);
        TEXTURE2D(_EmissionMap);
        SAMPLER(sampler_EmissionMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half   _BumpScale;
            half4  _ShadowTint;
            half   _ShadowThreshold;
            half   _ShadowSmooth;
            half4  _RimColor;
            half   _RimPower;
            half   _RimStrength;
            half   _SpecStrength;
            half   _SpecSmooth;
            half   _MatCapStrength;
            half4  _SubsurfaceColor;
            half   _SubsurfaceStrength;
            half4  _OutlineColor;
            half   _OutlineWidth;
            half4  _EmissionColor;
            half   _Cutoff;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            Offset [_ZOffsetFactor], [_ZOffsetUnits]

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
                float  localY     : TEXCOORD5;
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
                OUT.localY     = IN.positionOS.y;
                OUT.color      = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                clip(texCol.a - _Cutoff);
                half3 vCol = dot(IN.color.rgb, half3(1, 1, 1)) > 0.01 ? IN.color.rgb : half3(1, 1, 1);
                half3 albedo = texCol.rgb * _BaseColor.rgb * vCol;

                // Subtle Riot-style vertical gradient (warmer upper torso/head, richer lower hem)
                albedo *= lerp(0.90h, 1.06h, saturate((half)IN.localY * 0.55h + 0.15h));

                float3 geomN = normalize(IN.normalWS) * (IS_FRONT_VFACE(facing, 1.0, -1.0));
                float3 T = normalize(IN.tangentWS.xyz);
                float3 B = cross(geomN, T) * IN.tangentWS.w;
                half3 tangentN = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3 N = normalize(T * tangentN.x + B * tangentN.y + geomN * tangentN.z);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half NdotV = saturate((half)dot(N, V));

                // Main directional / club key light with crisp-yet-soft anime cel ramp
                Light mainLight = GetMainLight();
                half NdotL = (half)dot(N, mainLight.direction);
                half cel = smoothstep(_ShadowThreshold - _ShadowSmooth, _ShadowThreshold + _ShadowSmooth, NdotL);
                half3 litCol = lerp(albedo * _ShadowTint.rgb, albedo * (half3)mainLight.color, cel);

                // Warm cabaret practical booth point lights
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                half3 addAccum = half3(0.0, 0.0, 0.0);
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addL = GetAdditionalLight(i, IN.positionWS);
                    half aCel = smoothstep(-0.12h, 0.32h, (half)dot(N, addL.direction));
                    half atten = saturate((half)addL.distanceAttenuation);
                    atten *= smoothstep(0.0h, 0.25h, atten);
                    addAccum += albedo * (half3)addL.color * (atten * aCel * 0.54h);
                }
                litCol += min(addAccum, albedo * 0.68h);
                #endif

                // Crisp anime specular highlight (hair / satin / silk sheen)
                float3 H = normalize(mainLight.direction + V);
                half spec = pow(saturate((half)dot(N, H)), _SpecSmooth) * (_SpecStrength * cel);
                litCol += min(spec * (half3)mainLight.color, half3(0.45, 0.40, 0.36));

                // Warm skin/cheek subsurface wrap along terminator
                half sssBand = saturate(1.0h - abs(NdotL - _ShadowThreshold) * 2.8h) * _SubsurfaceStrength;
                litCol += albedo * _SubsurfaceColor.rgb * sssBand;

                // Optional MatCap highlight for hair strands, silk dresses & jewelry
                half3 matCap = SAMPLE_TEXTURE2D(_MatCapMap, sampler_MatCapMap, mul((float3x3)UNITY_MATRIX_V, N).xy * 0.5 + 0.5).rgb;
                litCol += matCap * (_MatCapStrength * (0.45h + 0.55h * albedo));

                // Masked warm golden/magenta club Fresnel rim light so characters pop off dark booths
                half rimMask = SAMPLE_TEXTURE2D(_RimMask, sampler_RimMask, IN.uv).r;
                half fresnel = pow(1.0h - NdotV, _RimPower);
                litCol += _RimColor.rgb * (fresnel * _RimStrength * rimMask);

                // Plum-tinted ambient lift + emissive accents
                litCol += albedo * half3(0.18, 0.12, 0.20);
                litCol += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, IN.uv).rgb * _EmissionColor.rgb;

                // Gentle highlight cap so ACES bloom stays controlled
                litCol = min(litCol, half3(1.35, 1.28, 1.30));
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
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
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
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a;
                clip(alpha - _Cutoff);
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
            Cull Off
            Offset [_ZOffsetFactor], [_ZOffsetUnits]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "AnimeOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
            };

            Varyings OutlineVert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz + normalize(IN.normalOS) * _OutlineWidth;
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 OutlineFrag(Varyings IN) : SV_Target
            {
                clip(_OutlineWidth - 0.00005h);
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a;
                clip(alpha - _Cutoff);
                half3 col = MixFog(_OutlineColor.rgb, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
