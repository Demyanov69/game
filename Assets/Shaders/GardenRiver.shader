Shader "Echo/GardenRiver"
{
    Properties
    {
        [Normal] _NormalMapTexture ("Ripples", 2D) = "bump" {}
        _Day ("Garden", Color) = (.245,.433,.45,1)
        _Night ("Ruins", Color) = (.047,.123,.163,1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _NormalMapTexture;
            half3 _Day, _Night;
            half _EchoWorldBlend;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float2 shore = mul(unity_ObjectToWorld,v.vertex).xz;
                o.uv = shore * float2(.076,.15) + float2(0,_Time.y*.045);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                half2 ripple = UnpackNormal(tex2D(_NormalMapTexture,i.uv)).xy;
                half wave = dot(ripple,half2(.6,.8));
                half3 water = lerp(_Day,_Night,_EchoWorldBlend);
                water *= .95 + .13*smoothstep(-.05,.05,wave);
                water += half3(.12,.15,.14)*smoothstep(.24,.31,wave);
                fixed4 c = fixed4(water,1);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
}
