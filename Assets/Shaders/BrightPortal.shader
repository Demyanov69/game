Shader "Echo/BrightPortal"
{
    Properties
    {
        _Color ("Rift energy", Color) = (.06,.95,.85,1)
        _Offering ("Empty, carrying or filled", Float) = 0
        _Activation ("Portal energy", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Activation, _Offering;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) {v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            float noise(float2 p)
            {
                return frac(sin(dot(floor(p),float2(127.1,311.7)))*43758.5453);
            }
            half stroke(float distance, float width, float aa)
            {
                return 1 - smoothstep(width-aa,width+aa,abs(distance));
            }

            // Before the opening, the empty socket echoes the orb's size and colour.
            // Two streams travel into it. When full, its core stays lit until the
            // gate opens (in the maze, the staff still needs to be placed).
            half4 sealedGate(float2 p, float time)
            {
                float2 q = p * float2(1.35,1.72);
                float r = length(q);
                float aa = clamp(fwidth(r)*.65,.006,.05);
                float pulse = .5 + .5*sin(time*3.1);
                half ready = step(.5,_Offering);
                half full = step(1.5,_Offering);
                float arch = max(length(float2(q.x,max(q.y-.49,0)*1.17))-1.22,-1.47-q.y);
                half outline = stroke(arch,.036,aa) + .58*stroke(arch+.103,.011,aa);
                half aura = saturate(1 - abs(arch)*4.5);
                float angle = atan2(q.y,q.x+.00001);
                half socket = stroke(r-.48,.031,aa);
                half orbit = stroke(r-.586,.014,aa)*smoothstep(-.65,.15,cos(4*angle-time*1.6));
                half glint = saturate(1-abs(r-.48)*6.5);
                float2 a = abs(q);
                float progress = frac(time*.87);
                float arrow = a.x - (.985-.28*progress) - .8*a.y;
                half inward = stroke(arrow,.027,aa) * (1-smoothstep(.115,.15,a.y)) * sin(progress*3.14159);
                float2 crown = float2(a.x,abs(q.y-1.18));
                half gold = stroke(crown.x+.66*crown.y-.14,.03,aa);
                half core = full * (1-smoothstep(.28,.46,r));
                half rim = outline+socket+orbit+inward*ready*(1-full);
                half ripple = stroke(r-(.82-.32*progress),.016,aa) *
                    sin(progress*3.14159) * ready * (1-full);
                half3 teal = half3(.10,1,.87);
                half3 base = half3(.026,.066,.094) + teal*(.14*aura + .13*glint);
                half3 rgb = base + teal*(.59+.20*pulse+.38*ready)*rim;
                rgb += half3(.52,1,1)*ripple + half3(.56,.84,.91)*glint*ready*.53;
                rgb += half3(1,.68,.22)*gold + half3(.71,1,1)*core;
                half veil = (1-smoothstep(-aa,aa,arch)) * (.56 + .23*(1-smoothstep(.42,.48,r)));
                half alpha = saturate(veil+rim+gold+core+.35*aura);
                return half4(rgb,alpha);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv*2.0-1.0;
                float time = _Time.y;
                half4 closed = sealedGate(p,time);
                [branch] if (_Activation <= 0) return closed;
                float wiggle = .045*sin(p.y*15.0+time*3.8)+.025*sin(p.y*25.0-time*2.7);
                float ellipse = length(float2((p.x+wiggle)*1.12,p.y*.91));
                float mask = 1.0-smoothstep(.86,1.0,ellipse);
                float edge = smoothstep(.63,.92,ellipse)*(1.0-smoothstep(.96,1.01,ellipse));
                float flowing = sin(p.x*19.0+sin(p.y*17.0+time*2.0)*2.5+time*4.0);
                float filaments = pow(saturate(.5+.5*flowing),5.0);
                float spiral = sin(16.0*length(p)+atan2(p.y,p.x)*5.0-time*3.8);
                float star = noise(i.uv*110.0+time*.22);
                float arcs = smoothstep(.80,.98,sin((p.y+sin(p.x*4.0+time))*29.0+time*6.0));
                fixed3 bright = lerp(float3(.02,.13,.20),float3(.13,1.0,.82),filaments*.8+.35);
                bright += float3(.48,1.0,1.0)*edge*2.8;
                bright += float3(.7,.9,1.0)*(spiral*.5+.5)*.25;
                bright += float3(.5,1.0,.8)*arcs*.2;
                bright += float3(1.0,1.0,1.0)*step(.998,star)*.7;
                bright *= _Color.rgb * (1.15 + _Activation * 2.5);
                float alpha = saturate(mask * (.75 + filaments*.22) + edge*.85);
                return lerp(closed, fixed4(bright,alpha), smoothstep(0,.82,_Activation));
            }
            ENDCG
        }
    }
    Fallback "Unlit/Transparent"
}
