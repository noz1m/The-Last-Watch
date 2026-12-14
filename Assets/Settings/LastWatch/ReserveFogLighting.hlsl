#ifndef LAST_WATCH_RESERVE_FOG_LIGHTING
#define LAST_WATCH_RESERVE_FOG_LIGHTING

// Integrate a constant lowland layer and an exponential layer above it.
// Sorting the endpoint heights also handles rays looking down from a tower.
float ReserveFogMeanDensity(float startHeight, float endHeight, float falloff)
{
    float low = min(startHeight, endHeight);
    float high = max(startHeight, endHeight);
    float span = high - low;
    float inverseScale = 0.69314718 / falloff;
    if (span < .01 * falloff)
        return exp(-max(0.0, (low + high) * .5) * inverseScale);

    float below = max(0.0, min(high, 0.0) - low);
    float lowDensity = exp(-max(low, 0.0) * inverseScale);
    float highDensity = exp(-max(high, 0.0) * inverseScale);
    return (below + (lowDensity - highDensity) / inverseScale) / span;
}

half4 IntegrateReserveFog(float3 eye, float3 hit, float4 optics, half3 tint)
{
    float3 ray = hit - eye;
    float hitDistance = length(ray);
    if (hitDistance <= 5.0 || optics.x <= .000001) return 0;

    // Bound the ray even for sky pixels, and leave a soft clear zone in the cabin.
    float distance = min(hitDistance, 1800.0);
    float3 direction = ray / hitDistance;
    float startHeight = eye.y + direction.y * 5.0 - optics.y;
    float endHeight = eye.y + direction.y * distance - optics.y;
    float layer = ReserveFogMeanDensity(startHeight, endHeight, optics.z);
    float opticalDepth = optics.x * (distance - 5.0) * (.09 + .91 * layer);
    float opacity = 1.0 - exp(-opticalDepth * smoothstep(5.0, 24.0, distance));

    // Use broad forward scattering without discrete shadow samples along the ray.
    // Adjacent pixels on thin foliage get continuous extinction up to their own depth.
    Light sun = GetMainLight();
    float alignment = saturate(dot(direction, sun.direction));
    float forwardScatter = alignment * alignment;
    half3 illumination = tint * (.83h + min(sun.color, 1.0h) * (.20h * forwardScatter * forwardScatter));
    return half4(illumination * opacity, opacity);
}

#endif
