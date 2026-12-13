using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Vector = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace Cryptbound {

sealed class Art : IDisposable
{
    public static Color Amber => new(1,.39f,.075f);
    public static Color Azure => new(.08f,.45f,1);
    public static Color Violet => new(.49f,.115f,1);
    public static Color Blood => new(1,.055f,.011f);
    public static Color Sun => new(1,.7f,.26f);

    public static Vector3 World(Vector v, float y = 0) => new(v.X, y, v.Y);

    public static Transform Node(string name, Transform parent, Vector3 pos = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    readonly Dictionary<string, Material> _surfaces = new();
    readonly Dictionary<string, Mesh> _meshes = new();
    readonly List<Object> _created = new();
    readonly Shader _shader = Resources.Load<Shader>("Shaders/Catacomb");

    public Material Floor { get; }
    public Material Paving { get; }
    public Material Wall { get; }
    public Material Rock { get; }
    public Material Dark { get; }
    public Material Trim { get; }
    public Material Banner { get; }
    public Material Light { get; }

    public Art()
    {
        Wall = Stone("Wall", 1, .33f, .77f, 1.16f);
        Rock = Stone("Rock", 1, .41f, .76f, .66f);
        Floor = Stone("Floor", 2, .45f, 1.29f, .57f);
        Paving = Stone("Paving", 2, .45f, 1.07f, .79f);
        Dark = Surface("Black iron", new(.18f,.16f,.155f), new(0,.53f,.5f,0));
        Trim = Surface("Gilt", new(.61f,.39f,.18f), new(0,.72f,.71f,0));
        Banner = Surface("Standard", Color.white, new(4,0,.3f,0));
        Banner.SetTexture("_BaseMap", Resources.Load<Texture2D>("Interface/Standard"));
        Light = Own(new Material(Resources.Load<Shader>("Shaders/Lumen")));
    }

    public T Own<T>(T obj) where T : Object
    {
        _created.Add(obj);
        return obj;
    }

    public void Dispose()
    {
        foreach (var item in _created) Object.Destroy(item);
        _created.Clear();
    }

    Material Surface(string name, Color color, Vector4 parameters)
    {
        var mat = Own(new Material(_shader) { name = name });
        mat.SetColor("_Color", color);
        mat.SetVector("_Params", parameters);
        return mat;
    }

    Material Stone(string name, int kind, float gloss, float bump, float shade)
    {
        var mat = Surface(name, new Color(shade,shade,shade), new(kind,.055f,gloss,bump));
        mat.SetTexture("_BaseMap", Resources.Load<Texture>("Stone/" + name + "-basecolor"));
        mat.SetTexture("_Mask", Resources.Load<Texture>("Stone/" + name + "-smoothness"));
        mat.SetTexture("_Fissure", Resources.Load<Texture>("Stone/" + name + "-height"));
        mat.SetTexture("_Bumps", Resources.Load<Texture>("Stone/" + name + "-normal"));
        mat.SetTexture("_Noise", Resources.Load<Texture>("Stone/Rock-basecolor"));
        mat.SetTexture("_Grit", Resources.Load<Texture>("Stone/Rock-normal"));
        return mat;
    }

    public Material Skin(string name)
    {
        if (_surfaces.TryGetValue(name, out var mat)) return mat;
        var armor = name is "Knight" or "Lord" or "Bones";
        var actor = armor || name is "Wisp" or "Revenant" or "Warden";
        mat = Surface(name, Color.white, new(actor ? 3 : 5, armor ? .8f : .48f, armor ? .16f : .025f, .76f));
        if (name == "Caldera") mat.SetVector("_Effect",new Vector4(0,0,0,4));
        if (name == "Caldera") mat.SetVector("_LightColor",Amber*1.4f);
        if (name == "Frost") mat.SetVector("_Effect",new Vector4(0,0,0,2));
        if (name == "Frost") mat.SetVector("_LightColor",Azure*.59f);
        mat.SetTexture("_BaseMap", Resources.Load<Texture>("Models/" + name + "_Color"));
        mat.SetTexture("_Mask", Resources.Load<Texture>("Models/" + name + "_Mask"));
        mat.SetTexture("_Bumps", Resources.Load<Texture>("Models/" + name + "_Normal"));
        _surfaces[name] = mat;
        return mat;
    }

    public Mesh Shape(string model, string part = "Body")
    {
        var key = model + "/" + part;
        if (_meshes.TryGetValue(key, out var mesh)) return mesh;
        foreach (var item in Resources.LoadAll<Mesh>("Models/" + model))
            _meshes[model + "/" + item.name] = item;
        return _meshes[key];
    }

    public static Transform Draw(string name, Mesh mesh, Material mat, Transform parent,
                                 Vector3 pos = default, bool casts = true)
    {
        var t = Node(name, parent, pos);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return t;
    }

    public Transform Prop(string asset, Transform parent, Vector3 pos, float size, float yaw = 0)
    {
        var t = Draw(asset, Shape(asset), Skin(asset), parent, pos);
        t.localScale = Vector3.one * size;
        t.localRotation = Quaternion.Euler(0, yaw, 0);
        return t;
    }

    public static Light Lamp(Transform root, Vector3 pos, Color color, float range, float intensity)
    {
        var light = Node("Radiance", root, pos).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = range;
        light.color = color;
        light.intensity = intensity;
        return light;
    }
}

} // namespace Cryptbound
