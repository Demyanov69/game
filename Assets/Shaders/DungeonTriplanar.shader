Shader "Echo/DungeonTriplanar"
{
    Properties
    {
        _Color ("Light world tint", Color) = (1,1,1,1)
        _TorchTint ("Sconce colour", Color) = (1,.68,.32,1)
        _DarkColor ("Dark world tint", Color) = (0.84,0.9,1,1)
        _MainTex ("Original light-world texture", 2D) = "white" {}
        _DarkTex ("Alternative dark-world texture", 2D) = "gray" {}
        _TileScale ("Texture repetitions per metre", Range(.2,5)) = 1.5
        _WallRatio ("Stone course width to height", Float) = 1
        _VertexShade ("Use carved trim colors", Float) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .20
        _DarkGlow ("Subtle dark-world mineral glow", Range(0,1)) = .02
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd nolightmap noshadow
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D _DarkTex;
        fixed4 _Color;
        fixed4 _DarkColor, _TorchTint;
        half _TileScale, _Glossiness, _DarkGlow, _WallRatio, _VertexShade;
        #include "EchoShift.cginc"
        struct Input { float3 worldPos; float3 worldNormal; float4 color : COLOR; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            // Masonry faces have a clear projection axis. Use a single sample
            // in a stable world and blend two samples only during the shift.
            float3 n = abs(IN.worldNormal);
            float2 uv = (n.y >= max(n.x,n.z) ? IN.worldPos.xz :
                         n.x >= n.z ? IN.worldPos.zy : IN.worldPos.xy) * _TileScale;
            if (n.y < .5) uv.y *= _WallRatio;
            half world = smoothstep(.08, .92, saturate(_EchoWorldBlend));
            fixed3 dark = 0;
            [branch] if (world > 0) dark = tex2D(_DarkTex, uv).rgb;
            fixed3 albedo = dark * _DarkColor.rgb;
            [branch] if (world < 1)
                albedo = lerp(tex2D(_MainTex, uv).rgb * _Color.rgb, albedo, world);
            half3 stone = lerp(half3(1,1,1), IN.color.rgb, _VertexShade);
            o.Albedo = albedo * stone;
            half fissure = saturate((dark.r - dark.g * 1.35) * 3.0);
            o.Emission = world * (dark * float3(.14,.54,.48) * _DarkGlow +
                fissure * float3(.30,.055,.11));
            half glow = _VertexShade * IN.color.a;
            half3 torch = lerp(_TorchTint.rgb * half3(.46,.35,.21), half3(.115,.073,.285), world);
            half pool = saturate((.85 - IN.worldPos.y)*.31) * (1 - n.y*.83);
            o.Emission += glow * torch * (.52 + albedo) + pool * half3(.41,.074,.019);
            o.Emission += EchoCrest(IN.worldPos);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
