Shader "OutpostZero/LongbowToon"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex { float4 position : POSITION; float3 normal : NORMAL; fixed4 paint : COLOR; };
            struct Fragment { float4 position : SV_POSITION; float3 normal : TEXCOORD0; fixed4 paint : COLOR; };

            Fragment vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.paint = input.paint;
                return output;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                float light = dot(normalize(input.normal), normalize(float3(-0.5, 0.8, -0.55)));
                float shade = 0.68 + 0.22 * smoothstep(-0.16, -0.08, light)
                    + 0.10 * smoothstep(0.45, 0.53, light);
                return fixed4(input.paint.rgb * shade, 1);
            }
            ENDCG
        }
    }
}
