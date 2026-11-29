Shader "Skybox/Procedural Clouds"
{
    Properties
    {
        [Header(Sky)]
        _TopColor ("Top Color", Color) = (0.18, 0.45, 0.95, 1)
        _HorizonColor ("Horizon Color", Color) = (0.65, 0.88, 1, 1)
        _GroundColor ("Ground Color", Color) = (0.8, 0.93, 0.97, 1)
        _GradientPower ("Gradient Power", Range(0.1, 4)) = 0.6
        _GroundBlend ("Ground Blend", Range(0.01, 1)) = 0.08

        [Header(Sun)]
        [HDR] _SunColor ("Sun Color", Color) = (1.5, 1.4, 1.2, 1)
        _SunSize ("Sun Size", Range(0.0001, 0.05)) = 0.002
        _SunGlow ("Sun Glow", Range(0, 1)) = 0.25
        _SunGlowPower ("Sun Glow Power", Range(2, 256)) = 48

        [Header(Clouds)]
        _CloudLightColor ("Light Color", Color) = (1, 1, 1, 1)
        _CloudShadowColor ("Shadow Color", Color) = (0.7, 0.8, 0.92, 1)
        _CloudScale ("Scale", Range(0.1, 8)) = 1.6
        _CloudCoverage ("Coverage", Range(0, 1)) = 0.5
        _CloudSoftness ("Softness", Range(0.01, 0.5)) = 0.12
        _CloudShadeContrast ("Shade Contrast", Range(0, 10)) = 3
        _CloudCurvature ("Curvature", Range(0.02, 1)) = 0.25
        _CloudHorizonFade ("Horizon Fade", Range(0.01, 0.5)) = 0.12
        _CloudSpeed ("Speed (XY)", Vector) = (0.015, 0.006, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            float4 _MainLightPosition;

            half4 _TopColor;
            half4 _HorizonColor;
            half4 _GroundColor;
            half _GradientPower;
            half _GroundBlend;

            half4 _SunColor;
            float _SunSize;
            half _SunGlow;
            half _SunGlowPower;

            half4 _CloudLightColor;
            half4 _CloudShadowColor;
            float _CloudScale;
            half _CloudCoverage;
            half _CloudSoftness;
            half _CloudShadeContrast;
            float _CloudCurvature;
            float _CloudHorizonFade;
            float4 _CloudSpeed;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 direction : TEXCOORD0;
                float4 offsetA : TEXCOORD1;
                float2 offsetB : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float2 p)
            {
                float3 p3 = frac(p.xyx * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float ValueNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float2 blend = f * f * (3.0 - 2.0 * f);
                float bottom = lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x);
                float top = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), blend.x);
                return lerp(bottom, top, blend.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                float2 drift = _Time.y * _CloudSpeed.xy;
                o.offsetA = float4(drift, drift * 2.7);
                o.offsetB = drift * 7.2;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 direction = normalize(i.direction);

                half groundMask = saturate(-direction.y / _GroundBlend);
                half3 sky = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(direction.y), _GradientPower));
                half3 color = lerp(sky, _GroundColor.rgb, groundMask);

                float sunDot = saturate(dot(direction, _MainLightPosition.xyz));
                half sunDisk = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.6, sunDot);
                half sunGlow = pow(sunDot, _SunGlowPower) * _SunGlow;
                color += _SunColor.rgb * (sunDisk + sunGlow) * (1.0 - groundMask);

                if (direction.y > 0.0)
                {
                    float2 uv = direction.xz / (direction.y + _CloudCurvature) * _CloudScale;
                    float noise = ValueNoise(uv + i.offsetA.xy) * 0.5714
                        + ValueNoise(uv * 2.03 + i.offsetA.zw) * 0.2857
                        + ValueNoise(uv * 4.01 + i.offsetB) * 0.1429;

                    float threshold = lerp(0.75, 0.3, _CloudCoverage);
                    half density = smoothstep(threshold, threshold + _CloudSoftness, noise);
                    half shade = saturate((noise - threshold) * _CloudShadeContrast);
                    half3 cloud = lerp(_CloudLightColor.rgb, _CloudShadowColor.rgb, shade) + _SunColor.rgb * sunGlow;
                    half fade = saturate(direction.y / _CloudHorizonFade);
                    color = lerp(color, cloud, density * fade);
                }

                return half4(color, 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
