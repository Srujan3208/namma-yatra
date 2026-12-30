Shader "NammaYatra/Waterfall"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float n = noise(float2(uv.x * 24, uv.y * 3 + _Time.y * 4)) * .65
                        + noise(float2(uv.x * 61, uv.y * 9 + _Time.y * 7)) * .35;
                float edge = smoothstep(0, .25, uv.x) * smoothstep(1, .75, uv.x);
                float mist = smoothstep(.2, 0, uv.y) * .35;
                return fixed4(.82, .9, .95, saturate(smoothstep(.35, .8, n) * edge + mist * edge));
            }
            ENDCG
        }
    }
}
