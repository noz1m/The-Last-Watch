#ifndef LAST_WATCH_CANOPY
#define LAST_WATCH_CANOPY
// Linear radiance at the night shift's moon intensity, plus the daylight
// contribution. Instanced trees have probes disabled, so use the same
// reference for the textured foliage and the solid horizon silhouettes.
half3 CanopyRadiance()
{
    half3 daylight = max(0.0h, GetMainLight().color - half3(.146h,.177h,.237h));
    return half3(.010h,.025h,.008h) + daylight * half3(.026h,.065h,.018h);
}
#endif
