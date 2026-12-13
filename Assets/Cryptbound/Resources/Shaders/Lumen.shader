Shader "Cryptbound/Lumen"
{
HLSLINCLUDE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct Varyings
{
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float4 tint : COLOR;
};

float _CryptTime;

float Hash(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031,.103,.0973));
    q += dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
}

float Vapour(float2 p)
{
    return .59*Noise(p)+.28*Noise(p*2.34+12)+.13*Noise(p*5.5);
}

Varyings VertLumen(float4 vertex : POSITION, float4 uv : TEXCOORD0, float4 tint : COLOR)
{
    Varyings o;
    o.pos = TransformObjectToHClip(vertex.xyz);
    o.uv = uv;
    o.tint = tint;
    return o;
}

float4 FragLumen(Varyings i) : SV_Target
{
    float2 p = i.uv.xy*2-1;
    float r2 = dot(p,p), r = sqrt(r2);
    float kind = i.uv.z;
    float t = _CryptTime + i.uv.w;
    float3 col = i.tint.rgb;
    float f = 0;
    if (kind < .5)
    {
        f = exp2(-7*r2)*saturate(1-r2);
    }
    else if (kind < 1.5)
    {
        float y = i.uv.y;
        float2 q = float2(p.x*2,y*3.7-t*3.7);
        float wobble = Vapour(q*.9+t*.34);
        float x = p.x + (wobble-.5)*(.24+y*1.2);
        float body = 1 - abs(x)*1.75 - y*1.1 + (Vapour(q*1.7)-.47)*1.65;
        f = smoothstep(.02,.18,body)*smoothstep(0,.22,y)*saturate((1-y)*5);
        col = lerp(col,col*float3(1.6,3.4,4)+.38,smoothstep(.22,.69,body));
    }
    else if (kind < 2.5)
    {
        f = saturate((1-abs(p.x))*2.7)*saturate(1-r2);
    }
    else if (kind < 3.5)
    {
        float x = i.uv.x;
        float band = saturate(1-abs(p.y));
        f = (pow(band,2)+pow(band,21)*3)*smoothstep(0,.12,x)*smoothstep(0,.06,1-x);
    }
    else if (kind < 4.5)
    {
        float y = i.uv.y;
        float2 q = float2(p.x*3,y*2.7-t*2);
        float x = p.x+.52*(Vapour(q)-.5);
        float v = Vapour(q+float2(12*x,1.8*y));
        f = saturate(1-r2)*smoothstep(.23,.73,v)*(.25+2*saturate(.55-abs(x)));
    }
    else if (kind < 5.5)
    {
        float a = atan2(p.y,p.x)+t*.42;
        float u = abs(frac(a*3.81972+.5)-.5);
        float w = max(.006,fwidth(r));
        float ring = 1-smoothstep(.003,w+.009,min(abs(r-.91),abs(r-.69)));
        float teeth = step(.73,r)*step(r,.875)*saturate((.13-u)*17);
        f = ring + teeth + .44*exp2(-32*abs(r-.89));
    }
    else if (kind < 6.5)
    {
        float mist = Vapour(p*3.7+t*float2(.25,-.1));
        f = saturate(1-r2)*smoothstep(0,.85,mist)*saturate(1-r2);
    }
    else if (kind < 7.5)
    {
        float2 ray = abs(p);
        float u = pow(saturate(1-min(ray.x,ray.y)*6),4);
        f = (u*1.8 + exp2(-r2*85)*2)*pow(saturate(1-r),2);
    }
    else if (kind < 8.5)
    {
        float y = i.uv.y;
        float x = abs(p.x)/(.25+.7*(1-y));
        float mist = Vapour(float2(p.x*2, y*5)-t*float2(.23,.18));
        f = pow(saturate(1-x*x),2)*smoothstep(.02,.62,y)*(.17+mist*1.4)*
            (.52+.52*Noise(float2(p.x*27,t*.21)))*(1-smoothstep(.91,1,y));
    }
    else if (kind < 9.5)
    {
        float y = i.uv.y;
        f = (smoothstep(.04,.91,y)*.55+pow(saturate(1-abs(y-.93)*14),2)*2)*
            (.63+.47*Noise(float2(i.uv.x*7,y*26-t*2)));
    }
    else if (kind < 10.5)
    {
        f = exp2(-abs(r-.9)*43)*2 + exp2(-abs(r-.87)*11)*.45;
    }
    else if (kind < 11.5)
    {
        float a = atan2(p.y,p.x);
        float wave = sin(7*a+t*14)*.06 + sin(a*13-t*16)*.04;
        f = exp2(-r2*8)*1.5 + exp2(-abs(.58+wave-r)*31)+3*saturate((.26-r)*43);
    }
    else
    {
        float edge = max(abs(p.x),abs(p.y));
        float outline = 1 - smoothstep(.005,.05,1-edge);
        float travel = abs(p.y-(1-2*i.uv.w));
        float chevrons = abs(frac(p.y*3-abs(p.x)*.55+.5)-.5);
        f = .13 + outline*1.8 + exp2(-travel*15) + .66*exp2(-chevrons*28);
    }
    return float4(col * f * i.tint.a,0);
}

ENDHLSL
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Lumen"
            ZWrite Off
            Cull Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex VertLumen
            #pragma fragment FragLumen
            ENDHLSL
        }
    }
}
