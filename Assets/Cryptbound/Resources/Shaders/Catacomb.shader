Shader "Cryptbound/Catacomb"
{
    Properties
    {
        _BaseMap("Albedo", 2D) = "white" {}
        _Mask("Occlusion, roughness, metal", 2D) = "white" {}
        _Bumps("Normal", 2D) = "bump" {}
        _Fissure("Height", 2D) = "white" {}
        _Noise("Weathering", 2D) = "gray" {}
        _Grit("Fine stone normal", 2D) = "bump" {}
        _Color("Tint", Color) = (1,1,1,1)
        _Params("Surface, metal, gloss, bump", Vector) = (0,0,0.4,1)
        _Effect("Flare, burn, transparency, hue", Vector) = (0,0,0,0)
        _LightColor("Emission", Color) = (0,0,0,1)
    }

HLSLINCLUDE

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap);
TEXTURE2D(_Mask);
TEXTURE2D(_Bumps);
TEXTURE2D(_Fissure);
TEXTURE2D(_Noise);
TEXTURE2D(_Grit);
SAMPLER(sampler_BaseMap);

CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _Color;
float4 _Params;
float4 _Effect;
float4 _LightColor;
CBUFFER_END

float4 _CryptFog, _CryptBounce, _CryptSky;
float4 _CryptHero;
float4 _CryptShadows[4];
float _CryptTime;
float3 _LightDirection;
float3 _LightPosition;

struct Varyings
{
    float4 position : SV_POSITION;
    float3 world : TEXCOORD0;
    half3 normal : TEXCOORD1;
    half4 tangent : TEXCOORD2;
    float2 uv : TEXCOORD3;
    float3 local : TEXCOORD4;
    half4 color : COLOR;
};

Varyings VertSurface(float4 pos : POSITION, float3 normal : NORMAL, float4 tangent : TANGENT,
                     float2 uv : TEXCOORD0, half4 color : COLOR)
{
    Varyings o;
    if (_Params.x == 4)
    {
        float wave = _CryptTime * 1.23 + pos.x * 2.7;
        pos.z += (.073 * sin(wave) + .04 * sin(wave * 1.62)) * (1 - uv.y);
    }
    o.local = pos.xyz;
    o.world = TransformObjectToWorld(pos.xyz);
    o.position = TransformWorldToHClip(o.world);
    o.normal = TransformObjectToWorldNormal(normal);
    o.tangent = half4(TransformObjectToWorldDir(tangent.xyz), tangent.w * GetOddNegativeScale());
    o.uv = TRANSFORM_TEX(uv, _BaseMap);
    o.color = color;
    return o;
}

Varyings VertShadow(float4 pos : POSITION, float3 normal : NORMAL, float4 tangent : TANGENT,
                    float2 uv : TEXCOORD0, half4 color : COLOR)
{
    Varyings o = VertSurface(pos, normal, tangent, uv, color);
    float3 biased = ApplyShadowBias(o.world, o.normal, _LightDirection);
    o.position = ApplyShadowClamping(TransformWorldToHClip(biased));
    return o;
}

float Burn(Varyings i)
{
    float field = frac(sin(dot(floor(i.local * 81), float3(13.79,32.38,64.19))) * 17041.2);
    return .47 + .49 * i.local.y + .13 * sin(i.local.x * 46 + i.local.y * 18) +
           .18 * sin(i.local.z * 20 - i.local.y * 24) + field * .21 - 1.4 * _Effect.y;
}

// Dissolve nearby set dressing as the camera passes it. Keep the full
// silhouettes of the hero and the current duelist in a tight parry shot.
void ClearSight(Varyings i)
{
    if (_Params.x == 3 && _Color.a < 1)
    {
        float visibility = smoothstep(1.28,2.79,distance(_WorldSpaceCameraPos,i.world));
        clip(visibility-InterleavedGradientNoise(i.position.xy,0)-.0001);
    }
    if (_Params.x == 4 || _Params.x == 5)
    {
        float d = distance(_WorldSpaceCameraPos,i.world);
        float fade = _Params.x == 4 ? smoothstep(2.38,3.17,d) : smoothstep(.67,1.31,d);
        clip(fade-InterleavedGradientNoise(i.position.xy,0)-.0001);
    }
}

float4 FragDepth(Varyings i) : SV_Target
{
    ClearSight(i);
    if (_Params.x == 4) clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a - .42);
    if (_Effect.y > 0) clip(Burn(i));
    return 0;
}

