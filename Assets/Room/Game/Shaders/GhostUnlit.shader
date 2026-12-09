// Glowing see-through outline that shows where an object belongs.
Shader "Room/GhostUnlit"
{
    Properties { _Color ("Color", Color) = (1,0.95,0.75,0.4) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 pos : POSITION; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; half4 col : COLOR; };
            V vert (A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.col = i.col; return o; }
            half4 frag (V i) : SV_Target
            {
                half p = 0.5h + 0.5h * sin(_Time.y * 4.0);
                half3 c = lerp(i.col.rgb, half3(1.0h, 0.93h, 0.68h), 0.6h);
                return half4(c, saturate(_Color.a * (0.65h + 0.35h * p)));
            }
            ENDHLSL
        }
    }
}
