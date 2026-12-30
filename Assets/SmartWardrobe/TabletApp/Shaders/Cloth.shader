// Fabric on the mannequin. Uses its own soft studio light, so it looks the same
// in the tablet app and in the VR room whatever lights that room has.
Shader "SmartWardrobe/Cloth"
{
    Properties
    {
        [MainTexture] _BaseMap ("Garment texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Light ("Brightness", Range(0.3, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Light;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalVS : TEXCOORD1; };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normalOS));
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half side = IS_FRONT_VFACE(face, 1.0, -1.0);
                half3 n = normalize(i.normalVS) * side;
                // view space: +x right, +y up, +z towards the camera
                half key  = saturate(dot(n, normalize(half3(-0.55, 0.60, 0.70))) * 0.75 + 0.25);
                half fill = saturate(dot(n, normalize(half3( 0.85, 0.10, 0.50))));
                half sky  = n.y * 0.5 + 0.5;
                half light = 0.30 + key * 0.62 + fill * 0.14 + sky * 0.12;
                light *= side > 0 ? 1.0 : 0.45;      // inside of the collar and sleeves is darker
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                return half4(c * light * _Light, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Off ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
