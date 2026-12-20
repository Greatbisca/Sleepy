
Shader "Custom/Dancing"
{
    Properties
    {
        _WindStrength ("Wind Strength", Float) = 0.2
        _WindSpeed ("Wind Speed", Float) = 2
        _TopInfluence ("Top Influence", Float) = 1
    }

    SubShader
    {
        // MAIN PASS
        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            half _WindStrength;
            half _WindSpeed;
            half _TopInfluence;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;

                float heightMask = pow(
                    saturate(v.vertex.y * _TopInfluence),
                    1.5
                );

                float lean = sin(_Time.y * _WindSpeed);

                float3 worldCameraRight = UNITY_MATRIX_V[0].xyz;

                float3 localCameraRight = mul(
                    (float3x3)unity_WorldToObject,
                    worldCameraRight
                );

                v.vertex.xyz += localCameraRight
                    * lean * _WindStrength * heightMask;

                v.vertex.y -= abs(lean)
                    * (_WindStrength * 0.5) * heightMask;

                o.pos = UnityObjectToClipPos(v.vertex);

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return 0;
            }

            ENDCG
        }

        // SHADOW PASS
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }

            CGPROGRAM

            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            #include "UnityCG.cginc"

            half _WindStrength;
            half _WindSpeed;
            half _TopInfluence;

            struct v2fShadow
            {
                V2F_SHADOW_CASTER;
            };

            v2fShadow vertShadow(appdata_base v)
            {
                v2fShadow o;

                float heightMask = pow(
                    saturate(v.vertex.y * _TopInfluence),
                    1.5
                );

                float lean = sin(_Time.y * _WindSpeed);

                float3 worldCameraRight = UNITY_MATRIX_V[0].xyz;

                float3 localCameraRight = mul(
                    (float3x3)unity_WorldToObject,
                    worldCameraRight
                );

                v.vertex.xyz += localCameraRight
                    * lean * _WindStrength * heightMask;

                v.vertex.y -= abs(lean)
                    * (_WindStrength * 0.5) * heightMask;

                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)

                return o;
            }

            float4 fragShadow(v2fShadow i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }

            ENDCG
        }
    }
}
