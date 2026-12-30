// Lettering that belongs to a room: lies in the scene in perspective, dims where furniture and figures stand in front of it.
Shader "Architects/FloorText"
{
    Properties { _MainTex("Font", 2D) = "white" {} _Color("Color", Color) = (1,1,1,1) _Behind("Alpha behind things", Float) = .22 }
    HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial) half4 _Color; float _Behind; CBUFFER_END
        struct A { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
        half4 front(V i) : SV_Target { return half4(_Color.rgb, _Color.a * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a); }
        half4 behind(V i) : SV_Target { return half4(_Color.rgb, _Color.a * _Behind * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass { Tags { "LightMode"="SRPDefaultUnlit" } ZTest Greater HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment behind
            ENDHLSL }
        Pass { Tags { "LightMode"="UniversalForward" } ZTest LEqual HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment front
            ENDHLSL }
    }
}
