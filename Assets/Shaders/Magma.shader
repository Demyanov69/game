Shader "Echo/Magma"
{
    Properties
    {
        _MainTex ("Basalt with fissures", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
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
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz * .161;
                float t = _Time.y;
                float2 uv = p + float2(.012, -.018) * t;
                half3 a = tex2D(_MainTex, uv).rgb;
                float2 flow = float2(.8*p.x+.6*p.y, .8*p.y-.6*p.x);
                half3 b = tex2D(_MainTex, flow*.77 + float2(-.008,.014)*t + a.rg*.072).rgb;
                half seam = max(a.r - a.g, b.r - b.g);
                half heat = saturate(seam * 3.9 + (a.r + b.r)*.90 - .14);
                half3 basalt = lerp(half3(.32,.048,.028), half3(.225,.023,.067), _EchoWorldBlend);
                half3 molten = lerp(half3(1,.24,.042), half3(1,.10,.045), _EchoWorldBlend);
                half3 color = lerp(basalt,molten, smoothstep(.02,.31,heat));
                color = lerp(color, half3(1,.87,.32), smoothstep(.37,1,heat));
                color += EchoCrest(i.world)*.53;
                UNITY_APPLY_FOG(i.fogCoord,color);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}
