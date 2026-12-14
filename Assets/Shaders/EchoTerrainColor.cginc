#ifndef ECHO_TERRAIN_COLOR
#define ECHO_TERRAIN_COLOR
sampler2D _EchoTerrainDark;
#include "EchoShift.cginc"

#ifndef ECHO_GROUND_MESH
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
#endif

fixed3 EchoTerrainColor(fixed3 albedo, float2 terrainUV)
{
    // Keep the painted trail readable while muting small colour variations.
    half value = dot(albedo,half3(.26,.59,.15));
    albedo = lerp(albedo,value*half3(1.05,1,.88),.32);
    half night = smoothstep(.04, .96, saturate(_EchoWorldBlend));
    [branch] if (night > 0)
    {
        fixed3 earth = tex2D(_EchoTerrainDark, terrainUV * 32.0).rgb;
        return lerp(albedo, lerp(albedo, earth, .78) * fixed3(.55,.69,.76), night);
    }
    return albedo;
}
#endif
