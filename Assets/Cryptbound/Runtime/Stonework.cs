using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Cryptbound {

// Assemble a whole bay of the vault in local coordinates. All the blocks
// made from the same stone become one draw, including the arch voussoirs.
sealed class Stonework
{
    readonly List<Vector3> _positions = new();
    readonly List<Vector2> _uv = new();
    readonly List<Color> _colors = new();
    readonly List<int> _indices = new();

    public void Face(Vector3 p, Vector3 x, Vector3 y, Vector2 uv,
                     Vector2 span, float shade = 1)
      => Quad(p,p+x,p+x+y,p+y,uv,span,shade);

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Vector2 span, float shade)
    {
        var k = _positions.Count;
        _positions.Add(a);
        _positions.Add(b);
        _positions.Add(c);
        _positions.Add(d);
        _uv.Add(uv);
        _uv.Add(uv + Vector2.right * span.x);
        _uv.Add(uv + span);
        _uv.Add(uv + Vector2.up * span.y);
        for (var i = 0; i < 4; i++) _colors.Add(new Color(shade,shade,shade));
        _indices.Add(k);
        _indices.Add(k+1);
        _indices.Add(k+2);
        _indices.Add(k);
        _indices.Add(k+2);
        _indices.Add(k+3);
    }

    public void Block(Vector3 p, Vector3 size, float shade = 1, float angle = 0,
                      float bevel = .024f, float tile = 1.8f)
    {
        var q = Quaternion.Euler(0,0,angle);
        var u = q * right;
        var v = q * up;
        var w = forward;
        var r = size.x * .5f;
        var h = size.y * .5f;
        var d = size.z * .5f;
        bevel = Mathf.Min(bevel, Mathf.Min(r, Mathf.Min(h,d)) * .47f);
        var offset = new Vector2(p.z*.57f+p.x, p.y*.68f);
        void Side(Vector3 n, Vector3 a, Vector3 b, float x, float y, float s)
        {
            var c = p+n;
            var l = (x-bevel)*a;
            var m = (y-bevel)*b;
            Face(c-l-m,l*2,m*2,offset,new(x*2/tile,y*2/tile),s);
            if (bevel <= .0001f) return;
            var t = n.normalized*bevel;
            var outer = .5f * bevel * t.normalized;
            // Two adjacent faces supply the beveled edge between them.
            var o = c - outer;
            var z = a*(x-bevel*.5f);
            var k = b*(y-bevel*.5f);
            var narrow = new Vector2(2*x/tile,bevel/tile);
            var tall = new Vector2(2*y/tile,bevel/tile);
            Quad(c-l+m,c+l+m,o+z+k,o-z+k,offset,narrow,s*1.22f);
            Quad(c+l-m,c-l-m,o-z-k,o+z-k,offset,narrow,s*1.06f);
            Quad(c+l+m,c+l-m,o+z-k,o+z+k,offset,tall,s*1.1f);
            Quad(c-l-m,c-l+m,o-z+k,o-z-k,offset,tall,s*1.1f);
        }
        Side(w*d,u,v,r,h,shade);
        Side(-w*d,-u,v,r,h,shade);
        Side(u*r,-w,v,d,h,shade);
        Side(-u*r,w,v,d,h,shade);
        Side(v*h,u,-w,r,d,shade);
        Side(-v*h,u,w,r,d,shade*.78f);
    }

    public Mesh Finish(Art art, string name)
    {
        var mesh = art.Own(new Mesh { name = name });
        mesh.SetVertices(_positions);
        mesh.SetColors(_colors);
        mesh.SetUVs(0,_uv);
        mesh.SetTriangles(_indices,0,true);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.UploadMeshData(true);
        return mesh;
    }
}

} // namespace Cryptbound
