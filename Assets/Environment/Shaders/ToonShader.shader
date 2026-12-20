
Shader "Custom/ToonShader"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)

        _ShadowColor ("Shadow Color", Color) = (0.18,0.12,0.28,1)
        _MidColor ("Midtone Color", Color) = (0.65,0.55,0.75,1)
        _HighlightColor ("Highlight Color", Color) = (1,0.92,0.78,1)

        _ShadowThreshold ("Shadow Threshold", Range(0,1)) = 0.3
        _LightThreshold ("Light Threshold", Range(0,1)) = 0.65
        _BandSoftness ("Band Softness", Range(0.001,0.2)) = 0.025

        _NoiseScale ("Noise Scale", Range(0.1,30)) = 5
        _NoiseStrength ("Noise Strength", Range(0,0.5)) = 0.12
        _NoiseSpeed ("Noise Animation Speed", Range(0,2)) = 0

        _Ambient ("Ambient Light", Range(0,1)) = 0.15
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _ShadowColor;
                float4 _MidColor;
                float4 _HighlightColor;
                float _ShadowThreshold;
                float _LightThreshold;
                float _BandSoftness;
                float _NoiseScale;
                float _NoiseStrength;
                float _NoiseSpeed;
                float _Ambient;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                half fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;

                VertexPositionInputs pos =
                    GetVertexPositionInputs(IN.positionOS.xyz);

                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.shadowCoord = GetShadowCoord(pos);
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);

                return OUT;
            }

            // Small procedural 3D value-noise function.
            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 cell = floor(p);
                float3 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(cell);
                float n100 = Hash31(cell + float3(1,0,0));
                float n010 = Hash31(cell + float3(0,1,0));
                float n110 = Hash31(cell + float3(1,1,0));
                float n001 = Hash31(cell + float3(0,0,1));
                float n101 = Hash31(cell + float3(1,0,1));
                float n011 = Hash31(cell + float3(0,1,1));
                float n111 = Hash31(cell + float3(1,1,1));

                float x00 = lerp(n000, n100, f.x);
                float x10 = lerp(n010, n110, f.x);
                float x01 = lerp(n001, n101, f.x);
                float x11 = lerp(n011, n111, f.x);

                return lerp(
                    lerp(x00, x10, f.y),
                    lerp(x01, x11, f.y),
                    f.z
                );
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(
                    _BaseMap, sampler_BaseMap, IN.uv
                ) * _BaseColor;

                float3 N = normalize(IN.normalWS);

                // Main directional light and realtime shadow attenuation.
                Light mainLight = GetMainLight(IN.shadowCoord);
                float3 L = normalize(mainLight.direction);

                float NdotL = saturate(dot(N, L));

                // Noise lives in world space.
                float3 noisePos = IN.positionWS * _NoiseScale;
                noisePos += _Time.y * _NoiseSpeed;

                float noise = Noise3D(noisePos) - 0.5;

                // Distort the band boundaries.
                float lighting = NdotL * mainLight.shadowAttenuation;
                lighting += noise * _NoiseStrength;
                lighting = saturate(lighting);

                // Three stylized lighting regions.
                float shadowMask = smoothstep(
                    _ShadowThreshold - _BandSoftness,
                    _ShadowThreshold + _BandSoftness,
                    lighting
                );

                float lightMask = smoothstep(
                    _LightThreshold - _BandSoftness,
                    _LightThreshold + _BandSoftness,
                    lighting
                );

                float3 shadowCol = tex.rgb * _ShadowColor.rgb;
                float3 midCol = tex.rgb * _MidColor.rgb;
                float3 highlightCol = tex.rgb * _HighlightColor.rgb;

                float3 toonCol = lerp(shadowCol, midCol, shadowMask);
                toonCol = lerp(toonCol, highlightCol, lightMask);

                // Simple ambient fill keeps unlit areas readable.
                toonCol += tex.rgb * _Ambient;

                // Main-light color and intensity.
                toonCol *= mainLight.color;

                toonCol = MixFog(toonCol, IN.fogFactor);

                return half4(toonCol, tex.a);
            }

            ENDHLSL
        }

        // Reuse URP's standard opaque shadow-caster pass.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }

    FallBack Off
}
