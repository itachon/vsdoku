// Iluminación propia de figura de colección: no depende de luces de escena
// (el proyecto usa el renderizador 2D de URP).
Shader "VSDoku/AvatarToon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Shade ("Tinte de sombra", Color) = (0.6,0.55,0.65,1)
        _Spec ("Brillo", Range(0,1)) = 0.06
        _Gloss ("Concentración del brillo", Range(2,200)) = 16
        _Flat ("Sin sombreado", Range(0,1)) = 0
        _Pattern ("Estampado (0 liso)", Float) = 0
        _Color2 ("Color del estampado", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Shade;
                half _Spec;
                half _Gloss;
                half _Flat;
                half _Pattern;
                half4 _Color2;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalVS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.normalVS = TransformWorldToViewDir(o.normalWS);
                o.uv = v.uv;
                return o;
            }

            // uv en metros sobre la prenda: u alrededor del cuerpo, v altura.
            half3 Cloth(float2 uv)
            {
                int p = (int)round(_Pattern);
                if (p == 0) return _Color.rgb;
                float mask = 0;
                if (p == 1) mask = step(0.5, frac(uv.y * 14.0));                       // franjas horizontales
                else if (p == 2) mask = step(0.62, frac(uv.x * 22.0));                 // rayas verticales
                else if (p == 3) mask = step(length(frac(uv * 15.0) - 0.5), 0.24);     // lunares
                else mask = abs(step(0.5, frac(uv.x * 9.0)) - step(0.5, frac(uv.y * 9.0))); // cuadros
                return lerp(_Color.rgb, _Color2.rgb, mask * (p == 4 ? 0.45 : 1.0));
            }

            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalVS);
                float3 nw = normalize(i.normalWS);
                if (n.z < -0.2) { n = -n; nw = -nw; } // caras vistas por detrás en piezas finas

                half3 base = Cloth(i.uv);
                float3 key = normalize(float3(-0.45, 0.55, 0.70));
                float3 fill = normalize(float3(0.80, 0.05, 0.40));

                half wrap = saturate((dot(n, key) + 0.45) / 1.45);
                half lit = smoothstep(0.05, 0.95, wrap);
                half3 color = base * lerp(_Shade.rgb, half3(1.06, 1.03, 1.0), lit);
                color *= lerp(0.86, 1.04, saturate(nw.y * 0.5 + 0.5));      // el cielo ilumina más que el suelo
                color += base * half3(0.55, 0.65, 0.85) * saturate(dot(n, fill)) * 0.14;

                half rim = pow(1.0 - saturate(n.z), 3.0) * saturate(nw.y + 0.7);
                color += rim * (base * 0.35 + 0.06);

                float3 h = normalize(key + float3(0, 0, 1));
                color += pow(saturate(dot(n, h)), _Gloss) * _Spec;

                return half4(lerp(color, base, _Flat), 1);
            }
            ENDHLSL
        }
    }
}
