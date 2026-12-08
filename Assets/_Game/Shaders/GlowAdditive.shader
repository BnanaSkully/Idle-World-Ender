// Additive glow for eyes, the sun's halo, flares and sparks. Black in the texture = invisible.
// Works on SpriteRenderers, quads and particle systems.
Shader "World Ender/Glow Additive"
{
    Properties
    {
        _MainTex ("Glow texture (soft white dot)", 2D) = "white" {}
        [HDR] _Color ("Colour", Color) = (2, 1.2, 0.4, 1)
        _Intensity ("Intensity", Range(0, 8)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Blend One One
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
                half4 _Color;
                half _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color; // SpriteRenderer colour and particle colour multiply in here
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half3 glow = tex.rgb * tex.a * _Color.rgb * i.color.rgb * i.color.a * _Intensity;
                return half4(glow, 1);
            }
            ENDHLSL
        }
    }
}
