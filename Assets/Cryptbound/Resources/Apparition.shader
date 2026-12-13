Shader "Cryptbound/Apparition"
{
    Properties
    {
        _MainTex("Atlas", 2D) = "white" {}
        _Src("Source", Float) = 5
        _Dst("Destination", Float) = 10
        _Write("Depth", Float) = 0
    }

HLSLINCLUDE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

sampler2D _MainTex;
float4 _Rect, _Tint, _Style;
float3 _Mist, _Fire;
float _Clock;

struct Varyings
{
    float4 position : SV_Position;
    float2 uv : TEXCOORD0;
    float3 world : TEXCOORD1;
};

Varyings VertImage(float3 vertex : POSITION, float2 uv : TEXCOORD0)
{
    Varyings o;
    o.uv = uv;
    o.world = TransformObjectToWorld(vertex);
    o.position = TransformWorldToHClip(o.world);
    return o;
}

float4 FragImage(Varyings i) : SV_Target
{
    float2 uv = i.uv;
    float2 p = (uv - .5) * 2;
    float r = length(p);
    if (_Style.x > .5)
    {
        float a = pow(saturate(1 - r), 2.6);
        if (_Style.x > 1.5) a = saturate(1 - abs(r - .92) * 23);
        if (_Style.x > 2.5) a = saturate(1 - abs(p.y - .75 + p.x*p.x*1.5) * 16) * (1 - p.x*p.x);
        if (_Style.x > 3.5) a = saturate(1 - r * r) * saturate(1 - abs(p.y));
        return float4(_Tint.rgb, _Tint.a * a);
    }
    float2 tc = uv * _Rect.zw + _Rect.xy;
    float4 c = tex2D(_MainTex, tc);
    clip(c.a - .08);
    // The stone fists share a narrow diagonal border with the shoulders.
    if (_Style.w > 0)
    {
        float x = abs(tc.x - .5);
        float boundary = .205 + .065 * saturate((tc.y - .32) * 4);
        clip((_Style.w == 1 ? 1 : -1) * (boundary - x));
    }
    float3 pos = i.world;
    float d = distance(pos, _WorldSpaceCameraPos);
    float flicker = sin(_Clock * 5 + pos.z);
    float nearFire = 1 - abs(frac(pos.z / 6 + .5) - .5) * 2;
    float3 lit = float3(.74,.81,1.02) + _Fire * (.18 + .33 * nearFire + .03 * flicker);
    c.rgb *= _Tint.rgb * lit;
    c.rgb += _Style.y * float3(1,.65,.36);
    c.rgb += _Style.z * float3(.55,.065,.002) * (c.r + .24);
    c.rgb = lerp(c.rgb, _Mist, 1 - exp(-.0017 * d*d));
    return float4(c.rgb, saturate(c.a * 1.15) * _Tint.a);
}

ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "Apparition"
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_Write]
            HLSLPROGRAM
            #pragma vertex VertImage
            #pragma fragment FragImage
            ENDHLSL
        }
    }
}
