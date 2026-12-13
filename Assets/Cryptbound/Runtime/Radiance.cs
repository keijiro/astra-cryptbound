using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Cryptbound {

// All luminous geometry shares one dynamic mesh. The fourth UV component
// offsets the animation of each flame and each wisp.
sealed class Radiance
{
    readonly Mesh _mesh;
    readonly List<Vector3> _pos = new(16384);
    readonly List<Vector4> _uv = new(16384);
    readonly List<Color> _colors = new(16384);
    readonly List<int> _tri = new(24576);
    Vector3 _right, _up;
    Camera _camera;
    public float Gain { get; set; } = 1;

    public Radiance(Art art, Transform root)
    {
        _mesh = art.Own(new Mesh { name = "Fire, spirits and steel", indexFormat = IndexFormat.UInt32 });
        _mesh.MarkDynamic();
        Art.Draw("Light trails", _mesh, art.Light, root, default, false);
    }

    public void Begin(Camera camera)
    {
        _camera = camera;
        _right = camera.transform.right;
        _up = camera.transform.up;
        _pos.Clear();
        _tri.Clear();
        _colors.Clear();
        _uv.Clear();
    }

    public void End()
    {
        _mesh.Clear(false);
        _mesh.SetVertices(_pos);
        _mesh.SetUVs(0, _uv);
        _mesh.SetColors(_colors);
        _mesh.SetTriangles(_tri, 0, true);
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                     Color color, int style, float seed = 0, float opacity = 1)
    {
        color.r *= Gain;
        color.g *= Gain;
        color.b *= Gain;
        var i = _pos.Count;
        _pos.Add(a); _pos.Add(b); _pos.Add(c); _pos.Add(d);
        _uv.Add(new(0,0,style,seed)); _uv.Add(new(1,0,style,seed));
        _uv.Add(new(1,1,style,seed)); _uv.Add(new(0,1,style,seed));
        _colors.Add(color);
        color.a *= opacity;
        _colors.Add(color); _colors.Add(color);
        color.a = 1;
        _colors.Add(color);
        _tri.Add(i); _tri.Add(i+1); _tri.Add(i+2);
        _tri.Add(i+2); _tri.Add(i+3); _tri.Add(i);
    }

    public void Sprite(Vector3 p, float w, float h, Color col, int kind = 0,
                       float spin = 0, float seed = 0)
    {
        var x = (_right * Cos(spin) + _up * Sin(spin)) * (w * .5f);
        var y = (_up * Cos(spin) - _right * Sin(spin)) * (h * .5f);
        col.a = 1;
        Quad(p-x-y, p+x-y, p+x+y, p-x+y, col, kind, seed);
    }

    public void Halo(Vector3 p, float size, Color col) => Sprite(p, size, size, col);

    public void Ground(Vector3 p, float diameter, Color col, int kind = 5)
    {
        var x = Vector3.right * (diameter * .5f);
        var y = Vector3.forward * (diameter * .5f);
        col.a = 1;
        Quad(p-x-y,p+x-y,p+x+y,p-x+y,col,kind);
    }

    public void Lane(Vector3 center, float radius, float depth, Color col, float progress)
    {
        var x = Vector3.right * radius;
        var z = Vector3.forward * (depth * .5f);
        col.a = 1;
        Quad(center-x-z,center+x-z,center+x+z,center-x+z,col,12,progress);
    }

    public void Line(Vector3 a, Vector3 b, float width, Color col)
    {
        var n = Vector3.Cross(a-b,_camera.transform.position-b).normalized * (width * .5f);
        col.a = 1;
        Quad(a-n,b-n,b+n,a+n,col,3);
    }

    public void Shaft(Vector3 top, Vector3 foot, float width, Color col)
    {
        var d = _right * width;
        col.a = 1;
        Quad(foot-d*1.4f,foot+d*1.4f,top+d*.44f,top-d*.44f,col,8);
    }

    public void Flame(Vector3 p, Color col, float size, float seed)
    {
        var c = p + _up * (.31f * size);
        Halo(c, 2.26f * size, col * .62f);
        Sprite(c, size * .84f, size * 1.04f, col * 2.9f, 1, 0, seed);
        Sprite(c - _up * (.08f * size), size * .63f, size, col * 2, 1, .12f, seed + 2);
        Halo(p + _up * .09f, size * .65f, col * 3);
    }
}

} // namespace Cryptbound
