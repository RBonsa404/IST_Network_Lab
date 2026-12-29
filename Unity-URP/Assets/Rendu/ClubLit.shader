// Matière unique du jeu en URP. Mêmes noms de réglages que HDRP/Lit : les matières existantes se convertissent en changeant de shader.
// Unités physiques : lumières en lux et en nits, exposition appliquée ici (_ClubExpo). QUALITE_BAS : pas de relief ni de reflets. TON_DIRECT : rendu direct à l'écran, sans post-traitement.
Shader "Club/Lit"
{
    Properties
    {
        [MainColor] _BaseColor("Couleur", Color) = (1,1,1,1) [MainTexture] _BaseColorMap("Couleur", 2D) = "white" {} _MaskMap("Masque", 2D) = "white" {} [Normal] _NormalMap("Relief", 2D) = "bump" {} _NormalScale("Force du relief", Float) = 1
        _Metallic("Métal", Range(0,1)) = 0 _Smoothness("Poli", Range(0,1)) = .5 _MetallicRemapMin("", Float) = 0 _MetallicRemapMax("", Float) = 1 _SmoothnessRemapMin("", Float) = 0 _SmoothnessRemapMax("", Float) = 1 _AORemapMin("", Float) = 0 _AORemapMax("", Float) = 1
        _DetailMap("Grain", 2D) = "linearGrey" {} _DetailAlbedoScale("", Float) = 1 _DetailNormalScale("", Float) = 1 _DetailSmoothnessScale("", Float) = 1 _UVDetailsMappingMask("", Vector) = (1,0,0,0)
        [HDR] _EmissiveColor("Lumière émise (nits)", Color) = (0,0,0,1) _EmissiveColorMap("Lumière émise", 2D) = "white" {} _AlphaCutoff("Seuil", Range(0,1)) = .5
        _CullMode("", Float) = 2 _SrcBlend("", Float) = 1 _DstBlend("", Float) = 0 _ZWrite("", Float) = 1 _SurfaceType("", Float) = 0 _DoubleSidedEnable("", Float) = 0 _AlphaCutoffEnable("", Float) = 0 _Eclat("Lumière reçue (personnages)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseColorMap); SAMPLER(sampler_BaseColorMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap); TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap); TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap); TEXTURE2D(_EmissiveColorMap); SAMPLER(sampler_EmissiveColorMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColorMap_ST, _DetailMap_ST, _EmissiveColorMap_ST, _BaseColor, _EmissiveColor, _UVDetailsMappingMask;
        float _NormalScale, _Metallic, _Smoothness, _MetallicRemapMin, _MetallicRemapMax, _SmoothnessRemapMin, _SmoothnessRemapMax, _AORemapMin, _AORemapMax, _DetailAlbedoScale, _DetailNormalScale, _DetailSmoothnessScale, _AlphaCutoff, _CullMode, _SrcBlend, _DstBlend, _ZWrite, _SurfaceType, _DoubleSidedEnable, _AlphaCutoffEnable, _Eclat;
        CBUFFER_END
        void Trouer(float2 uv) { 
        #ifdef _ALPHATEST_ON
            clip(SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, uv).a * _BaseColor.a - _AlphaCutoff);
        #endif
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode" = "UniversalForward" } Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha ZWrite [_ZWrite] Cull [_CullMode]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex V
            #pragma fragment F
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma shader_feature_local _DETAIL_MAP
            #pragma shader_feature_local_fragment _EMISSIVE_COLOR_MAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma multi_compile _ QUALITE_BAS
            #pragma multi_compile_fragment _ TON_DIRECT
            #pragma multi_compile_fragment _ SANS_OMBRE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #define _SCREENSPACEREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ClubTon.hlsl"
            float4 _ClubPieceMin[12], _ClubPieceMax[12], _ClubLampe[4], _ClubLampeC[4]; float _ClubPieces, _ClubLampes;
            half DansPiece(float3 p) { half r = 0; for (int k = 0; k < (int)_ClubPieces; k++) { float3 a = step(_ClubPieceMin[k].xyz, p) * step(p, _ClubPieceMax[k].xyz); r = max(r, a.x * a.y * a.z); } return r; }
            half3 Ambiance(float3 p, float3 n) // lumière cuite dans les sondes, lue par sommet
            {
                #if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                if (_EnableProbeVolumes) { half3 g; float4 oc; EvaluateAdaptiveProbeVolume(GetAbsolutePositionWS(p), n, GetWorldSpaceNormalizeViewDir(p), GetMeshRenderingLayer(), g, oc); half3 ciel = max(0, SampleSH(n)) * .45; return DansPiece(p + n * .35) > .5 ? max(0, g) : max(g, ciel); } // dehors, contre un mur, une sonde prise dans la maçonnerie est noire : il reste une part de ciel (hypothèse : 45 %)
                #endif
                return max(0, SampleSH(n));
            }
            float4 _ClubCielR, _ClubCielG, _ClubCielB; half3 LumiereCiel(float3 n) { float4 q = float4(n, 1); return max(0, float3(dot(_ClubCielR, q), dot(_ClubCielG, q), dot(_ClubCielB, q))); }
            // Reflets des pièces : un tableau de cubes et les huit pièces les plus proches de l'œil (min.w : rang du cube). Hors des pièces : le ciel.
            TEXTURECUBE_ARRAY(_ClubReflets); SAMPLER(sampler_ClubReflets); float4 _ClubRefMin[8], _ClubRefMax[8], _ClubRefPos[8]; float _ClubRefs;
            half3 Reflet(float3 rv, float3 p, float3 n, half rug)
            {
                float3 t = p + n * .15; for (int k = 0; k < (int)_ClubRefs; k++) if (all(t > _ClubRefMin[k].xyz) && all(t < _ClubRefMax[k].xyz))
                { float3 u = (lerp(_ClubRefMin[k].xyz, _ClubRefMax[k].xyz, step(0, rv)) - t) / (abs(rv) < 1e-4 ? 1e-4 : rv); float3 d = t + rv * min(u.x, min(u.y, u.z)) - _ClubRefPos[k].xyz; return SAMPLE_TEXTURECUBE_ARRAY_LOD(_ClubReflets, sampler_ClubReflets, d, _ClubRefMin[k].w, PerceptualRoughnessToMipmapLevel(rug)).rgb; }
                return GlossyEnvironmentReflection(rv, rug, 1.0h, true);
            }
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct S
            {
                float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2;
                #if (defined(_NORMALMAP) || defined(_DETAIL_MAP)) && !defined(QUALITE_BAS)
                half4 t : TEXCOORD3;
                #endif
                #ifdef LIGHTMAP_ON
                float3 lm : TEXCOORD4; // z : part de ciel, dehors seulement
                #else
                half3 sh : TEXCOORD4;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            S V(A i)
            {
                S o = (S)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv.xy = TRANSFORM_TEX(i.uv, _BaseColorMap); o.uv.zw = (i.uv * _UVDetailsMappingMask.x + i.uv1 * _UVDetailsMappingMask.y) * _DetailMap_ST.xy + _DetailMap_ST.zw;
                #if (defined(_NORMALMAP) || defined(_DETAIL_MAP)) && !defined(QUALITE_BAS)
                o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                #endif
                #ifdef LIGHTMAP_ON
                o.lm = float3(i.uv1 * unity_LightmapST.xy + unity_LightmapST.zw, .45 * (1 - DansPiece(o.ws + o.n * .35)));
                #else
                o.sh = Ambiance(o.ws, o.n) * _Eclat;
                #endif
                return o;
            }
            half4 F(S i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half4 c = SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, i.uv.xy) * _BaseColor;
                #ifdef _ALPHATEST_ON
                clip(c.a - _AlphaCutoff);
                #endif
                half me = _Metallic, po = _Smoothness, ao = 1; 
                #ifdef _MASKMAP
                half4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv.xy); me = lerp(_MetallicRemapMin, _MetallicRemapMax, m.r); ao = lerp(_AORemapMin, _AORemapMax, m.g); po = saturate(lerp(_SmoothnessRemapMin, _SmoothnessRemapMax, m.a));
                #endif
                half3 n = normalize(i.n) * (face ? 1 : -1);
                #ifndef QUALITE_BAS
                #if defined(_NORMALMAP) || defined(_DETAIL_MAP)
                half3 nt = half3(0, 0, 1);
                #ifdef _NORMALMAP
                nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv.xy), _NormalScale);
                #endif
                #ifdef _DETAIL_MAP
                half4 d = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv.zw); nt.xy += (d.ag * 2 - 1) * _DetailNormalScale; half da = d.r * 2 - 1, ds = d.b * 2 - 1; half3 g = sqrt(max(c.rgb, 1e-5)); c.rgb = Sq(lerp(g, da < 0 ? 0 : 1, saturate(abs(da) * _DetailAlbedoScale) * saturate(abs(da) * _DetailAlbedoScale))); po = saturate(lerp(po, ds < 0 ? 0 : 1, saturate(abs(ds) * _DetailSmoothnessScale)));
                #endif
                half3 b = cross(n, i.t.xyz) * i.t.w; n = normalize(nt.x * i.t.xyz + nt.y * b + nt.z * n);
                #endif
                #endif
                #ifndef QUALITE_BAS
                { float3 nx = ddx(n), ny = ddy(n); float va = min(.5 * (dot(nx, nx) + dot(ny, ny)), .18), ro = (1 - po) * (1 - po); po = 1 - sqrt(sqrt(saturate(ro * ro + va))); } // relief plus fin qu'un pixel : reflet élargi au lieu de scintiller (Tokuyoshi et Kaplanyan)
                #endif
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws); half3 dif = c.rgb * (1 - me) * .96, f0 = lerp(.04, c.rgb, me);
                #ifdef LIGHTMAP_ON
                half3 gi = SampleLightmap(i.lm.xy, float2(0, 0), n); gi = max(gi, LumiereCiel(n) * i.lm.z); // la carte des façades ne contient que la lumière du dedans
                #else
                half3 gi = i.sh;
                #endif
                #ifdef _SCREEN_SPACE_OCCLUSION
                ao *= SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs));
                #endif
                Light s = GetMainLight();
                #if !defined(SANS_OMBRE) && (defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE))
                half om = lerp(SampleMainLightRealtimeShadow(TransformWorldToShadowCoord(i.ws, false), false), 1, GetMainLightShadowFade(i.ws)); // au-delà des ombres, plein soleil
                #else
                half om = 1 - DansPiece(i.ws); // sans ombres, le soleil ne traverse pas les murs
                #endif
                half nl = saturate(dot(n, s.direction)); half3 E = s.color * (nl * om);
                if (_ClubLampes > 0 && DansPiece(i.ws) < .5) for (int q = 0; q < (int)_ClubLampes; q++) { float3 vl = _ClubLampe[q].xyz - i.ws; float d2 = max(dot(vl, vl), .05); float3 ul = vl * rsqrt(d2); half at = saturate(1 - d2 * _ClubLampe[q].w); E += _ClubLampeC[q].rgb * (at * at * saturate(dot(n, ul)) * smoothstep(.12, .35, ul.y) / d2); } // cône vers le bas
                half3 L = dif * (gi * ao + E);
                half r = max((1 - po) * (1 - po), .003), r2 = r * r;
                #ifndef QUALITE_BAS
                float3 h = SafeNormalize(s.direction + v); float nh = saturate(dot(n, h)), lh = saturate(dot(s.direction, h)), dd = nh * nh * (r2 - 1) + 1.00001; half3 sp = f0 * min(r2 / (dd * dd * max(.1, lh * lh) * (r * 4 + 2)), 200) * E; L += sp;
                half3 rv = reflect(-v, n); half3 en = Reflet(rv, i.ws, normalize(i.n) * (face ? 1 : -1), 1 - po); half nv = saturate(dot(n, v)), ru = 1 - po; half4 kr = ru * half4(-1, -.0275, -.572, .022) + half4(1, .0425, 1.04, -.04); half ka = min(kr.x * kr.x, exp2(-9.28 * nv)) * kr.x + kr.y; half2 kb = half2(-1.04, 1.04) * ka + kr.zw; // Karis, « Physically Based Shading on Mobile » : une surface mate ne brille pas de biais
                half so = saturate(pow(max(nv + ao, 1e-3), exp2(-16 * ru - 1)) - 1 + ao); L += en * max(0, f0 * kb.x + kb.y) * so; // les creux ne reflètent pas la pièce
                #else
                L += f0 * gi * ao * (1 + 4 * me); // reflet moyen : la lumière du lieu
                #endif
                half3 em = _EmissiveColor.rgb;
                #ifdef _EMISSIVE_COLOR_MAP
                em *= SAMPLE_TEXTURE2D(_EmissiveColorMap, sampler_EmissiveColorMap, i.uv.xy).rgb;
                #endif
                L += em; half a = 1;
                #ifdef _SURFACE_TYPE_TRANSPARENT
                a = c.a; L -= dif * (gi * ao + E) * (1 - a);
                #endif
                return half4(ClubSortie(L), a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ColorMask 0 Cull [_CullMode]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            S V(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection))); o.uv = TRANSFORM_TEX(i.uv, _BaseColorMap); return o; }
            half4 F(S i) : SV_Target { Trouer(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" } ZWrite On ColorMask R Cull [_CullMode]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            S V(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p.xyz); o.uv = TRANSFORM_TEX(i.uv, _BaseColorMap); return o; }
            half F(S i) : SV_Target { Trouer(i.uv); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } ZWrite On Cull [_CullMode]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; };
            S V(A i) { S o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = TRANSFORM_TEX(i.uv, _BaseColorMap); return o; }
            half4 F(S i, bool face : SV_IsFrontFace) : SV_Target { Trouer(i.uv); return half4(normalize(i.n) * (face ? 1 : -1), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode" = "Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma shader_feature_local_fragment _EMISSIVE_COLOR_MAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; }; struct S { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            S V(A i) { S o; o.cs = UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2); o.uv = TRANSFORM_TEX(i.uv, _BaseColorMap); return o; }
            half4 F(S i) : SV_Target
            {
                MetaInput m = (MetaInput)0; half me = _Metallic;
                #ifdef _MASKMAP
                me = lerp(_MetallicRemapMin, _MetallicRemapMax, SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).r);
                #endif
                m.Albedo = SAMPLE_TEXTURE2D(_BaseColorMap, sampler_BaseColorMap, i.uv).rgb * _BaseColor.rgb * (1 - me * .5); m.Emission = _EmissiveColor.rgb;
                #ifdef _EMISSIVE_COLOR_MAP
                m.Emission *= SAMPLE_TEXTURE2D(_EmissiveColorMap, sampler_EmissiveColorMap, i.uv).rgb;
                #endif
                return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
}
