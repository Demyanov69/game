Shader "Echo/Watcher"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "IgnoreProjector"="True" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "EchoShift.cginc"

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 gaze : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.vertex.xy + .5;
                // Local basis stays upright even around a bend. Gaze and blink
                // cost four vertex evaluations, with no per-frame CPU scripts.
                float3 anchor = mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
                float3 delta = _WorldSpaceCameraPos.xyz - anchor;
                float3 view = delta * rsqrt(max(.01, dot(delta,delta)));
                float2 look = float2(dot(view,UnityObjectToWorldDir(float3(1,0,0))),
                                     dot(view,UnityObjectToWorldDir(float3(0,1,0))));
                float seed = frac(dot(anchor, float3(.3749,.5931,.1327)));
                float cycle = 3.8 + 4.5 * seed;
                float t = frac(_Time.y / cycle + seed);
                float blink = smoothstep(.026,.16,abs(t-.5) * cycle);
                float breath = .87 + .13 * sin(2.4 * _Time.y + 31 * seed);
                o.gaze = float4(look * float2(.118,.05), blink, breath);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                half night = smoothstep(.46,.93,_EchoWorldBlend);
                clip(night-.001);
                float2 p = (i.uv-.5)*float2(2.2,1);
                float side = sign(p.x);
                float x = abs(p.x)-.425;
                float y = p.y-.21*x;
                float2 q = float2(x*side, y)-i.gaze.xy;
                float d = length(q);
                float lid = saturate(1-x*x*10.4);
                float edge = (.124*lid*i.gaze.z) - abs(y + .022*lid);
                float aa = max(.002, fwidth(y) * .65);
                float openEye = smoothstep(-aa,aa,edge) * lid * i.gaze.z;
                float iris = 1-smoothstep(.094-aa,.094+aa,d);
                float slit = 1-smoothstep(.019-aa,.019+aa,abs(q.x)+q.y*q.y*1.72);
                float glint = 1-smoothstep(.009,.017+aa,length(q-float2(-.024,.034)));
                float halo = exp2(-18*x*x - 42*y*y);
                half3 ember = half3(1,.049,.015) * (.54 + .46*lid);
                half3 ring = lerp(half3(1,.23,.015),half3(1,.88,.48),saturate(1-d*10));
                float veins = .83+.17*cos(129*q.x+37*q.y);
                half3 eye = lerp(ember,ring*veins,iris) * (1-slit) + glint;
                half3 color = eye*openEye + half3(.43,.012,.02)*halo*(1-openEye)*i.gaze.z;
                float socket = exp2(-8*x*x-19*y*y);
                half fade = saturate(6*(.5-max(abs(i.uv.x-.5),abs(i.uv.y-.5))));
                fixed4 c = fixed4(color*i.gaze.w, night*fade*saturate(1.38*socket+openEye));
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
