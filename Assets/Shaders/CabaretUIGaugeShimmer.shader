Shader "CabaretClub/UI/GaugeShimmer"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [HDR] _ShimmerColorA ("Primary Shimmer (Gold)", Color) = (1.0, 0.84, 0.36, 1)
        [HDR] _ShimmerColorB ("Secondary Shimmer (Magenta)", Color) = (1.0, 0.24, 0.62, 1)
        _ShimmerSpeed ("Wave Scroll Speed", Range(-5.0, 5.0)) = 1.65
        _ShimmerFreq ("Wave Frequency", Range(1.0, 20.0)) = 6.0
        _ShimmerWidth ("Highlight Sharpness", Range(1.0, 12.0)) = 4.5
        _ShimmerIntensity ("Additive Glow Strength", Range(0.0, 2.0)) = 0.65
        _WaveMix ("Gold / Magenta Blend", Range(0.0, 1.0)) = 0.35

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
            "RenderPipeline"="UniversalPipeline"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                half4  color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half4  _TextureSampleAdd;
                float4 _ClipRect;
                half4  _ShimmerColorA;
                half4  _ShimmerColorB;
                half   _ShimmerSpeed;
                half   _ShimmerFreq;
                half   _ShimmerWidth;
                half   _ShimmerIntensity;
                half   _WaveMix;
            CBUFFER_END

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = TransformObjectToHClip(v.vertex.xyz);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = (half4)v.color * _Color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.texcoord) + _TextureSampleAdd;
                half4 color = texCol * IN.color;

                // Diagonal cabaret shimmer wave scrolling across gauge UV
                half diag = (half)(IN.texcoord.x * 1.0 + IN.texcoord.y * 0.35);
                half phase = diag * _ShimmerFreq - (half)_Time.y * _ShimmerSpeed;
                half wave = pow(saturate(sin(phase) * 0.5h + 0.5h), _ShimmerWidth);
                half secWave = pow(saturate(sin(phase * 0.5h + 1.57h) * 0.5h + 0.5h), _ShimmerWidth * 0.75h);

                half3 glowCol = lerp(_ShimmerColorA.rgb, _ShimmerColorB.rgb, saturate(_WaveMix + secWave * 0.45h));
                color.rgb += glowCol * ((wave + secWave * 0.35h) * _ShimmerIntensity * color.a);

                #ifdef UNITY_UI_CLIP_RECT
                float2 inside = step(_ClipRect.xy, IN.worldPosition.xy) * step(IN.worldPosition.xy, _ClipRect.zw);
                color.a *= (half)(inside.x * inside.y);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001h);
                #endif

                return color;
            }
            ENDHLSL
        }
    }
}
