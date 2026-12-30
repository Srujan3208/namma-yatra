Shader "NammaYatra/WetReflection"
{
    SubShader
    {
        Tags { "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Mirror;
            struct v2f { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.screen = ComputeScreenPos(o.pos); o.world = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            fixed4 frag(v2f i) : SV_Target
            {
                float puddle = smoothstep(.45, .7, noise(i.world.xz * .35));
                float2 ripple = float2(noise(i.world.xz * 6 + _Time.y * 3), noise(i.world.zx * 6 - _Time.y * 3)) - .5;
                float2 uv = i.screen.xy / i.screen.w + ripple * .008;
                float fresnel = .2 + .8 * pow(1 - saturate(normalize(_WorldSpaceCameraPos - i.world).y), 4);
                return fixed4(tex2D(_Mirror, uv).rgb, fresnel * lerp(.25, .85, puddle));
            }
            ENDCG
        }
    }
}
