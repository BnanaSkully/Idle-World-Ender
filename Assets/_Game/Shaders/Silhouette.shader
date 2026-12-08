// World Ender silhouette: a near-black body with a glowing rim on the edges that face the sun.
// Use it on every troop and wolf model. Per-troop colour comes from SilhouetteStyle.cs;
// the phase of the hunt (sun colour, rim boost, haze) comes from PhaseLighting.cs.
Shader "World Ender/Silhouette"
{
    Properties
    {
        _BaseColor ("Body colour", Color) = (0.02, 0.02, 0.03, 1)
        [HDR] _RimColor ("Rim colour", Color) = (2.0, 1.4, 0.6, 1)
        _RimPower ("Rim tightness", Range(0.5, 8)) = 2.5
        _RimStrength ("Rim strength", Range(0, 4)) = 2
        _RimDirection ("Direction the light comes from (world)", Vector) = (0, 0.6, 1, 0)
        _RimWrap ("Rim on the shadow side", Range(0, 1)) = 0.35
        _Depth ("Depth (0 front, 1 back of the army)", Range(0, 1)) = 0
        _Rainbow ("Bifrost shimmer", Range(0, 1)) = 0
        [HDR] _BifrostA ("Bifrost colour A", Color) = (0.5, 1.9, 2.2, 1)
        [HDR] _BifrostB ("Bifrost colour B", Color) = (1.5, 0.6, 2.4, 1)
        _RainbowScale ("Shimmer band size", Float) = 0.6
        _RainbowSpeed ("Shimmer speed", Float) = 0.4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Silhouette"
            // No LightMode tag: URP draws it as an unlit pass, with no scene lights needed.
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                float4 _RimDirection;
                half _RimWrap;
                half _Depth;
                half _Rainbow;
                half4 _BifrostA;
                half4 _BifrostB;
                float _RainbowScale;
                float _RainbowSpeed;
            CBUFFER_END

            // Set every frame by PhaseLighting.cs. If it isn't in the scene they stay 0, which means "no effect".
            half3 _WE_SunColor;   // tint the whole army's rim takes as the sun reddens
            half  _WE_SunTint;    // 0 = ignore _WE_SunColor, 1 = full tint
            half  _WE_RimBoost;   // extra rim as the sun gets close (0 = none, 1 = double)
            half3 _WE_FogColor;   // haze colour for troops further back
            half  _WE_FogAmount;  // how much the back row fades into the haze

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS); // works with the orthographic camera too

                // Fresnel: strongest on edges seen side-on, which is exactly the outline of the silhouette.
                half fresnel = pow(1.0 - saturate(dot(n, v)), _RimPower);

                // Brighter on the side facing the sun, but never fully dark on the other side.
                half facing = saturate(dot(n, normalize(_RimDirection.xyz)));
                facing = lerp(_RimWrap, 1.0, facing);

                half3 rim = _RimColor.rgb;
                // Bifrost: an aurora-like drift between two cold colours, with a faint white sparkle on the crests.
                float wave = sin((i.positionWS.x + i.positionWS.y * 0.5) * _RainbowScale * 6.2832 + _Time.y * _RainbowSpeed * 6.2832) * 0.5 + 0.5;
                half3 bifrost = lerp(_BifrostA.rgb, _BifrostB.rgb, wave) + pow(wave, 12) * 0.8;
                rim = lerp(rim, bifrost, _Rainbow);
                rim *= lerp(half3(1, 1, 1), _WE_SunColor, _WE_SunTint);

                half strength = _RimStrength * (1.0 + _WE_RimBoost) * (1.0 - _Depth * 0.6);
                half3 colour = _BaseColor.rgb + rim * fresnel * facing * strength;
                colour = lerp(colour, _WE_FogColor, saturate(_Depth * _WE_FogAmount));
                return half4(colour, 1);
            }
            ENDHLSL
        }

        Pass
        {
            // Lets the models write depth when a depth texture is used (for example by post-processing).
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
