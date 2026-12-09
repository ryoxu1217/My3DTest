Shader "Skybox/DayNightPanoramicBlend"
{
    Properties
    {
        _NightTex ("Night Cubemap", Cube) = "_Skybox" {}
        _DayTex ("Day Cubemap", Cube) = "_Skybox" {}
        _Blend ("Day Blend", Range(0, 1)) = 0
        _NightTint ("Night Tint", Color) = (0.5, 0.5, 0.5, 1)
        _DayTint ("Day Tint", Color) = (0.5, 0.5, 0.5, 1)
        _NightExposure ("Night Exposure", Range(0, 8)) = 1
        _DayExposure ("Day Exposure", Range(0, 8)) = 1
        _NightRotation ("Night Rotation", Range(0, 360)) = 0
        _DayRotation ("Day Rotation", Range(0, 360)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            samplerCUBE _NightTex;
            samplerCUBE _DayTex;
            half4 _NightTex_HDR;
            half4 _DayTex_HDR;
            float _Blend;
            float4 _NightTint;
            float4 _DayTint;
            float _NightExposure;
            float _DayExposure;
            float _NightRotation;
            float _DayRotation;

            struct Attributes { float4 vertex : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
#if defined(UNITY_REVERSED_Z)
                output.position.z = 0.0;
#else
                output.position.z = output.position.w;
#endif
                output.direction = input.vertex.xyz;
                return output;
            }

            float3 RotateDirection(float3 direction, float rotation)
            {
                float angle = rotation * (UNITY_PI / 180.0);
                float sine = sin(angle);
                float cosine = cos(angle);
                return float3(
                    direction.x * cosine + direction.z * sine,
                    direction.y,
                    -direction.x * sine + direction.z * cosine);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 nightDirection = RotateDirection(input.direction, _NightRotation);
                float3 dayDirection = RotateDirection(input.direction, _DayRotation);
                half3 nightColor = DecodeHDR(texCUBE(_NightTex, nightDirection), _NightTex_HDR);
                half3 dayColor = DecodeHDR(texCUBE(_DayTex, dayDirection), _DayTex_HDR);
                nightColor *= _NightTint.rgb * unity_ColorSpaceDouble * _NightExposure;
                dayColor *= _DayTint.rgb * unity_ColorSpaceDouble * _DayExposure;
                return half4(lerp(nightColor, dayColor, saturate(_Blend)), 1);
            }
            ENDHLSL
        }
    }
}
