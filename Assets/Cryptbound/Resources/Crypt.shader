Shader "Cryptbound/Stone"
{
    Properties
    {
        _MainTex("Masonry", 2D) = "white" {}
    }

HLSLINCLUDE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

sampler2D _MainTex;
float3 _Fire, _Mist;
float _Clock;

struct Varyings
{
    float4 position : SV_Position;
    float3 world : TEXCOORD0;
    float3 normal : TEXCOORD1;
};

Varyings VertStone(float3 vertex : POSITION, float3 normal : NORMAL)
{
    Varyings o;
    o.world = TransformObjectToWorld(vertex);
    o.position = TransformWorldToHClip(o.world);
    o.normal = TransformObjectToWorldNormal(normal);
    return o;
}

float4 FragStone(Varyings i) : SV_Target
{
    float3 p = i.world;
    float3 n = abs(i.normal);
    float2 uv = (n.y > .5 ? p.xz : n.x > .5 ? p.zy : p.xy) * .235;
    float3 stone = tex2D(_MainTex, uv).rgb;
    float rough = stone.g;
    float3 v = _WorldSpaceCameraPos - p;
    float distance = length(v);
    v /= distance;
    float3 light = float3(.32,.41,.65) * (.6 + .4 * n.y);
    float3 glint = 0;
    float3 bump = normalize(i.normal + float3(.4,0,.3) * (rough - .12));
    for (int j = -1; j <= 1; j += 2)
    {
        float z = round(p.z / 6) * 6;
        float3 l = float3(j * 3.64, 2.76, z) - p;
        float d = dot(l,l);
        float t = _Clock * 7 + z + j;
        float3 fire = _Fire * (1 + .075 * sin(t) + .04 * sin(t * 2.62));
        light += fire * (5 / (.55 + d)) * (.36 + saturate(dot(i.normal, normalize(l))));
        float spec = saturate(dot(normalize(v + normalize(l)), bump));
        glint += fire * pow(spec, 42) * .54 * saturate(rough * 6);
    }
    float side = saturate((4.65 - abs(p.x)) * 1.3);
    float ao = lerp(.43, 1, n.y > .5 ? side : saturate(min(p.y, 5.4 - p.y)));
    float pool = saturate(1 - length(float2(p.x, fmod(p.z + 63, 6) - 3)) * .27);
    light += float3(.16,.33,.74) * pool;
    float3 col = stone * light * ao + glint;
    col *= p.y > 5 ? .5 : 1;
    col = lerp(col, _Mist, 1 - exp(-.0026 * distance * distance));
    return float4(col,1);
}

ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Stone"
            HLSLPROGRAM
            #pragma vertex VertStone
            #pragma fragment FragStone
            ENDHLSL
        }
    }
}
