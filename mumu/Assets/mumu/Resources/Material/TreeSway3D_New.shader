// Tree sway in 3D: top moves left/right, and forward/back (z) with size and brightness change
Shader "CustomShader/TreeSway3D_New"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Amplitude ("Sideways Sway", Range(0,0.3)) = 0.03
        _Depth ("Forward/Back Amount", Float) = 0.3
        _Perspective ("Size Change", Float) = 0.4
        _Shade ("Brightness Change", Float) = 0.3
        _Speed ("Sway Speed", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Amplitude;
                float _Depth;
                float _Perspective;
                float _Shade;
                float _Speed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float depth : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // 下(uv.y=0)は動かず、上ほど大きく動く
                float bend = IN.uv.y * IN.uv.y;
                float depth = cos(_Time.y * _Speed) * _Depth * bend;

                float3 pos = IN.positionOS.xyz;
                pos.x *= 1.0 + depth * _Perspective;  // 手前は大きく、奥は小さく
                pos.z += depth;                       // 手前(+)と奥(-)に動く

                OUT.positionCS = TransformObjectToHClip(pos);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.depth = depth;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float bend = IN.uv.y * IN.uv.y;
                float sway = sin(_Time.y * _Speed) * _Amplitude * bend;

                float2 uv = IN.uv;
                uv.x -= sway;

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                // 手前は明るく、奥は暗く
                float shade = saturate(1.0 + IN.depth * _Shade);
                return half4(tex.rgb * shade, tex.a);
            }
            ENDHLSL
        }
    }
}
