Shader "Hidden/NammaYatra/WebGLGradeMotion"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _CameraDepthTexture;
            float4 _MainTex_TexelSize;
            float2 _MotionVector;
            float _MotionAmount, _AOIntensity;
            float _Exposure, _Contrast, _Saturation, _WarmShift;

            fixed3 ApplyMotionBlur(float2 uv)
            {
                float2 blur = _MotionVector * _MotionAmount;
                fixed3 color = 0;
                color += tex2D(_MainTex, uv - blur * 0.50).rgb;
                color += tex2D(_MainTex, uv - blur * 0.25).rgb * 2.0;
                color += tex2D(_MainTex, uv).rgb * 3.0;
                color += tex2D(_MainTex, uv + blur * 0.25).rgb * 2.0;
                color += tex2D(_MainTex, uv + blur * 0.50).rgb;
                return color * (1.0 / 9.0);
            }

            half CalculateScreenSpaceAO(float2 uv)
            {
                float centerDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                float2 texel = _MainTex_TexelSize.xy * 3.0;
                float occlusion = 0.0;

                // Eight low-cost depth taps detect nearby foreground geometry around creases/contacts.
                float2 offsets[8] =
                {
                    float2( 1, 0), float2(-1, 0),
                    float2( 0, 1), float2( 0,-1),
                    float2(.707,.707), float2(-.707,.707),
                    float2(.707,-.707), float2(-.707,-.707)
                };

                [unroll]
                for (int n = 0; n < 8; n++)
                {
                    float sampleDepth = LinearEyeDepth(
                        SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv + offsets[n] * texel));
                    float delta = centerDepth - sampleDepth;
                    float rangeFade = saturate(1.0 - abs(delta) / max(centerDepth * .08, .04));
                    occlusion += step(.025, delta) * rangeFade;
                }

                return saturate(1.0 - (occlusion / 8.0) * _AOIntensity);
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed3 c = ApplyMotionBlur(i.uv);
                c *= CalculateScreenSpaceAO(i.uv);
                c *= max(0.0, _Exposure);
                c = (c - .5) * _Contrast + .5;

                float luminance = dot(c, float3(.2126, .7152, .0722));
                c = lerp(luminance.xxx, c, _Saturation);
                c.r += _WarmShift;
                c.b -= _WarmShift * .65;
                c = max(c, 0.0);

                // Soft highlight shoulder preserves midtone detail.
                c = c / (1.0 + max(c - 1.0, 0.0) * .22);
                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}