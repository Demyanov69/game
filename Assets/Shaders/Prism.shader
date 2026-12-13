Shader "Echo/Prism"
{
    Properties
    {
        _Presence ("0 shared, 1 sun, 2 moon", Float) = 0
        _Weak ("Unstable reflection", Float) = 0
        _BreakAt ("Shatter deadline", Float) = 0
        _Scatter ("Shard flight", Float) = -1
        _Stone ("Stone debris", Float) = 0
        _NextStep ("Next landing", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "EchoShift.cginc"

            float _Presence, _Weak, _BreakAt, _Scatter, _Stone;
            float4 _NextStep;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                float seed : TEXCOORD3;
                UNITY_FOG_COORDS(4)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.local = v.vertex.xyz;
                o.normal = v.normal;
                o.seed = 0;
                if (_Scatter >= 0)
                {
                    float t = _Scatter;
                    float2 at = v.texcoord.xy;
                    float seed = frac(sin(dot(at,float2(48.531,32.119)))*741.23);
                    o.seed = seed;
                    float sn,cs;
                    sincos((seed-.5)*t*11,sn,cs);
                    float2 piece = v.vertex.xz-at;
                    v.vertex.xz = at*(1+.92*t)+float2(piece.x,cs*piece.y)*(1-.55*t);
                    // Gravity acts along the local negative Y of the pane.
                    v.vertex.y += (piece.y*sn*1.65 + seed*.92*t - 2.45*t*t) /
                        max(.1,length(unity_ObjectToWorld._m01_m11_m21));
                }
                else
                {
                    float phase = _Presence<.5 ? 1 : (_Presence<1.5 ? 1-_EchoWorldBlend : _EchoWorldBlend);
                    float reveal = smoothstep(0,.5,phase);
                    v.vertex.xz *= lerp(.03,1,reveal);
                    v.vertex.y = (v.vertex.y+.5)*reveal-.5;
                }
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            half stroke(float d,float w,float aa)
            {
                return 1-smoothstep(w-aa,w+aa,abs(d));
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 p = i.local.xz * 2;
                float r = length(p);
                half3 tint = _Presence < .5 ? half3(.68,.81,1) :
                    (_Presence < 1.5 ? half3(1,.70,.14) : half3(.06,1,.91));
                half3 col;
                half alpha;
                if (_Scatter >= 0)
                {
                    col = lerp(half3(.52,.92,1),half3(.66,.44,.28),_Stone)*(.61+.71*i.seed);
                    alpha = .95*(1-smoothstep(.55,1,_Scatter));
                }
                else if (i.normal.y > .8)
                {
                    float edge = max(abs(p.x),abs(p.y));
                    float aa = clamp(fwidth(r)*.59,.006,.062);
                    half band = stroke(edge-.933,.031,aa);
                    half trim = stroke(edge-.81,.01,aa);
                    half corners = step(1.43,abs(p.x)+abs(p.y))*step(edge,.897);
                    half ring = stroke(r-.49,.052,aa);
                    half centre = stroke(abs(p.x)+abs(p.y)-.19,.042,aa);
                    if (_Presence > 1.5)
                    {
                        float crescent = max(length(p+float2(.03,0))-.26,
                            .223-length(p-float2(.09,.048)));
                        centre = 1-smoothstep(-aa,aa,crescent);
                    }
                    else if (_Presence > .5)
                    {
                        float2 a = abs(p);
                        float axis = min(min(a.x,a.y),abs(a.x-a.y)*.707);
                        float sun = min(r-.134,max(axis-.031,abs(r-.255)-.061));
                        centre = 1-smoothstep(-aa,aa,sun);
                    }
                    half crack = 0;
                    if (_BreakAt > 0)
                    {
                        float seam = p.x + .58*p.y + .41*abs(abs(p.y+.09)-.35);
                        float split = p.y-.32*p.x-.52*abs(p.x-.18);
                        crack = max(stroke(seam,.026,aa),stroke(split,.021,aa) * step(-.11,p.x));
                        crack += stroke(p.y+.49-.27*p.x,.016,aa)*step(.38,p.x);
                        ring *= step(.13,abs(seam))*step(.13,abs(split));
                        centre = 0;
                    }
                    float sweep = frac(p.x*.31+p.y*.19-_Time.y*.17);
                    half shine = stroke(sweep-.45,.027,.02)+.52*stroke(sweep-.34,.053,.025);
                    // Identical etching on both panes. Only a faint secondary
                    // reflection moves out of step before the first impact.
                    float echo = sweep-.56-.036*sin(_Time.y*3.1)*_Weak;
                    shine += .32*stroke(echo,.027,.014);
                    half polish = saturate(band + trim*.63 + corners*.65 + ring + centre);
                    half glow = _BreakAt>0 ? saturate(1-(_BreakAt-_Time.y)*6.25) : 0;
                    half3 baseColor = lerp(half3(.085,.17,.285),half3(.083,.064,.21),_EchoWorldBlend);
                    col = lerp(baseColor+tint*(.16+shine*.31),tint*1.13,polish);
                    alpha = saturate(.44 + shine*.11 + polish*.67);
                    col = lerp(col,half3(1,.47,.29)+glow*.52,saturate(crack));
                    alpha = saturate(alpha+crack*.62);
                    if (_NextStep.z>.5)
                    {
                        float2 a=p-float2(0,.681);
                        float2 b=float2(a.x-_NextStep.x*a.y,a.y+_NextStep.x*a.x);
                        half notch=step(abs(b.x),.22)*stroke(b.y+abs(b.x)*.49-.055,.039,aa);
                        col=lerp(col,_NextStep.z<1.5 ? half3(1,.74,.16) : half3(.12,1,.96),notch);
                        alpha=saturate(alpha+notch);
                    }
                }
                else
                {
                    half band = step(.265,abs(i.local.y));
                    col = tint*(.24+.52*band);
                    alpha = .56+.38*band;
                }
                col += EchoCrest(i.world)*.33;
                UNITY_APPLY_FOG(i.fogCoord,col);
                return fixed4(col,alpha);
            }
            ENDCG
        }
    }
}
