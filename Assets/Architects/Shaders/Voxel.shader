// Small solid cubes: every voxel gets its own slightly different tone and a soft worn edge, worked out from position so the mesh can stay merged.
Shader "Architects/Voxel"
{
    Properties { _Size("Voxel size", Float) = .04 _Wear("Edge wear", Range(0,1)) = .6 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Size, _Wear; CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 m : TEXCOORD0; };
        struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; half4 c : COLOR; float2 m : TEXCOORD3; };
        float h31(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
        V vertBase(A i) { V o; o.o = i.p.xyz; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = i.n; o.c = i.c; o.m = i.m; return o; }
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i) : SV_Target
            {
                float3 q = i.o / _Size - i.n * .5, cell = floor(q), f = frac(q) - .5, a = 1 - abs(i.n); float px = length(fwidth(i.o)) / _Size, near = saturate(1.3 - px * 1.6); float r = h31(cell + 7), r2 = h31(cell * 1.7 + 31);
                half3 c = i.c.rgb * lerp(1, .84 + .32 * r, .5 + .5 * near); c = lerp(c, c.gbr, (r2 - .5) * .06);
                float3 e = smoothstep(.36, .5, abs(f)) * a; c *= 1 - max(e.x, max(e.y, e.z)) * .34 * _Wear * near; float3 n = normalize(i.n + sign(f) * e * .55 * near);
                InputData d = (InputData)0; d.positionWS = i.w; d.positionCS = i.p; d.normalWS = TransformObjectToWorldNormal(n); d.viewDirectionWS = normalize(GetWorldSpaceViewDir(i.w)); d.shadowCoord = TransformWorldToShadowCoord(i.w); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = c; s.smoothness = saturate(i.m.x * (.7 + .6 * r)); s.occlusion = 1; s.alpha = 1; s.normalTS = half3(0,0,1); s.emission = i.c.rgb * i.m.y; return half4(UniversalFragmentPBR(d, s).rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 vs(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n), l = _LightDirection;
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                l = normalize(_LightPosition - w);
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, l))); }
            half4 fs() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment fd
            half4 fd(V i) : SV_Target { return half4(TransformObjectToWorldNormal(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vertBase
            #pragma fragment fz
            half4 fz(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
