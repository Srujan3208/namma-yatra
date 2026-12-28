Shader "NammaYatra/FoliageTransmission"
{
    Properties
    {
        _Color ("Leaf colour", Color) = (0.18,0.34,0.16,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _TransmissionColor ("Backlight tint", Color) = (0.48,0.66,0.28,1)
        _TransmissionStrength ("Transmission", Range(0,2)) = 0.65
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color, _TransmissionColor;
        half _TransmissionStrength, _Cutoff;
        struct Input { float2 uv_MainTex; float3 worldNormal; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex=tex2D(_MainTex,IN.uv_MainTex)*_Color;
            clip(tex.a-_Cutoff);
            o.Albedo=tex.rgb;
            o.Smoothness=.18;
            half back=saturate(dot(-normalize(IN.worldNormal),normalize(_WorldSpaceLightPos0.xyz)));
            o.Emission=_TransmissionColor.rgb*tex.rgb*pow(back,2.0)*_TransmissionStrength;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
