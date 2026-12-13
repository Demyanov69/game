#ifndef ECHO_SHIFT_INCLUDED
#define ECHO_SHIFT_INCLUDED
float _EchoWorldBlend;
float4 _EchoTransitionOrigin;
float _EchoTransitionDirection;
float _EchoTransitionPulse;
float _EchoTransitionProgress;

// The crest is evaluated in the existing opaque pass. No camera copy, depth
// texture or extra draw is needed, and stable worlds skip the distance work.
half3 EchoCrest(float3 position)
{
    [branch] if (_EchoTransitionPulse <= .0001) return half3(0,0,0);
    float t = _EchoTransitionProgress;
    float d = distance(position, _EchoTransitionOrigin.xyz) - t * (11.0 + 24.0 * t);
    half front = saturate(1.0 - abs(d) * .55);
    half edge = saturate(1.0 - abs(d) * 4.0);
    half trail = saturate(1.0 - abs(d + 2.2) * 1.65);
    half3 tint = _EchoTransitionDirection > 0 ? half3(.12,.95,.90) : half3(1,.70,.23);
    return _EchoTransitionPulse * (tint * (front*front*.53 + trail*.13) + edge*.19);
}
#endif
