// Unity 2017.4 / Built-in / Gamma. Reconstructed from the supplied D3D11 programs.
// Keep the original property names (including the spelling of Multipllier).
Shader "LevelEditor/OC2_gloss_d_d_lerp_water"
{
    Properties
    {
        _DiffuseMap          ("Diffuse Map", 2D) = "white" {}
        _Metallic            ("Metallic", Range(0,1)) = 0.04
        _Roughness           ("Roughness (Smoothness)", Range(0,1)) = 0.5
        _Blend               ("Blend", Range(0,1)) = 1
        _DiffuseMap2         ("Diffuse Map 2", 2D) = "white" {}
        _DetailMap           ("Detail Map", 2D) = "gray" {}
        _WorldUVMultipllier  ("World UV Multiplier", Range(0,10)) = 0.2
        _colourmultiplier    ("Colour Multiplier", Color) = (1,1,1,1)
        _distortion          ("Distortion (packed RGBA)", 2D) = "white" {}
        _DistortionIntensity ("Distortion Intensity", Float) = 2
        _DistortionScale     ("Distortion Scale", Float) = 0.21
        _scroll_speed        ("Scroll Speed", Float) = -0.2
        _DetailMap_2         ("Detail Map 2 (world XZ)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Back
        ZWrite On

        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows addshadow exclude_path:deferred exclude_path:prepass nofog

        sampler2D _DiffuseMap, _DiffuseMap2, _DetailMap, _DetailMap_2, _distortion;
        float4 _DetailMap_ST, _DetailMap_2_ST, _distortion_ST;
        half4 _colourmultiplier;
        half _Metallic, _Roughness, _Blend;
        float _WorldUVMultipllier, _DistortionIntensity, _DistortionScale, _scroll_speed;
        float _ControlledTime; // Global scalar, not a material property.

        struct Input
        {
            // Surface Shader applies each diffuse texture's own tiling and offset.
            float2 uv_DiffuseMap;
            float2 uv_DiffuseMap2;
            float3 worldPos;
        };

        inline half3 RapidsOverlay(half3 baseColor, half3 detailColor)
        {
            // The two details may add up to more than 1. Clamp AFTER blending.
            half3 lo = 2.0h * baseColor * detailColor;
            half3 hi = 1.0h - 2.0h * (1.0h - baseColor) * (1.0h - detailColor);
            return saturate(lerp(lo, hi, step(0.5h, baseColor)));
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 xz = IN.worldPos.xz;
            float2 flow = (xz + float2(_ControlledTime * _scroll_speed, 0.0)) * _DistortionScale;
            float2 flowUV = flow * _distortion_ST.xy + _distortion_ST.zw;

            // The D3D11 shader reads packed R,G as-is (no UnpackNormal).
            // The bias is applied after the multiplier, not before it.
            float2 warp = tex2D(_distortion, flowUV).rg * _DistortionIntensity - 0.5;
            float2 detailUV = (xz * _WorldUVMultipllier + warp) * _DetailMap_ST.xy
                            + _DetailMap_ST.zw;
            float2 shoreUV = (xz + warp) * _DetailMap_2_ST.xy + _DetailMap_2_ST.zw;
            half3 details = tex2D(_DetailMap, detailUV).rgb + tex2D(_DetailMap_2, shoreUV).rgb;

            half3 diffuse1 = tex2D(_DiffuseMap, IN.uv_DiffuseMap).rgb;
            half3 diffuse2 = tex2D(_DiffuseMap2, IN.uv_DiffuseMap2).rgb;
            half3 water = RapidsOverlay(diffuse2, details) * _colourmultiplier.rgb;

            o.Albedo = lerp(diffuse1, water, _Blend);
            o.Metallic = _Metallic;
            o.Smoothness = _Roughness; // Despite the name, the original uses 1 - _Roughness as perceptual roughness.
            o.Occlusion = 1;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
