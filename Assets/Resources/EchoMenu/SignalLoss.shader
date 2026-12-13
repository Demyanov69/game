Shader "Echo/SignalLoss"
{
    Properties { _MainTex ("Camera frame", 2D) = "white" {} }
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
            sampler2D _MainTex;
            float _Progress;

            float pattern(float p) { return frac(sin(p*7.31+12.13)*2367.3); }

            half4 frag(v2f_img i) : SV_Target
            {
                float t = saturate(_Progress);
                // Hold each distorted image for several display refreshes.
                // Two brief returns to an earlier frame simulate dropped frames.
                float n = floor(t*10);
                float frame = n==3 || n==6 ? n-2 : n;
                float2 uv = i.uv;
                float row = floor(uv.y*29);
                float fine = floor(uv.y*145);
                float block = pattern(row+frame*83);
                float hit = step(.74,block);
                float shift = pattern(fine+frame*163);
                float strength = step(.5,frame);
                float jump = (pattern(frame*31)-.5)*.021;
                float offset = jump + hit*(pattern(39+row*21+frame)-.5)*.158
                             + step(.92,shift)*(shift-.96)*1.24;
                float split = strength*(.0018+.006*hit);
                uv.x = frac(uv.x+strength*offset);
                uv.y = frac(uv.y+strength*(pattern(frame*23)-.5)*.015);
                half3 col;
                col.r = tex2D(_MainTex,uv+float2(split,0)).r;
                col.g = tex2D(_MainTex,uv).g;
                col.b = tex2D(_MainTex,uv-float2(split,0)).b;
                col *= 1-strength*(.085*step(.5,frac(uv.y*135)) + .16*hit);
                col += half3(.06,.085,.12)*strength*step(.958,shift);
                return half4(lerp(col,half3(.032,.023,.067),smoothstep(.59,.87,t)),1);
            }
            ENDCG
        }
    }
}
