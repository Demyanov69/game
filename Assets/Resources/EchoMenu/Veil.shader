Shader "Echo/Veil"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            // 0 cast, 1 collapse, 2 rebirth, 3 portal mouth, 4 emergence
            float4 _Phase;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 vertex:POSITION)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = vertex.xy*2-1;
                return o;
            }
            float hash(float p) { return frac(sin(p*31.73+8.54)*1872.93); }
            float band(float distance,float width)
            {
                float v = saturate(1-abs(distance)/width);
                return v*v;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float mode = _Phase.x, t = _Phase.y;
                float2 p = i.uv * float2(_Phase.w,1);
                float r = length(p);
                float dist = r/length(float2(_Phase.w,1));
                float a = atan2(p.y,p.x+.00001);
                float pulse = 4*t*(1-t);
                float3 amber = float3(1,.66,.23), aqua = float3(.15,.98,.92);
                float3 tint = lerp(amber,aqua,_Phase.z);
                float3 night = float3(.032,.023,.067);
                [branch] if (mode<.5)
                {
                    // The wave sweeps outwards and never masks a landing.
                    float wave = dist-1.22*t+.11+.017*sin(6*a-8*t);
                    float ray = hash(floor(a*32));
                    float crest = band(wave,.016)+.32*band(wave+.052,.008);
                    float mist = band(wave,.17)*(.21+.21*ray);
                    float edge = smoothstep(.36,1.08,length(i.uv))*.16;
                    return half4(lerp(tint,float3(1,1,.95),saturate(crest)),
                                 pulse*(.52*crest+mist+edge)*smoothstep(.045,.15,r));
                }
                [branch] if (mode<1.5)
                {
                    // Jagged silhouettes close around a shrinking aperture.
                    float wedge = a*7;
                    float chip = hash(floor(wedge));
                    float crack = abs(frac(wedge)-.5);
                    float front = dist - (1.32 - 1.62*t) + .21*chip - crack*.2;
                    float lip = band(front,.09);
                    float split = band(crack-.49,.034)*smoothstep(-.28,.04,front);
                    float red = saturate(lip+split*.65+.16*chip)*pulse;
                    return half4(lerp(night,float3(1,.19,.075),red),
                        saturate(smoothstep(-.08,.015,front)+pulse*(.25+.28*dist+split)));
                }
                [branch] if (mode<2.5)
                {
                    float iris = dist + .025*sin(a*7-t*9) + .18-1.5*t;
                    float shaft = pow(saturate(.5+.5*sin(p.x*24+p.y*.23+sin(p.x*47)+t*3)),5);
                    float speck = hash(floor(51*p.x));
                    float ember = band(frac(p.y*.35-speck-t*(.3+speck))-.5,.015)*step(.81,speck);
                    float rim = band(iris,.19);
                    float shine = saturate(rim+.18*shaft+ember)*pulse;
                    return half4(lerp(night,lerp(tint,float3(1,.96,.75),.7),saturate(shine*1.6)),
                        saturate(smoothstep(-.15,.04,iris)+shine*.68));
                }
                // Two counter-rotating streams curl into the same dark core.
                float outgoing = step(mode,3.5);
                float reach = lerp(t,1-t,outgoing);
                float spin = a+dist*3.1+t*3.7;
                float swirl = sin(spin*3)+.36*sin(7*a-5*dist-9*t);
                float gap = dist+.056*swirl*pulse+.23-1.52*reach;
                float ring = band(gap,.15)+.43*band(gap+.12,.035)+.54*band(gap-.085,.012);
                float3 colour = lerp(aqua,amber,smoothstep(-.45,.45,cos(spin)));
                float beam = pow(saturate(.52+.48*sin(33*a+5*spin)),9)*band(gap,.36);
                return half4(lerp(night,colour,saturate((ring+.28*beam)*pulse)),
                    saturate(smoothstep(-.10,.055,gap)+pulse*(ring*.76+.36*beam)));
            }
            ENDCG
        }
    }
}
