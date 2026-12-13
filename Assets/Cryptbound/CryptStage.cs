using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

public sealed partial class CryptGame
{
    Mesh _quad, _cube;
    Material _stone, _paving, _light, _shade;
    MaterialPropertyBlock _props;
    readonly Dictionary<string, Material> _images = new();
    readonly List<Material> _materials = new();
    static readonly Color Gold = new(1,.46f,.09f);
    static readonly Color Ice = new(.14f,.48f,1);
    static readonly Color Violet = new(.62f,.18f,1);

    Material Make(string shader, string texture = null)
    {
        var mat = new Material(Resources.Load<Shader>(shader));
        if (texture != null) mat.mainTexture = Resources.Load<Texture2D>(texture);
        _materials.Add(mat);
        return mat;
    }

    void InitStage()
    {
        _stage = new GameObject("Crypt").transform;
        _cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        _props = new MaterialPropertyBlock();
        _stone = Make("Crypt", "Stone");
        _paving = Make("Crypt", "Paving");
        _light = Make("Apparition");
        _light.SetFloat("_Dst", 1);
        _light.renderQueue = 3100;
        _shade = Make("Apparition");
        _shade.renderQueue = 2900;
        foreach (var name in new[] { "Knight", "Knight-v2", "Bone", "Lord", "Titan", "Wraiths", "Relics", "CryptProps", "Gate" })
        {
            var mat = Make("Apparition", name);
            mat.SetFloat("_Write", 1);
            _images.Add(name, mat);
        }
    }

    void OnDestroy()
    {
        if (_stage != null) Destroy(_stage.gameObject);
        foreach (var m in _materials) Destroy(m);
        if (_style != null) _style.font = null;
        _style = null;
        if (_font != null) Destroy(_font);
    }

    Transform _stage;
    readonly List<(MeshRenderer renderer, MeshFilter filter)> _pool = new();
    int _used;

    void Place(Mesh mesh, Material mat, Vector3 pos, Quaternion rotation, Vector3 size, MaterialPropertyBlock props)
    {
        if (_used == _pool.Count)
        {
            var item = new GameObject("Fragment", typeof(MeshFilter), typeof(MeshRenderer));
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            item.transform.SetParent(_stage, false);
            _pool.Add((renderer, item.GetComponent<MeshFilter>()));
        }
        var (part, filter) = _pool[_used++];
        part.enabled = true;
        part.transform.SetPositionAndRotation(pos, rotation);
        part.transform.localScale = size;
        if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
        if (part.sharedMaterial != mat) part.sharedMaterial = mat;
        part.SetPropertyBlock(props);
    }

    void Box(Vector3 pos, Vector3 size, bool floor = false)
    {
        Place(_cube, floor ? _paving : _stone, pos, Quaternion.identity, size, null);
    }

    void Plane(Material mat, Vector3 pos, Vector2 size, Quaternion rotation,
               Vector4 rect, Color tint, Vector4 style)
    {
        _props.SetVector("_Rect", rect);
        _props.SetVector("_Style", style);
        _props.SetVector("_Tint", tint);
        Place(_quad, mat, pos, rotation, new Vector3(size.x, size.y, 1), _props);
    }

    // Bounds are measured in pixels from the top left of each original atlas.
    void ImagePart(string sheet, Rect crop, Vector3 pos, float height, float spin = 0,
                   float hit = 0, float heat = 0, float alpha = 1, float mask = 0, float yaw = 0)
    {
        var mat = _images[sheet];
        var ratio = sheet == "Wraiths" ? 1792 : sheet == "Gate" || sheet == "Knight-v2" ? 1024 : 1536;
        var rect = new Vector4(crop.x / ratio, 1 - crop.yMax / 1024, crop.width / ratio, crop.height / 1024);
        var size = new Vector2(height * crop.width / crop.height, height);
        Plane(mat, pos, size, Quaternion.Euler(0, yaw, spin), rect, new Color(1,1,1,alpha), new(0,hit,heat,mask));
    }

    void Glow(Vector3 pos, Color color, float size, float intensity = 1)
        => Plane(_light, pos, Vector2.one * size, _view, default,
                 new Color(color.r,color.g,color.b,intensity), new(1,0,0,0));

    void Shape(Vector3 pos, Vector2 size, Color c, int style, float spin = 0, bool flat = false)
        => Plane(c == Color.black ? _shade : _light, pos, size,
                 flat ? Quaternion.Euler(90,0,0) : _view * Quaternion.Euler(0,0,spin),
                 default, c, new(style,0,0,0));

