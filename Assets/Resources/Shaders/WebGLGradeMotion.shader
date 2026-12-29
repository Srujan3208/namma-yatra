Shader "Hidden/NammaYatra/WebGLGradeMotion"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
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
            float2 _MotionVector;
            float _MotionAmount, _AOIntensity;
            float _Exposure, _Contrast, _Saturation, _WarmShift;

            fixed3 ApplyMotionBlur(float2 uv)
            {
                float2 blur = _MotionVector * _MotionAmount;
                fixed3 c = tex2D(_MainTex, uv - blur * .5).rgb;
                c += tex2D(_MainTex, uv).rgb * 2.0;
                c += tex2D(_MainTex, uv + blur * .5).rgb;
                return c * .25;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed3 c = ApplyMotionBlur(i.uv);
                c *= max(0.0, _Exposure);
                c = (c - .5) * _Contrast + .5;
                float luminance = dot(c, float3(.2126, .7152, .0722));
                c = lerp(luminance.xxx, c, _Saturation);
                c.r += _WarmShift;
                c.b -= _WarmShift * .5;
                c = max(c, 0.0);
                // Gentle shadow lift preserves natural color and avoids the near-black mobile image.
                c = pow(c, .90);
                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}