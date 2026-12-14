Shader "Echo/GardenGround"
{
    Properties
    {
        [PerRendererData] _Control ("Painted path", 2D) = "red" {}
        _Grass ("Meadow", 2D) = "white" {}
        _Trail ("Trail", 2D) = "white" {}
        _EchoTerrainDark ("Cursed soil", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Geometry-100" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "EchoTerrainColor.cginc"

            sampler2D _Control, _Grass, _Trail;
            float4 _Control_TexelSize;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 light : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                half3 normal = UnityObjectToWorldNormal(v.normal);
                half sun = saturate(dot(normal, _WorldSpaceLightPos0.xyz));
                o.light = ShadeSH9(half4(normal, 1)) + _LightColor0.rgb * sun;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 maskUV = i.uv + (.5 - i.uv) * _Control_TexelSize.xy;
                half path = tex2D(_Control, saturate(maskUV)).g;
                float2 outside = max(abs(i.uv-.5)-.5, 0);
                path *= saturate(1 - 48 * max(outside.x,outside.y));
                // Both terrain layers repeat every five metres on a 100 m tile.
                float2 uv = i.uv * 20;
                fixed3 painted = lerp(tex2D(_Grass, uv).rgb, tex2D(_Trail, uv).rgb, path);
                half3 albedo = EchoTerrainColor(painted, i.uv);
                // Keep the painted trail legible after the bridge appears.
                half3 moonlight = half3(.04, .087, .105) * path * saturate(_EchoWorldBlend);
                fixed4 c = fixed4(albedo * i.light + moonlight + EchoCrest(i.world), 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
