// Matte, black-tinted figure: just a little see-through in the middle, darker towards the outline.
Shader "SmartWardrobe/Frosted Mannequin"
{
    Properties
    {
        _Core ("Middle colour", Color) = (0.115, 0.13, 0.155, 1)
        _Edge ("Outline colour", Color) = (0.02, 0.027, 0.037, 1)
        _CoreAlpha ("Middle opacity", Range(0, 1)) = 0.87
        _EdgeAlpha ("Outline opacity", Range(0, 1)) = 0.97
        _Falloff ("Outline softness", Range(0.5, 5)) = 1.7
        _Form ("Soft shading", Range(0, 1)) = 0.45
        _Grain ("Frost grain", Range(0, 0.1)) = 0.004
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Core; half4 _Edge;
            half _CoreAlpha; half _EdgeAlpha; half _Falloff; half _Form; half _Grain;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            return o;
        }
        ENDHLSL

        // 1. write only the nearest surface, so inner parts (mouth, eyes) never show through
        Pass
        {
            Name "NearestSurface"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNone
            half4 FragNone(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // 2. the glass itself
        Pass
        {
            Name "Glass"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half facing = saturate(dot(n, v));
                half edge = pow(1.0 - facing, _Falloff);
                half3 nVS = TransformWorldToViewDir(n);
                half light = dot(nVS, normalize(half3(-0.45, 0.65, 0.60))) * 0.5 + 0.5;      // broad and matte, no shine
                half grain = frac(sin(dot(floor(i.positionCS.xy), float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                half3 c = lerp(_Core.rgb, _Edge.rgb, edge) * lerp(1.0, light * 1.5, _Form) + grain * _Grain;
                return half4(max(c, 0), lerp(_CoreAlpha, _EdgeAlpha, edge));
            }
            ENDHLSL
        }
    }
}
