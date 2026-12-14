#ifndef ECHO_TERRAIN_COLOR
#define ECHO_TERRAIN_COLOR
sampler2D _Grass, _Trail, _DarkGrass, _EchoTerrainDark;
#include "EchoShift.cginc"

// Same path mask and metre scale in both worlds. Never stack two soil
// patterns in a settled world, even along the edge of the path.
half3 EchoTerrainColor(half path, float2 uv)
{
    half night = smoothstep(.04, .96, saturate(_EchoWorldBlend));
    half3 day = 0;
    [branch] if (night < 1)
    {
        day = lerp(tex2D(_Grass, uv).rgb, tex2D(_Trail, uv).rgb, path);
        half value = dot(day,half3(.26,.59,.15));
        day = lerp(day,value*half3(1.05,1,.88),.32);
    }
    [branch] if (night > 0)
    {
        half3 grass = tex2D(_DarkGrass, uv).rgb * half3(.9,.91,1.22);
        half3 trail = tex2D(_EchoTerrainDark, uv).rgb * half3(.74,.87,.96);
        return lerp(day, lerp(grass, trail, path), night);
    }
    return day;
}
#endif
