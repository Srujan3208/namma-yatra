Shader "NammaYatra/LightShaftVolume"
{
    Properties { _ShaftColor ("Shaft colour", Color) = (1,0.91,0.72,0.12) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            fixed4 _ShaftColor;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float edge=saturate(1.0-abs(i.uv.x*2.0-1.0));
                float fade=smoothstep(0.0,.18,i.uv.y)*(1.0-smoothstep(.72,1.0,i.uv.y));
                float alpha=edge*edge*fade*_ShaftColor.a;
                return fixed4(_ShaftColor.rgb,alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
