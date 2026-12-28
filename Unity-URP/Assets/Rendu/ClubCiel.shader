// Ciel : deux captures du ciel physique, fondues selon l'heure, et des étoiles la nuit.
Shader "Club/Ciel"
{
    Properties { [NoScaleOffset] _A("Ciel", Cube) = "black" {} [NoScaleOffset] _B("Ciel suivant", Cube) = "black" {} _Fondu("Fondu", Range(0,1)) = 0 _Etoiles("Étoiles (nits)", Float) = 0 _Socle("Lueur de la ville (nits)", Color) = (0,0,0,0) _Soleil("Disque (nits)", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_fragment _ TON_DIRECT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ClubTon.hlsl"
            TEXTURECUBE(_A); SAMPLER(sampler_A); TEXTURECUBE(_B); float _Fondu, _Etoiles; float4 _Socle, _Soleil, _ClubTour; // cosinus et sinus de la rotation du ciel
            struct S { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            S V(float4 p : POSITION) { S o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Hache(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            half4 F(S i) : SV_Target
            {
                float3 d = normalize(i.d); float2 t = dot(_ClubTour.xy, _ClubTour.xy) > .5 ? _ClubTour.xy : float2(1, 0); float3 c0 = float3(t.x * d.x - t.y * d.z, d.y, t.y * d.x + t.x * d.z); float3 L = lerp(SAMPLE_TEXTURECUBE_LOD(_A, sampler_A, c0, 0).rgb, SAMPLE_TEXTURECUBE_LOD(_B, sampler_A, c0, 0).rgb, _Fondu); L += _Socle.rgb * exp(-6 * abs(d.y));
                if (_Etoiles > 0 && d.y > 0) { float3 q = d * 170, c = floor(q), f = frac(q) - .5; float h = Hache(c); if (h > .985) L += _Etoiles * (h - .985) * 66 * saturate(1 - length(f) * 3.2) * saturate(d.y * 4); }
                L += _Soleil.rgb * smoothstep(.99994, .99998, dot(d, _MainLightPosition.xyz)); return half4(ClubSortie(L), 1);
            }
            ENDHLSL
        }
    }
}
