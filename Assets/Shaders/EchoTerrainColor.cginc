#ifndef ECHO_TERRAIN_COLOR
#define ECHO_TERRAIN_COLOR
sampler2D _EchoTerrainDark;
#include "EchoShift.cginc"

// These Lambert passes use vertex normals, leaving the last two components
// of tc free after Unity has expanded its instanced terrain patch.
void EchoTerrainVert(inout appdata_full v, out Input data)
{
    SplatmapVert(v, data);
    data.tc.zw = mul(unity_ObjectToWorld, v.vertex).xz;
}
half3 GroundCrest(float4 tc)
{
    return EchoCrest(float3(tc.z, _EchoTransitionOrigin.y, tc.w));
}

fixed3 EchoTerrainColor(fixed3 albedo, float2 terrainUV)
{
    half night = smoothstep(.04, .96, saturate(_EchoWorldBlend));
    [branch] if (night > 0)
    {
        fixed3 earth = tex2D(_EchoTerrainDark, terrainUV * 32.0).rgb;
        return lerp(albedo, lerp(albedo, earth, .78) * fixed3(.55,.69,.76), night);
    }
    return albedo;
}
#endif
