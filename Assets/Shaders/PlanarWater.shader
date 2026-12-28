Shader "NammaYatra/PlanarWater"
{
    Properties
    {
        _WaterColor ("Water tint", Color) = (0.12,0.20,0.20,0.62)
        _PlanarReflectionTex ("Planar reflection", 2D) = "black" {}
        _Distortion ("Reflection distortion", Range(0,0.04)) = 0.008
        _ReflectionStrength ("Reflection strength", Range(0,1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            sampler2D _PlanarReflectionTex;
            float4 _PlanarReflectionTex_ST;
            fixed4 _WaterColor;
            float _Distortion, _ReflectionStrength;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 screen:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=TRANSFORM_TEX(v.uv,_PlanarReflectionTex);
                o.screen=ComputeScreenPos(o.pos); return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 screenUV=i.screen.xy/i.screen.w;
                float ripple=sin(i.uv.x*70.0+i.uv.y*37.0)*_Distortion;
                fixed3 reflected=tex2D(_PlanarReflectionTex,screenUV+float2(ripple,-ripple)).rgb;
                fixed3 color=lerp(_WaterColor.rgb,reflected,_ReflectionStrength);
                return fixed4(color,_WaterColor.a);
            }
            ENDCG
        }
    }
    FallBack Off
}
