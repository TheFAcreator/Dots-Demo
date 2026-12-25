
#ifndef WATER_REFLECTIONS_INCLUDED
#define WATER_REFLECTIONS_INCLUDED

#ifndef SHADERGRAPH_PREVIEW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
#endif

void WaterReflection_float(
    float3 NormalWS,
    float3 ViewDirWS,
    float3 PositionWS,
    float2 ScreenUV,
    float Smoothness,
    float FresnelPower,
    float WaterF0,
    float ReflectionStrength,
    out float3 Reflection
)
{
#ifdef SHADERGRAPH_PREVIEW

        Reflection = float3(0, 0, 0);

#else

    float3 N = normalize(NormalWS);
    float3 V = normalize(ViewDirWS);

    float3 ReflectionDirection = reflect(-V, N);

    float NdotV = saturate(dot(N, V));

    float Fresnel = WaterF0 +
            (1.0 - WaterF0) *
            pow(1.0 - NdotV, FresnelPower);

    float3 EnvironmentReflection =
            GlossyEnvironmentReflection(
                ReflectionDirection,
                PositionWS,
                1.0 - saturate(Smoothness),
                1.0,
                ScreenUV
            );

    Reflection =
            EnvironmentReflection *
            Fresnel *
            ReflectionStrength;

#endif
}

#endif
