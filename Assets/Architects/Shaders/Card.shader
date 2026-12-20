// Printed cardboard: satin board lit like the rest of the scene, with a little fill so the drawing can still be read in the dark. The cut edge shows the layers.
Shader "Architects/Card"
{
    Properties
    {
        _BaseMap("Print", 2D) = "white" {}
        _Edge("Cut edge", Range(0,1)) = 0
        _Tint("Tint", Color) = (1,1,1,1)
        _Flash("Flash", Color) = (0,0,0,0)
        _Fill("Fill light", Range(0,1)) = .05
        _Presence("Presence", Range(0,1)) = 1
        _Glow("Own light", Range(0,4)) = 0
        _Select("Selected edge", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _Tint, _Flash; float _Edge, _Fill, _Presence, _Glow, _Select; CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float3 o : TEXCOORD3; };
        float h31(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float vnoise(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(h31(i), h31(i + float3(1,0,0)), f.x), lerp(h31(i + float3(0,1,0)), h31(i + float3(1,1,0)), f.x), f.y), lerp(lerp(h31(i + float3(0,0,1)), h31(i + float3(1,0,1)), f.x), lerp(h31(i + float3(0,1,1)), h31(i + float3(1,1,1)), f.x), f.y), f.z); }
        void dissolve(float3 o) { if (_Presence < .999) { float n = vnoise(o * 9 + float3(0, -_Time.y * .6, 0)) * .65 + vnoise(o * 34 - _Time.y * .4) * .35; clip(n - (1 - _Presence) * 1.02 - .06); } }
        V vertBase(A i) { V o; o.o = i.p.xyz; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vertBase
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i) : SV_Target
            {
                dissolve(i.o); float3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.w)); half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; c = c / (1 + .55 * dot(c, half3(.3, .59, .11))) * 1.12 * _Tint.rgb;   // ink on board never reaches paper white
                if (_Edge > .5) { float z = i.uv.y, f = h31(floor(float3(i.uv.x * 900, z * 14, 1))); c = lerp(half3(.30, .235, .155), half3(.62, .57, .46), smoothstep(.3, .46, abs(z - .5))) * (.8 + .35 * f) * _Tint.rgb; }
                InputData d = (InputData)0; d.positionWS = i.w; d.positionCS = i.p; d.normalWS = normalize(n + (_Edge > .5 ? 0 : 1) * (float3(0, .38, 0) + v * .25)); d.viewDirectionWS = v; d.shadowCoord = TransformWorldToShadowCoord(i.w); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = c; s.smoothness = _Edge > .5 ? .05 : .3; s.occlusion = 1; s.alpha = 1; s.normalTS = half3(0,0,1); s.specular = 0;
                s.emission = c * (_Fill + _Glow * .6) + _Flash.rgb * _Flash.a + (_Edge > .5 ? half3(1.3, .78, .3) * _Select : 0);
                half4 o = UniversalFragmentPBR(d, s);
                half k = dot(o.rgb, half3(.3, .59, .11)) / max(dot(c, half3(.3, .59, .11)), .02), q = k < .5 ? k : .5 + (k - .5) / (1 + (k - .5) * .95);   // a lamp overhead must not bleach the drawing
                return half4(o.rgb * (q / max(k, 1e-3)), 1);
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
            V vs(A i) { V o; o.o = i.p.xyz; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; float3 l = _LightDirection;
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                l = normalize(_LightPosition - o.w);
            #endif
                o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.w, o.n, l))); return o; }
            half4 fs(V i) : SV_Target { dissolve(i.o); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment fd
            half4 fd(V i) : SV_Target { dissolve(i.o); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment fz
            half4 fz(V i) : SV_Target { dissolve(i.o); return i.p.z; }
            ENDHLSL
        }
    }
}
