#ifndef LAST_WATCH_RESERVE_FOG_LIGHTING
#define LAST_WATCH_RESERVE_FOG_LIGHTING

// Lighting.hlsl supplies the directional light and URP's optional shadow sampling.
// Optics contains extinction per metre, layer height, height falloff and step count.
half4 IntegrateReserveFog(float3 eye, float3 hit, float4 optics, half3 tint)
{
    float3 ray = hit - eye;
    float hitDistance = length(ray);
    // Near-field clearance keeps cabin equipment readable.
    if (hitDistance < 8.0 || optics.x <= .000001) return 0;
    ray /= hitDistance;
    float maxDistance = min(hitDistance, 1550.0);
    int steps = (int)optics.w;
    float stepLength = (maxDistance - 8.0) / steps;
    Light sun = GetMainLight();
    float alignment = saturate(dot(ray, sun.direction));
    half forwardScatter = .10h + .35h * alignment * alignment * alignment * alignment;
    float transmission = 1.0;
    half3 scattered = 0.0h;

    // World-anchored drifting strata integrated to the first opaque surface.
    // Use bounded steps (including for sky pixels) to keep CCTV rendering cheap.
    UNITY_LOOP
    for (int i = 0; i < steps; ++i)
    {
        float distanceToSample = 8.0 + (i + .5) * stepLength;
        float3 samplePosition = eye + ray * distanceToSample;
        float height = max(0.0, samplePosition.y - optics.y);
        float layer = exp2(-height / optics.z);
        float2 drift = samplePosition.xz * .021 + _Time.y * float2(.04, -.03);
        float cloud = .83 + .12 * sin(drift.x + sin(drift.y)) + .07 * sin(drift.y * 1.7 + drift.x * .5);
        float density = optics.x * (.16 + .84 * layer) * cloud;
        float segmentTransmission = exp(-density * stepLength);
        half shadow = 1.0h;
        #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
            shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(samplePosition));
        #endif
        half3 illumination = tint * (.78h + sun.color * forwardScatter * shadow);
        scattered += (half)(transmission * (1.0 - segmentTransmission)) * illumination;
        transmission *= segmentTransmission;
    }
    return half4(scattered, 1.0 - transmission);
}

#endif
