// Figures that are not quite there (ghosts, the dead, the changed): lit, but badly. Detail smears, edges dissolve, and the silhouette slips sideways when it is agitated.
Shader "Architects/Guest"
{
    Properties
    {
        _BaseMap("Texture", 2D) = "gray" {}
        _Tint("Tint", Color) = (.2,.2,.22,1)
        _Blur("Detail loss (mips)", Range(0,9)) = 3
        _Presence("Presence", Range(0,1)) = 1
        _Unrest("Unrest", Range(0,1)) = 0
        _Face("Faceless", Range(0,1)) = 0
        _Keep("Colour kept", Range(0,1)) = .25
        _Glow("Glow", Range(0,4)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _Tint; float _Blur, _Presence, _Unrest, _Face, _Keep, _Glow; CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
        float h31(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float vnoise(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(h31(i), h31(i + float3(1,0,0)), f.x), lerp(h31(i + float3(0,1,0)), h31(i + float3(1,1,0)), f.x), f.y), lerp(lerp(h31(i + float3(0,0,1)), h31(i + float3(1,0,1)), f.x), lerp(h31(i + float3(0,1,1)), h31(i + float3(1,1,1)), f.x), f.y), f.z); }
        float3 slip(float3 w) { float band = floor(w.y * 14 + floor(_Time.y * 17) * 3.7); float k = h31(float3(band, floor(_Time.y * 17), 2)); w.xz += (k > 1 - _Unrest * .45 ? 1 : 0) * (h31(float3(band, 5, floor(_Time.y * 17))) - .5) * .5 * _Unrest; w.xz += sin(w.y * 5 + _Time.y * 1.7) * .006; return w; }
        void dissolve(float3 w) { float n = vnoise(w * 9 + float3(0, -_Time.y * .9, 0)) * .65 + vnoise(w * 31 - _Time.y) * .35; float low = saturate(.75 - w.y * .0); clip(n - (1 - _Presence) * 1.05 - .12); }
        V vertBase(A i) { V o; o.w = slip(TransformObjectToWorld(i.p.xyz)); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                dissolve(i.w); float3 n = normalize(i.n) * (front ? 1 : -1), v = normalize(GetWorldSpaceViewDir(i.w));
                half3 c = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, _Blur).rgb; half g = dot(c, half3(.3,.59,.11)); c = lerp(g.xxx, c, _Keep) * _Tint.rgb; c = lerp(c, _Tint.rgb * .75, _Face);
                InputData d = (InputData)0; d.positionWS = i.w; d.positionCS = i.p; d.normalWS = n; d.viewDirectionWS = v; d.shadowCoord = TransformWorldToShadowCoord(i.w); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); d.bakedGI = SampleSH(n) * .6; d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = c; s.smoothness = .28; s.occlusion = 1; s.alpha = 1; s.normalTS = half3(0,0,1);
                half4 o = UniversalFragmentPBR(d, s); float rim = pow(1 - saturate(dot(n, v)), 2.2); o.rgb *= 1 - rim * .8 * saturate(1 - _Glow); o.rgb += _Tint.rgb * _Glow * (.25 + rim * 1.6) * _Presence; return half4(o.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            V vs(A i) { V o; o.w = slip(TransformObjectToWorld(i.p.xyz)); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; float3 l = _LightDirection;
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                l = normalize(_LightPosition - o.w);
            #endif
                o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.w, o.n, l))); return o; }
            half4 fs(V i) : SV_Target { dissolve(i.w); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment fd
            half4 fd(V i) : SV_Target { dissolve(i.w); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment fo
            half4 fo(V i) : SV_Target { dissolve(i.w); return i.p.z; }
            ENDHLSL
        }
    }
}
