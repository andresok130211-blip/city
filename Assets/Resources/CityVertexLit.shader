// Шейдер города Майами: цвет берётся из цвета вершин; альфа вершины — код свечения окон/неона ночью.
Shader "City/VertexLit"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert addshadow fullforwardshadows
        #pragma target 3.0

        float _Glow;   // глобальное значение, ставит DayNightCycle

        struct Input
        {
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = IN.color.rgb;
            float a = IN.color.a;
            float neon = step(0.9, a);
            float win = step(0.2, a) * (1.0 - neon);
            float3 warm = float3(1.0, 0.82, 0.5);
            o.Emission = (warm * win * 0.9 + IN.color.rgb * neon * 1.6) * _Glow;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
