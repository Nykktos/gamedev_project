Shader "Custom/OutlineHull"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 0.85, 0.2, 1)
        _OutlineWidth ("Outline Width (world units)", Float) = 0.02
        _RadialBlend ("Radial Blend (1 for boxy meshes)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }

        Pass
        {
            Name "Outline"
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _RadialBlend;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // Blend between the mesh normal and "away from the pivot".
                // Hard-edged meshes (cubes) have split normals that tear at the corners;
                // the radial direction keeps them connected.
                float3 dirOS = normalize(lerp(IN.normalOS, normalize(IN.positionOS.xyz), _RadialBlend));
                float3 dirWS = TransformObjectToWorldNormal(dirOS);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz) + dirWS * _OutlineWidth;
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}