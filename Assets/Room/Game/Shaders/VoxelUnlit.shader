// Pixel/voxel objects: flat colours from the mesh (baked shading), no lights needed.
Shader "Room/VoxelUnlit"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            half4 _RoomTintAdd;   // set by the GameManager: the room gets warmer as memories come back
            struct A { float4 pos : POSITION; half4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; half4 col : COLOR; };
            V vert (A i) { V o; o.pos = TransformObjectToHClip(i.pos.xyz); o.col = i.col; return o; }
            half4 frag (V i) : SV_Target
            {
                half3 c = i.col.rgb * _Tint.rgb * (1.0h + _RoomTintAdd.rgb);
                return half4(c, 1.0h);
            }
            ENDHLSL
        }
    }
}