    void DrawStage()
    {
        var g = _run;
        var fire = (g.Floor % 5) switch
        {
            2 => new Color(1,.21f,.045f), 3 => new Color(.18f,.63f,1),
            4 => new Color(.53f,.2f,1), 0 => new Color(1,.14f,.08f), _ => new Color(1,.39f,.115f)
        };
        var mist = Color.Lerp(new Color(.038f,.064f,.125f), fire * .095f, .27f);
        Shader.SetGlobalVector("_Mist", mist);
        Shader.SetGlobalVector("_Fire", fire);
        Shader.SetGlobalFloat("_Clock", _time);
        _camera.backgroundColor = mist.gamma;
        var start = FloorToInt(_eye.z / 6) * 6;
        var length = 48;
        var center = start + length * .5f - 6;
        Box(new(0,-.3f,center), new(10,.6f,length), true);
        Box(new(0,5.8f,center), new(10,.6f,length));
        for (var s = -1; s <= 1; s += 2)
        {
            Box(new(s*5,2.75f,center), new(1,5.5f,length));
            Box(new(s*4.5f,.18f,center), new(.66f,.36f,length));
            Box(new(s*4.5f,5,center), new(.7f,.66f,length));
        }
        for (var z = start; z < start + 39 && z <= g.End + 2; z += 6)
        {
            Box(new(0,5.3f,z), new(9,.56f,.82f));
            for (var s = -1; s <= 1; s += 2)
            {
                Box(new(s*4.32f,2.6f,z), new(.98f,5.2f,1));
                Box(new(s*4.32f,.44f,z), new(1.37f,.88f,1.38f));
                Box(new(s*4.32f,4.74f,z), new(1.43f,.66f,1.42f));
                Box(new(s*4.32f,4.23f,z), new(1.18f,.3f,1.22f));
                var x = s * 3.63f;
                var pulse = .94f + .055f * Sin(z + _time * 13 + s);
                ImagePart("Relics", new(567,12,256,749), new(x,2.45f,z-.52f), 1.46f * pulse, yaw:s*39);
                var flame = new Vector3(x-.09f*s,2.88f,z-.65f);
                Glow(flame, fire, 2.85f * pulse, .88f);
                Glow(flame, Gold, .7f * pulse, 1.65f);
                var motif = Abs(z / 6 + s * 2 + g.Floor) % 5;
                if (motif == 0 || g.Floor % 5 == 4 && motif % 2 == 0)
                {
                    ImagePart("CryptProps", new(587,0,362,1024), new(s*4.38f,2.84f,z+3), 4, yaw:s*87);
                    Glow(new(s*4.11f,2.94f,z+3),Ice,3.4f,.48f);
                }
                else if (motif % 2 == 0)
                    ImagePart("Relics", new(4,0,540,1020), new(s*4.34f,3.14f,z+3), 3.2f, yaw:s*86);
                if (motif == 1 || g.Floor % 5 == 0 && motif == 3)
                    ImagePart("CryptProps", new(88,0,390,1024), new(s*3.84f,1.96f,z+3), 3.97f, yaw:s*36);
                else if (motif == 2 || g.Floor % 5 == 3)
                {
                    ImagePart("CryptProps", new(985,365,551,658), new(s*3.68f,.73f,z+1.76f), 1.52f, yaw:s*22);
                    Glow(new(s*3.48f,1.12f,z+1.65f),Gold,1.46f,.62f);
                }
                else if (motif == 3)
                    ImagePart("Relics", new(822,430,714,594), new(s*3.68f,.72f,z+1.85f), 1.46f, yaw:s*24);
            }
        }
        if (g.End - _eye.z > 40) return;
        var lift = g.Phase == Phase.Victory ? Ease((g.Age - 1) / 2.5f) : 0;
        Box(new(0,4.91f,g.End+.68f), new(10,1.36f,1.25f));
        for (var side = -1; side <= 1; side += 2)
        {
            Box(new(side*3.19f,2.7f,g.End+.68f), new(3.28f,5.6f,1.25f));
            if (lift <= 0) continue;
            for (var i = 0; i < 5; i++)
            {
                var z = g.End + 2 + i*3;
                Box(new(side*2.17f,2.5f,z), new(.71f,5.3f,.9f));
                Glow(new(side*1.79f,1.95f,z), Ice, 2.65f, .78f);
            }
        }
        ImagePart("Gate", new(0,0,1024,1024), new(0,2.72f + 6*lift,g.End), 5.7f);
        Glow(new(0,2.7f + 6*lift,g.End-.2f), Gold, 2.6f, .62f);
        if (lift > 0) Glow(new(0,1.47f,g.End+8), Ice, 14, lift*1.38f);
    }
}

} // namespace Cryptbound
