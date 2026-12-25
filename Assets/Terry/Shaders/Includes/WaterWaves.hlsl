
#ifndef WATER_WAVES_INCLUDED
#define WATER_WAVES_INCLUDED

void AddGerstnerWave(
    float3 PositionOS,
    float Time,
    float2 Direction,
    float Amplitude,
    float Wavelength,
    float Speed,
    float Steepness,
    inout float3 Displacement,
    inout float3 TangentX,
    inout float3 TangentZ
)
{
    float amplitude = max(Amplitude, 0.0);
    float wavelength = max(Wavelength, 0.001);

    if (amplitude <= 0.0001)
        return;

    float2 dir = normalize(Direction);

    float k = 6.28318530718 / wavelength;
    float c = sqrt(9.81 / k);

    float phase = k * (
        dot(dir, PositionOS.xz) - c * Speed * Time
    );

    float s = sin(phase);
    float co = cos(phase);

    float steepness = saturate(Steepness);

    float q = steepness / (k * amplitude);

    Displacement += float3(
        q * amplitude * dir.x * co,
        amplitude * s,
        q * amplitude * dir.y * co
    );

    TangentX += float3(
        -steepness * dir.x * dir.x * s,
        amplitude * k * dir.x * co,
        -steepness * dir.x * dir.y * s
    );

    TangentZ += float3(
        -steepness * dir.x * dir.y * s,
        amplitude * k * dir.y * co,
        -steepness * dir.y * dir.y * s
    );
}

void GerstnerWaves_float(
    float3 PositionOS,
    float Time,

    float2 Direction1,
    float Amplitude1,
    float Wavelength1,
    float Speed1,
    float Steepness1,

    float2 Direction2,
    float Amplitude2,
    float Wavelength2,
    float Speed2,
    float Steepness2,

    float2 Direction3,
    float Amplitude3,
    float Wavelength3,
    float Speed3,
    float Steepness3,

    out float3 Displacement,
    out float3 NormalOS
)
{
#ifdef SHADERGRAPH_PREVIEW

    Displacement = float3(0, 0, 0);
    NormalOS = float3(0, 1, 0);

#else

    Displacement = float3(0, 0, 0);

    float3 TangentX = float3(1, 0, 0);
    float3 TangentZ = float3(0, 0, 1);

    AddGerstnerWave(
        PositionOS, Time,
        Direction1, Amplitude1, Wavelength1,
        Speed1, Steepness1,
        Displacement, TangentX, TangentZ
    );

    AddGerstnerWave(
        PositionOS, Time,
        Direction2, Amplitude2, Wavelength2,
        Speed2, Steepness2,
        Displacement, TangentX, TangentZ
    );

    AddGerstnerWave(
        PositionOS, Time,
        Direction3, Amplitude3, Wavelength3,
        Speed3, Steepness3,
        Displacement, TangentX, TangentZ
    );

    NormalOS = normalize(cross(TangentZ, TangentX));

#endif
}

#endif