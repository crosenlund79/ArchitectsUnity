// Unlit effects: light cones, ultraviolet prints, chalk, smoke, tactical overlays. Blend and depth test are material properties.
Shader "Architects/Fx"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        [HDR] _Color("Color", Color) = (1,1,1,1)
        _Src("Src", Float) = 5
        _Dst("Dst", Float) = 1
        _ZTest("ZTest", Float) = 4
        _Cone("Cone falloff", Float) = 0
        _Scroll("Scroll", Vector) = (0,0,0,0)
        _Offset("Depth offset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend [_Src] [_Dst]
            ZWrite Off ZTest [_ZTest] Cull Off Offset [_Offset], [_Offset]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST; half4 _Color; float4 _Scroll; float _Src, _Dst, _ZTest, _Cone, _Offset; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float3 n : TEXCOORD1; float3 w : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.uv = i.uv * _MainTex_ST.xy + _MainTex_ST.zw + _Scroll.xy * _Time.y; o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c * _Color;
                if (_Cone > 0) { float f = abs(dot(normalize(i.n), normalize(GetWorldSpaceViewDir(i.w)))); float y = i.uv.y; t.a *= pow(f, 2.2) * pow(saturate(1 - y), 1.6) * smoothstep(0, .06, y); }
                return t;
            }
            ENDHLSL
        }
    }
}
