Shader "NammaYatra/HDRIPanoramic"
{
    Properties
    {
        _MainTex ("Equirectangular HDRI", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Exposure ("Exposure", Range(0,8)) = 1
        _Rotation ("Rotation", Range(0,360)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 pos:SV_POSITION; float3 direction:TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.direction=v.vertex.xyz;
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                float3 d=normalize(i.direction);
                float2 uv;
                uv.x=atan2(d.z,d.x)*(0.5/UNITY_PI)+0.5+_Rotation/360.0;
                uv.y=asin(clamp(d.y,-1.0,1.0))/UNITY_PI+0.5;
                half4 color=tex2D(_MainTex,uv);
                color.rgb*=(_Tint.rgb*_Exposure);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
