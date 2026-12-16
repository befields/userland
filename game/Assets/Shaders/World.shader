// The world's surfaces: colour comes from the mesh (vertex colours), so a whole map is one mesh and one draw.
// TEXCOORD1 carries x = glow strength, y = smoothness, z = water (1 shimmers when motion is on).
Shader "Userland/World"
{
    Properties { _Glow ("Glow scale", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
        #pragma target 3.0
        float _Glow;
        float _UlMotion;
        struct Input { float4 color : COLOR; float4 extra; float3 worldPos; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.extra = v.texcoord1; }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = IN.color.rgb;
            float glow = IN.extra.x * _Glow;
            if (IN.extra.z > 0.5)
            {
                float t = _Time.y * _UlMotion;
                float w = sin(IN.worldPos.x * 2.3 + t * 1.4) * sin(IN.worldPos.z * 1.9 - t * 1.1)
                        + 0.5 * sin((IN.worldPos.x + IN.worldPos.z) * 4.1 - t * 2.3);
                c *= 1 + 0.16 * w;
                glow += 0.35 * saturate(w - 0.6);
            }
            o.Albedo = c;
            o.Emission = c * glow;
            o.Smoothness = IN.extra.y;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
