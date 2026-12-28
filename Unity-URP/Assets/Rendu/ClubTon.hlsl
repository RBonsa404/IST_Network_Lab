#ifndef CLUB_TON
#define CLUB_TON
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
float _ClubExpo; float4 _ClubGain; // exposition (1 / nits) et équilibre des blancs, fixés par RenduClub
half3 ClubSortie(float3 L)
{
    L *= _ClubExpo * _ClubGain.rgb;
    #ifdef TON_DIRECT
    L = saturate(AcesTonemap(unity_to_ACES(L))); // l'écran reçoit directement l'image
    #endif
    return min(L, 60000);
}
#endif
