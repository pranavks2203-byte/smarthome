// Frosted glass panel: shows a blurred copy of the background with a light tint over it.
// The blur is a ready-made picture, so it costs almost nothing on a tablet or headset.
Shader "SmartWardrobe/Frosted Panel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Shape", 2D) = "white" {}
        _Blurred ("Blurred background", 2D) = "grey" {}
        _TintTop ("Tint top", Color) = (0.69, 0.745, 0.796, 0.24)
        _TintBottom ("Tint bottom", Color) = (0.69, 0.745, 0.796, 0.24)
        _ScreenSize ("Screen size (set by script)", Vector) = (1280, 800, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; sampler2D _Blurred;
            float4 _TintTop; float4 _TintBottom; float4 _ScreenSize;
            struct A { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 screen : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(V, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color;
                o.screen = v.vertex.xy / _ScreenSize.xy + 0.5;          // position on the whole screen, 0..1
                return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float4 tint = lerp(_TintBottom, _TintTop, saturate(i.screen.y));
                float3 back = tex2D(_Blurred, i.screen).rgb;
                // mix the way a design tool does, so the colours match the approved mockup
                float3 mixed = lerp(sqrt(back), sqrt(tint.rgb), tint.a);
                return float4(mixed * mixed, tex2D(_MainTex, i.uv).a * i.color.a);
            }
            ENDHLSL
        }
    }
}
