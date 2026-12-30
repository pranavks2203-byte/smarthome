// Round platform: light ring and a soft contact shadow under the feet.
Shader "SmartWardrobe/Platform"
{
    Properties
    {
        _Top ("Top", Color) = (0.66, 0.71, 0.77, 1)
        _Side ("Side", Color) = (0.37, 0.43, 0.50, 1)
        _Ring ("Ring", Color) = (0.93, 0.95, 0.97, 1)
        _Shadow ("Shadow", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top; half4 _Side; half4 _Ring; half _Shadow;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float up : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.p = v.positionOS.xyz; o.up = v.normalOS.y;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.p.xz) * 2.0;                     // 0 centre, 1 rim
                float w = max(fwidth(r), 0.0001);
                half ring = 1.0 - smoothstep(0.004, 0.004 + w * 1.5, abs(r - 0.78));
                half shadow = (1.0 - smoothstep(0.05, 0.62, r)) * _Shadow;
                half3 top = lerp(_Top.rgb * (1.0 - shadow), _Ring.rgb, ring * 0.7);
                return half4(i.up > 0.5 ? top : _Side.rgb, 1);
            }
            ENDHLSL
        }
    }
}
