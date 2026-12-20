// Writes what the illustration painter needs to know about a posed figure: colour, view-space normal, depth and which part each pixel belongs to.
Shader "Hidden/Architects/TokenBuffers"
{
    Properties { _BaseMap("", 2D) = "white" {} _BumpMap("", 2D) = "bump" {} _BaseColor("", Color) = (1,1,1,1) _Cut("", Float) = 0 _Id("", Color) = (1,0,0,1) _Bump("", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vs
            #pragma fragment fs
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BaseMap); SAMPLER(sampler_BumpMap);
            float4 _BaseMap_ST, _BaseColor, _Id; float _Cut, _Bump; float4x4 _M, _V, _P;
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
            struct F { float4 p : SV_POSITION; float3 v : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; float2 uv : TEXCOORD3; };
            struct O { float4 albedo : SV_Target0; float4 normal : SV_Target1; float4 id : SV_Target2; };
            F vs(A i) { F o; float4 w = mul(_M, float4(i.p, 1)); o.v = mul(_V, w).xyz; o.p = mul(_P, float4(o.v, 1)); float3x3 r = (float3x3)mul(_V, _M); o.n = mul(r, i.n); o.t = float4(mul(r, i.t.xyz), i.t.w); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return o; }
            O fs(F i, bool front : SV_IsFrontFace)
            {
                float4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); if (_Cut > 0) clip(c.a - _Cut); c.rgb = LinearToSRGB(c.rgb * _BaseColor.rgb);
                float3 n = normalize(i.n); if (dot(i.t.xyz, i.t.xyz) > .01) { float3 t = normalize(i.t.xyz), b = cross(n, t) * i.t.w; float3 m = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv)); m.xy *= _Bump; n = normalize(t * m.x + b * m.y + n * m.z); }
                if (n.z < 0) n = normalize(n * float3(1, 1, -.4));
                O o; o.albedo = float4(c.rgb, 1); o.normal = float4(n, -i.v.z); o.id = float4(_Id.rgb, 1); return o;
            }
            ENDHLSL
        }
    }
}
