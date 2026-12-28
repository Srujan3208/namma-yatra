Shader "Hidden/NammaYatra/WebGLGradeMotion"
{
    Properties { _MainTex ("Source", 2D) = "white" {} _HistoryTex ("History", 2D) = "black" {} }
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
            sampler2D _MainTex, _HistoryTex;
            float _Exposure, _Contrast, _Saturation, _WarmShift, _MotionAmount;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv=i.uv;
                fixed3 current=tex2D(_MainTex,uv).rgb;
                fixed3 history=tex2D(_HistoryTex,uv).rgb;
                fixed3 c=lerp(current,history,saturate(_MotionAmount));
                c*=max(0.0,_Exposure);
                c=(c-.5)*_Contrast+.5;
                float luminance=dot(c,float3(.2126,.7152,.0722));
                c=lerp(luminance.xxx,c,_Saturation);
                c.r+=_WarmShift; c.b-=_WarmShift*.65;
                c=max(c,0.0);
                // Soft highlight shoulder, preserving readable midtones.
                c=c/(1.0+max(c-1.0,0.0)*.22);
                return fixed4(saturate(c),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
