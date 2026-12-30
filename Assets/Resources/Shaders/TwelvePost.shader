Shader "Hidden/NammaYatra/TwelvePost"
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _CameraDepthTexture; float4 _MainTex_TexelSize;
            float4x4 _InvProj, _CamToWorld, _PrevVP; float4 _Sun, _Fx;
            float Depth(float2 uv) { return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv)); }
            fixed4 frag(v2f_img i) : SV_Target
            {
                float d = Depth(i.uv);
                // 11: per-pixel camera motion blur by reprojecting into the previous frame.
                float4 view = mul(_InvProj, float4(i.uv * 2 - 1, 1, 1));
                view.xyz /= view.w; view.xyz *= d / -view.z;
                float4 prev = mul(_PrevVP, mul(_CamToWorld, float4(view.xyz, 1)));
                float2 velocity = clamp((i.uv - (prev.xy / prev.w * .5 + .5)) * .35, -.02, .02) * _Fx.z;
                float3 c = 0;
                for (int k = 0; k < 8; k++) c += tex2D(_MainTex, i.uv - velocity * (k / 7.0)).rgb;
                c /= 8;
                // 4: screen-space ambient occlusion from neighbouring depth.
                float occ = 0;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * .785398;
                    float diff = d - Depth(i.uv + float2(cos(a), sin(a)) * _MainTex_TexelSize.xy * 6);
                    occ += step(.04, diff) * saturate(1 - diff / 1.5);
                }
                c *= 1 - occ / 8 * .55 * _Fx.x;
                // 10: light shafts, marching toward the sun; only open sky emits.
                float2 step2 = (_Sun.xy - i.uv) / 24; float2 uv = i.uv; float light = 0, weight = 1;
                for (int k = 0; k < 24; k++) { uv += step2; light += step(200, Depth(uv)) * weight; weight *= .93; }
                c += float3(1, .86, .6) * light * .035 * _Sun.z * _Fx.y;
                // Always apply a restrained filmic display transform. The previous build
                // bypassed tone mapping unless FX level 12 was enabled, clipping HDR foliage
                // and road highlights into a flat pale image on common WebGL displays.
                c = max(c, 0.0) * 0.72;
                c = saturate((c * (2.51 * c + .03)) / (c * (2.43 * c + .59) + .14));
                float lum = dot(c, float3(.2126, .7152, .0722));
                c = lerp(lum.xxx, c, .94);
                c *= lerp(float3(.97, 1.0, 1.02), float3(1.015, 1.0, .985), saturate(lum));
                float2 q = i.uv - .5;
                c *= 1 - dot(q, q) * .18;
                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
