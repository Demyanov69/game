#ifndef BRIDGE_PHASE_INCLUDED
#define BRIDGE_PHASE_INCLUDED
// The same 12.5 cm fragments appear on the bridge, decks and portcullises.
// Stable surfaces skip the mask. Only the visible side of a cut glows.
half BridgePhase(float3 world, float visibility)
{
    [branch] if (visibility >= .99999) return 0;
    float3 p = floor(world * 8.0 + float3(.37,.13,.73));
    p = frac(p*.1031);
    p += dot(p,p.yzx+33.33);
    float noise = frac((p.x+p.y)*p.z);
    float cut = visibility - noise;
    clip(cut);
    return saturate(1.0 - cut*16.0);
}
float PhaseAmount(float presence, float blend)
{
    return presence < .5 ? 1 : (presence < 1.5 ? 1-blend : blend);
}
#endif