half3 Illuminate(half3 n, half3 v, half3 base, half3 f0, half roughness, Light light)
{
    half3 l = light.direction;
    half3 h = SafeNormalize(l + v);
    half ndl = saturate(dot(n,l));
    half ndh = saturate(dot(n,h));
    half ndv = saturate(dot(n,v));
    float a = max(.004,roughness * roughness);
    float d = (ndh * a) * (ndh * a) + (1 - ndh * ndh);
    half spec = min(95, .21 * a * a / (d * d + .000016) / (.35 + .65 * ndv));
    half3 f = f0 + (1 - f0) * Pow4(1 - saturate(dot(l,h)));
    half3 energy = light.color * light.distanceAttenuation * light.shadowAttenuation;
    return (base * (.82 * ndl + .04) + f * spec * ndl) * energy;
}

float4 FragSurface(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
{
    ClearSight(i);
    float3 wp = i.world;
    half3 v = SafeNormalize(GetWorldSpaceViewDir(wp));
    float2 uv = i.uv;
    half3 geoNormal = normalize(i.normal);
    half3 t = normalize(i.tangent.xyz);
    half3 b = cross(geoNormal, t) * i.tangent.w;
    half3 n = geoNormal;
    half metal = _Params.y;
    half smoothness = _Params.z;
    half ao = 1;
    half3 emissive = _LightColor.rgb;
    float variation = 1;
    half wet = 0;
    float height = 1;
    bool stone = _Params.x == 1 || _Params.x == 2;
    if (stone)
    {
        float3 view = float3(dot(t,v),dot(b,v),dot(n,v));
        height = SAMPLE_TEXTURE2D(_Fissure,sampler_BaseMap,uv).r;
        uv += view.xy / (.52 + abs(view.z)) * ((height - .55) * .022);
        height = SAMPLE_TEXTURE2D(_Fissure,sampler_BaseMap,uv).r;
        float2 coord = (wp.xz + wp.y * float2(.69,.82));
        variation = SAMPLE_TEXTURE2D(_Noise,sampler_BaseMap,coord*.37).r;
        ao = lerp(.3,1,smoothstep(.08,.63,height)) * saturate(.75 + variation);
        smoothness += (SAMPLE_TEXTURE2D(_Mask,sampler_BaseMap,uv).r - .25) * .5;
    }
    half4 tex = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv);
    half3 albedo = tex.rgb * _Color.rgb * i.color.rgb;
    if (_Params.x == 4) clip(tex.a - .42);
    if (_Params.x == 3 || _Params.x == 5)
    {
        half3 orm = SAMPLE_TEXTURE2D(_Mask,sampler_BaseMap,uv).rgb;
        metal = saturate(orm.b * _Params.y);
        smoothness = saturate(1 - orm.g + _Params.z);
        ao *= lerp(.6, 1, orm.r);
        if (_Effect.w > .5)
        {
            half power = _Effect.w < 1.5 ? saturate((tex.b - tex.r) * 1.9) * saturate(-i.local.y * 2.5) :
                         _Effect.w < 2.5 ? saturate((tex.b - tex.r) * 3.0) :
                         _Effect.w < 3.5 ? saturate((tex.b - tex.g) * 3.5) :
                         saturate((tex.r - tex.b * 1.6) * 2.1) * saturate(tex.r * 2.4);
            emissive += _LightColor.rgb * power * (2 + .35 * sin(_CryptTime * 4 + wp.y * 6)) - _LightColor.rgb;
        }
    }
    if (_Params.w > 0)
    {
        half3 tangentNormal = SAMPLE_TEXTURE2D(_Bumps,sampler_BaseMap,uv).xyz * 2 - 1;
        if (stone)
        {
            tangentNormal.xy *= .82 + variation;
            albedo *= .69 + .9 * variation;
            if (_Params.x == 2)
            {
                // Water collects between the stones. Break up the reflection
                // with a second, finer layer of crags and glints.
                float puddles = SAMPLE_TEXTURE2D(_Noise,sampler_BaseMap,wp.zx*.112).r;
                wet = smoothstep(.146,.363, variation*.52 + puddles*.62 + .31*(.7-height));
                half2 ripple = SAMPLE_TEXTURE2D(_Grit,sampler_BaseMap,wp.zx*.56).rg * 2 - 1;
                half2 grit = SAMPLE_TEXTURE2D(_Grit,sampler_BaseMap,wp.xz*1.8).rg * 2 - 1;
                tangentNormal.xy = tangentNormal.xy * lerp(.94,.38,wet) +
                                   (ripple * .65 + grit * .45) * lerp(.83,.47,wet);
                smoothness = lerp(smoothness,.81,wet);
                metal = lerp(metal,.14,wet);
                albedo *= lerp(.84,.53,wet);
            }
        }
        n = normalize(n * max(.18,tangentNormal.z) +
                      (t * tangentNormal.x + b * tangentNormal.y) * _Params.w);
    }
    n *= IS_FRONT_VFACE(face,1,-1);

    half3 diffuse = albedo * (1 - .74 * metal);
    half3 f0 = lerp(half3(.052,.052,.052),albedo,metal);
    half rough = clamp(1 - smoothness,.14,.94);
    half3 refl = reflect(-v,n);
    half rim = Pow4(1 - saturate(dot(n,v)));
    half3 ambient = lerp(_CryptBounce.rgb, _CryptSky.rgb, saturate(n.y * .45 + .56));
    // Long strips of warm reflected firelight on the edges of polished metal.
    half3 environment = lerp(_CryptBounce.rgb,_CryptSky.rgb * 1.5, saturate(.43 + refl.y));
    environment += half3(1.3,.58,.21) * smoothstep(.62,.99,abs(refl.x)) * saturate(.7+refl.y);
    environment += half3(.39,.55,1) * pow(saturate(refl.z),8);
    half3 light = ambient * diffuse + environment * (f0 + rim * .19) * (.28 + smoothness);
    if (_Params.x == 2)
    {
        light *= .48 + .3 * wet;
        light += _CryptSky.rgb * wet * rim * .42;
    }
    Light key = GetMainLight(TransformWorldToShadowCoord(wp),true,false);
    light += Illuminate(n,v,diffuse,f0,rough,key);

    InputData inputData = (InputData)0;
    inputData.positionWS = wp;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light localLight = GetAdditionalLight(lightIndex, wp);
        light += Illuminate(n,v,diffuse,f0,rough,localLight);
        if (_Params.x == 2)
        {
            // A flame has a tall reflection. Broaden the lobe vertically,
            // preserving small glints on each facet of the wet stone.
            float3 ray = localLight.direction - refl;
            float offset = dot(ray.xz,ray.xz)*33 + ray.y*ray.y*7;
            float shine = exp2(-offset) + .12 * exp2(-offset*.16);
            half fresnel = .44 + .69 * rim;
            light += localLight.color * localLight.distanceAttenuation *
                     (shine * fresnel * (.37 + wet*2.62));
        }
    LIGHT_LOOP_END

    if (_Effect.y > 0)
    {
        float edge = Burn(i);
        clip(edge);
        emissive += _LightColor.rgb * 5 * (1 - smoothstep(0,.135,edge));
    }
    if (_Effect.z > 0) light += _LightColor.rgb * (.1 + rim) * _Effect.z;
    light += _Effect.x * half3(2.3,1.2,.64);
    if (stone && _Params.x == 2)
    {
        float2 d = wp.xz - _CryptHero.xz;
        light *= 1 - .66 * exp(-dot(d,d) * 1.8);
        UNITY_UNROLL
        for (int k = 0; k < 4; k++)
        {
            float4 s = _CryptShadows[k];
            float2 ds = wp.xz - s.xy;
            light *= 1 - s.w * exp(-dot(ds,ds)*s.z);
        }
    }

    float distanceToEye = distance(_WorldSpaceCameraPos,wp);
    float haze = max(0,distanceToEye - 3.4) * _CryptFog.a;
    if (_Params.x == 3) emissive *= _Color.a;
    float fog = 1 - exp2(-haze * (.74 + haze * .28));
    half3 result = lerp(light * ao + emissive, _CryptFog.rgb, fog);
    return float4(max(0,result),1);
}

ENDHLSL

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            Name "Hall"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertSurface
            #pragma fragment FragSurface
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            ENDHLSL
        }
        Pass
        {
            Name "Caster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertShadow
            #pragma fragment FragDepth
            ENDHLSL
        }
        Pass
        {
            Name "Depth"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertSurface
            #pragma fragment FragDepth
            ENDHLSL
        }
    }
}
