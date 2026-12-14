Shader "Echo/OrbTrail"
{
    Properties { _Length ("Path length", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Length;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float d = i.uv.x * _Length;
                float y = i.uv.y * 2 - 1;
                float x = frac(d*1.35 - _Time.y*3.4);
                float tail = frac(.5 - x);
                float width = .12 + .25*i.uv.x;
                float head = length(float2((x-.5)*8, y)/width);
                float spark = 1-smoothstep(.15,1.3,head);
                float streak = saturate(1-abs(y)*3.3) * saturate(1-tail*2.7);
                float halo = saturate(1-abs(y));
                float glow = (spark + streak*.55 + halo*halo*.18) *
                    smoothstep(0,.1,i.uv.x) * (1-smoothstep(.94,1,i.uv.x));
                return fixed4(.10+.8*spark,1,.95,glow);
            }
            ENDCG
        }
    }
}
