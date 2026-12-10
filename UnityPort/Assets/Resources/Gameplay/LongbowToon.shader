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

            struct Vertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                fixed4 paint : COLOR;
                float3 surface : TEXCOORD0;
            };
            struct Fragment
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 surface : TEXCOORD1;
                fixed4 paint : COLOR;
            };

            Fragment vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.surface = input.surface;
                output.paint = input.paint;
                return output;
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                float3 normal = normalize(input.normal);
                float3 view = normalize(UNITY_MATRIX_V[2].xyz);
                float light = dot(normal, normalize(float3(-0.4, 0.86, -0.5)));
                float rim = smoothstep(0.38, 0.82, 1 - saturate(dot(normal, view)));
                float shade = .77 + .16 * smoothstep(-.16, -.07, light)
                    + .10 * smoothstep(.36, .43, light);
                float3 color = input.paint.rgb * shade;
                float2 uv = input.surface.xy;
                if (input.surface.z > .5 && input.surface.z < 1.5)
                {
                    // Strand groups converge at the crown. The sheen band follows each lock's curved UV.
                    float bend = .55 * sin(uv.y * 3.14);
                    float locks = sin((uv.x * 8 + bend) * 6.283);
                    float strand = smoothstep(.65, .93, locks) * smoothstep(.02, .22, uv.y);
                    float band = 1 - smoothstep(.045, .135, abs(uv.y - .31 + locks * .037));
                    color *= .92 + .14 * strand + .12 * band;
                    color += band * strand * float3(.075, .066, .092);
                }
                else if (input.surface.z > 1.5 && input.surface.z < 2.5)
                {
                    // Broad satin highlights and stitched panel borders remain legible at sprite scale.
                    float ribs = abs(sin(uv.x * 12.566 + sin(uv.y * 3.14) * .18));
                    float seam = (1 - smoothstep(.025, .11, ribs)) * smoothstep(.08, .23, uv.y)
                        * (1 - smoothstep(.78, .94, uv.y));
                    float gloss = smoothstep(.59, .77, dot(normal, normalize(view + float3(-.28,.8,-.38))));
                    color = color * (1 - .27 * seam) + gloss * float3(.068,.048,.093);
                }
                else if (input.surface.z > 2.5)
                {
                    float edge = 1 - smoothstep(.025, .09, abs(abs(uv.y - .5) - .31));
                    color += edge * float3(.07,.055,.073);
                }
                color += rim * float3(.033,.025,.049) * saturate(.35 + normal.y);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
