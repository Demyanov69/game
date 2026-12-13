Shader "Echo/Runestone"
{
    Properties
    {
        _MainTex ("Carved stone, ice or oak", 2D) = "white" {}
        _Presence ("0 shared, 1 sun, 2 moon", Float) = 0
        _Ice ("Ice facets", Float) = 0
        _NextStep ("Next landing direction, lane and phase", Vector) = (0,0,0,0)
        _BreakAt ("Crumble deadline", Float) = -1
        _Rotor ("Marked rotor radius", Float) = 0
        _Wood ("Oak", Float) = 0
        _Ferry ("Shuttle rails", Float) = 0
        _SpikeGrid ("Columns, rows, warning state", Vector) = (0,0,0,0)
    }

    SubShader
    {
        // Local axes and dimensions must follow the deck, including on the ceiling.
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "EchoShift.cginc"
            sampler2D _MainTex;
            float4 _NextStep; // slope, safe offset, next phase, launch boost
            float _Presence, _Ice, _Wood, _Rotor, _BreakAt, _Ferry;
            float4 _SpikeGrid;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 size : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 world : TEXCOORD3;
                half reveal : TEXCOORD4;
                UNITY_FOG_COORDS(5)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                half phase = _Presence < .5 ? 1 : (_Presence < 1.5 ? 1 - _EchoWorldBlend : _EchoWorldBlend);
                // The walkable top reaches its exact physical size by the world crossover.
                o.reveal = smoothstep(0,.5,phase);
                o.local = v.vertex.xyz;
                o.normal = v.normal;
                o.size = float3(length(unity_ObjectToWorld._m00_m10_m20),
                                length(unity_ObjectToWorld._m01_m11_m21),
                                length(unity_ObjectToWorld._m02_m12_m22));
                v.vertex.xz *= lerp(.03, 1.0, o.reveal);
                v.vertex.y = (v.vertex.y + .5) * o.reveal - .5;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            half inside(float d, float aa) { return 1.0 - smoothstep(-aa,aa,d); }

            half sigil(float2 p, float aa)
            {
                float2 a = abs(p);
                float r = length(p);
                // Open lozenge, eight-ray sun, crescent with a small star.
                if (_Presence < .5) return inside(abs(a.x+a.y-.61)-.084,aa);
                if (_Presence < 1.5)
                {
                    float axis = min(min(a.x,a.y), abs(a.x-a.y)*.7071);
                    float ray = max(axis-.075,abs(r-.73)-.168);
                    return inside(min(r-.405,ray),aa);
                }
                float moon = max(length(p + float2(.06,0))-.73, .636-length(p-float2(.225,.18)));
                float2 star = abs(p - float2(.40,.23));
                return inside(min(moon,star.x+star.y*.76-.17),aa);
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 q = i.local.xz * i.size.xz;
                float width = min(i.size.x,i.size.z);
                // On rotors the world emblem marks the safe side.
                float2 p = (q + float2(.87 * _Rotor,0)) / (width * lerp(.375,.27,_Rotor));
                float aa = max(.012, .6 * fwidth(p.x) + .6 * fwidth(p.y));
                float2 margin = (.5 - abs(i.local.xz)) * i.size.xz;
                float rim = min(margin.x, margin.y) / min(1.0,width);
                float edgeAA = max(.003, fwidth(rim)*.54);
                half face = step(.8,i.normal.y);
                half sharedDeck = 1 - step(.5,_Presence);
                half moon = step(1.5,_Presence);
                half3 ink = lerp(half3(1,.73,.19),half3(.15,1,.96),moon);
                ink = lerp(ink,half3(.83,.85,.85),sharedDeck);
                half3 rock = lerp(half3(.64,.36,.115),half3(.09,.24,.40),moon);
                half3 neutral = lerp(half3(.55,.53,.49),half3(.36,.39,.45),_EchoWorldBlend);
                rock = lerp(rock,lerp(neutral,half3(.47,.29,.145),_Wood),sharedDeck);
                float2 uv = face > .5 ? q : float2(abs(i.normal.x)>.5 ? q.y : q.x, i.local.y * i.size.y);
                half grain = tex2D(_MainTex, uv*.66).r;
                half3 color = rock * (.53 + grain * 1.04);
                // A bright top bevel, inlaid stripe around all four sides and recessed centre.
                half band = inside(abs(rim-.094)-.024,edgeAA);
                half trim = inside(rim-.147,edgeAA);
                half bevel = inside(rim-.034,edgeAA);
                half symbol = sigil(p,aa);
                half disk = inside(length(p)-1,aa);
                half running = inside(abs(i.local.y-.19)-.095,.019);
                half3 body = color * (.44 + .34*i.local.y);
                body += running * ink * lerp(.97,.42,sharedDeck);
                half3 top = color * (1 - .5*trim - .21*disk);
                top += ink * (bevel*.54 + .84*band + .91*symbol);
                half iceLine = saturate(1 - abs(frac((q.x+.6*q.y)*2.4)-.5) * 13);
                top += _Ice * half3(.15,.35,.47) * (.8 + .5*iceLine) * (1 - symbol);
                [branch] if (_Rotor > .5)
                {
                    float zone = length(q-float2(.84,0));
                    half ring = inside(abs(zone-.84)-.044, .014);
                    half bars = step(.58,frac((q.x+q.y)*3.1));
                    top = lerp(top,half3(.34,.075,.025),inside(zone-.84,.01)*(.52+.28*bars));
                    top = lerp(top,half3(1,.21,.036),ring);
                }
                [branch] if (_BreakAt >= 0)
                {
                    half warning = _BreakAt > 0 ? saturate(1-(_BreakAt-_Time.y)) : 0;
                    half split = abs(frac(p.x*1.68 + abs(p.y+.1)*.84)-.5);
                    half fracture = inside(split-.026-.06*warning,.016);
                    top = lerp(top,lerp(half3(.13,.065,.09), half3(1,.19,.015),warning),
                        fracture*(1-symbol));
                    body += warning*half3(.68,.075,.015);
                }
                [branch] if (_Ferry > .5)
                {
                    float2 rail = float2(abs(q.x)-i.size.x*.344,q.y);
                    float dash = abs(frac((rail.y + abs(rail.x)*.82)*2.1-_Time.y*1.08)-.5);
                    half arrows = inside(max(abs(rail.x)-.20,max(abs(rail.y)-.75,dash-.121)),.016);
                    top = lerp(top,half3(1,.67,.21),arrows);
                }
                [branch] if (_SpikeGrid.x > .5)
                {
                    // Same spacing as the shared spike mesh. The perimeter is
                    // readable from the previous jump and from either side.
                    float2 cell = abs(frac((i.local.xz+.5)*_SpikeGrid.xy)-.5);
                    float slot = max(cell.x,cell.y);
                    half bore = inside(slot-.296,.022);
                    half collar = inside(abs(slot-.327)-.037,.018);
                    half alarm = _SpikeGrid.z;
                    half flash = .66 + .34*cos(_Time.y*25);
                    half3 edge = alarm < .5 ? half3(.15,.94,.57) :
                        (alarm < 1.5 ? half3(1,.64,.035)*flash : half3(1,.064,.017));
                    top = color*.6 + half3(.30,.27,.25)*collar;
                    top = lerp(top,half3(.047,.031,.026),bore);
                    top = lerp(top,edge,inside(rim-.064,edgeAA));
                    top += edge * .33 * collar;
                    body = lerp(color*.41,edge,running);
                }
                [branch] if (_NextStep.z > .5)
                {
                    if (_NextStep.w > .5)
                    {
                        // Paired violet chevrons sit either side of the world emblem.
                        float2 rail = float2(abs(q.x)-i.size.x*.344, q.y);
                        float chevron = abs(frac((rail.y + abs(rail.x)*.83)*2.65)-.5);
                        float pulse = .76+.24*sin(6.0*_Time.y-rail.y*4.0);
                        half arrows = inside(max(abs(rail.x)-.185, max(abs(rail.y)-.54, chevron-.119)),.016);
                        top = lerp(top,half3(.76,.44,1)*pulse,arrows);
                        body = lerp(body,half3(.72,.36,1)*pulse,running);
                    }
                    float2 at = q - float2(_NextStep.y, i.size.z*.5 - .245);
                    float2 arrow = float2(at.x - _NextStep.x*at.y, at.y + _NextStep.x*at.x);
                    float notch = max(abs(arrow.x)-min(.252,i.size.x*.295),
                                      abs(arrow.y + abs(arrow.x)*.54 - .065)-.044);
                    half3 guide = _NextStep.z < 1.5 ? half3(1,.74,.16) : half3(.12,1,.96);
                    top = lerp(top,half3(.035,.024,.018),inside(notch-.027,.013));
                    top = lerp(top,guide,inside(notch,.013));
                }
                color = lerp(body,top,face);
                half arc = saturate(1 - abs(length(p) - i.reveal*2.35) * 3);
                color += (1-sharedDeck) * _EchoTransitionPulse * ink * (arc*.66 + (1-i.reveal)*.56);
                color += EchoCrest(i.world)*.55;
                UNITY_APPLY_FOG(i.fogCoord,color);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
