Shader "Echo/WorldSurfaceSkin"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Culling", Float) = 2
        [PerRendererData] _GateWorld ("Gate world", Float) = 0
        _MainTex ("Original asset albedo atlas", 2D) = "white" {}
        _Color ("Original asset tint", Color) = (1,1,1,1)
        _DarkTint ("Dark-world mineral coloration", Color) = (0.54,0.65,0.73,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 220
        Cull [_Cull]
        ZWrite On
        Blend Off
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd nolightmap noshadow
        #pragma target 3.0
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        fixed4 _Color, _DarkTint;
        float _GateWorld;
        #include "EchoShift.cginc"
        #include "BridgePhase.cginc"
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
        };
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed3 original = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            half world = smoothstep(.04, .96, saturate(_EchoWorldBlend));
            half value = dot(original, half3(.22,.67,.11));
            half3 night = lerp(original, value.xxx, .42) * _DarkTint.rgb;
            o.Albedo = lerp(original, night, world);
            o.Emission = EchoCrest(IN.worldPos) + o.Albedo * (.055 + world * .16);
            if (_GateWorld > .5)
            {
                half edge = BridgePhase(IN.worldPos,PhaseAmount(_GateWorld,_EchoWorldBlend));
                o.Emission += edge * (_GateWorld > 1.5 ? half3(.1,1.6,1.4) : half3(1.6,.89,.16));
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
