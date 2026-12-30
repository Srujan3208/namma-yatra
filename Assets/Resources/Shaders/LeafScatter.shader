Shader "NammaYatra/LeafScatter"
{
    Properties { _Color ("Colour", Color) = (.12,.34,.1,1) _MainTex ("Leaves", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Leaf fullforwardshadows addshadow
        sampler2D _MainTex; fixed4 _Color; float _Scatter;
        struct Input { float2 uv_MainTex; };
        void surf(Input i, inout SurfaceOutput o) { o.Albedo = tex2D(_MainTex, i.uv_MainTex * 3).rgb * _Color.rgb * 2; }
        half4 LightingLeaf(SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half front = saturate(dot(s.Normal, lightDir) * .6 + .4);
            half through = pow(saturate(dot(viewDir, -normalize(lightDir + s.Normal * .35))), 3) * 1.4 * _Scatter;
            half3 c = s.Albedo * _LightColor0.rgb * (front * atten + through * half3(.9, 1, .35) * (atten * .6 + .4));
            return half4(c, 1);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
