using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;

namespace Cryptbound {

// A single, resolution-independent UI Toolkit canvas. Consecutive marks that
// share a texture are batched. Labels are retained and laid out in panel units.
sealed class Manuscript
{
    readonly VisualElement _page;
    readonly FontDefinition _display, _body;
    readonly Texture2D _logo, _sigils;
    readonly Dictionary<Species, Texture2D> _portraits = new();
    readonly List<Label> _labels = new();
    readonly List<Mark> _marks = new(256);
    int _count;
    public float Width { get; private set; }
    public float Height { get; private set; }
    public float X => Width * .5f;
    public float Y => Height * .5f;
    public float Alpha { get; set; } = 1;

    public static Color Gold => new Color32(231, 189, 117, 255);
    public static Color Pale => new Color32(255, 233, 177, 255);
    public static Color Ivory => new Color32(255, 246, 225, 255);
    public static Color Mist => new Color32(200, 202, 208, 255);
    public static Color Ink => new Color32(6, 8, 14, 255);
    public static Color Rust => new Color32(255, 105, 71, 255);
    public static Color Jade => new Color32(126, 245, 177, 255);
    public static Color Sky => new Color32(115, 207, 255, 255);
    public static Color Fade(Color color, float opacity)
    {
        color.a *= Clamp01(opacity);
        return color;
    }

    struct Mark
    {
        public Vector2 A, B, C, D;
        public Color32 CA, CB, CC, CD;
        public Rect UV;
        public Texture Texture;
    }

    public Manuscript(VisualElement root)
    {
        _page = root.Q("Page") ?? root;
        _display = FontDefinition.FromFont(Resources.Load<Font>("Interface/Cinzel"));
        _body = FontDefinition.FromFont(Resources.Load<Font>("Interface/AlegreyaSans"));
        _logo = Resources.Load<Texture2D>("Interface/Logo");
        _sigils = Resources.Load<Texture2D>("Interface/Sigils");
        _page.generateVisualContent += Draw;
    }

    public void Detach()
    {
        _page.generateVisualContent -= Draw;
        foreach (var label in _labels) label.RemoveFromHierarchy();
    }

    public bool Begin()
    {
        Width = _page.contentRect.width;
        Height = _page.contentRect.height;
        if (!(Width > 0 && Height > 0)) return false;
        Alpha = 1;
        _marks.Clear();
        _count = 0;
        return true;
    }

    public void End()
    {
        for (var i = _count; i < _labels.Count; i++)
            _labels[i].style.display = DisplayStyle.None;
        _page.MarkDirtyRepaint();
    }

    public void Text(string value, float x, float y, float size, Color color,
                     bool display = false, float spacing = 0, int align = 0,
                     float width = 800, float wrap = 0)
    {
        if (color.a * Alpha < .005f) return;
        if (_count >= _labels.Count)
        {
            var item = new Label { pickingMode = PickingMode.Ignore, enableRichText = false };
            var s = item.style;
            s.position = Position.Absolute;
            s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0;
            s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0;
            s.overflow = Overflow.Visible;
            s.textShadow = new TextShadow { color = new Color(0,0,0,.91f), offset = new(0,2), blurRadius = 3 };
            _labels.Add(item);
            _page.Add(item);
        }
        var label = _labels[_count++];
        var style = label.style;
        var h = wrap > 0 ? wrap : Ceil(size * 1.66f);
        label.text = value;
        style.display = DisplayStyle.Flex;
        style.whiteSpace = wrap > 0 ? WhiteSpace.Normal : WhiteSpace.NoWrap;
        style.unityFontDefinition = display ? _display : _body;
        style.unityTextAlign = align == 0 ? TextAnchor.MiddleCenter :
                               align == -1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        style.color = color;
        style.opacity = Alpha;
        style.fontSize = size;
        style.letterSpacing = spacing;
        style.left = Round(x - width * (.5f + .5f * align));
        style.top = Round(y - h * .5f);
        style.width = width;
        style.height = h;
    }

    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d,
              Color ca, Color cb, Color cc, Color cd, Texture texture = null, Rect uv = default)
    {
        _marks.Add(new Mark {
            A = a, B = b, C = c, D = d, Texture = texture, UV = uv,
            CA = Fade(ca,Alpha), CB = Fade(cb,Alpha), CC = Fade(cc,Alpha), CD = Fade(cd,Alpha)
        });
    }

    public void Rect(float x, float y, float w, float h, Color col)
      => Quad(new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h),col,col,col,col);

    public void Wash(float x, float y, float w, float h, Color a, Color b, bool across = false)
      => Quad(new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h),a,across ? b : a,b,across ? a : b);

    public void Shade(float opacity) => Rect(0,0,Width,Height,Fade(Ink,opacity));

    public void Line(float x, float y, float u, float v, float w, Color col)
    {
        var a = new Vector2(x,y);
        var b = new Vector2(u,v);
        var d = new Vector2(y-v,u-x).normalized * (w * .5f);
        Quad(a-d,b-d,b+d,a+d,col,col,col,col);
    }

    public void Diamond(float x, float y, float w, float h, Color c)
      => Quad(new(x,y-h),new(x+w,y),new(x,y+h),new(x-w,y),c,c,c,c);

    public void Star(float x, float y, float size, Color c)
    {
        Diamond(x,y,size*.22f,size,c);
        Diamond(x,y,size*.8f,size*.18f,c);
        Diamond(x,y,size*.34f,size*.34f,c);
    }

    public void Frame(float x, float y, float w, float h, Color c, float stroke = 1)
    {
        Rect(x,y,w,stroke,c);
        Rect(x,y+h-stroke,w,stroke,c);
        Rect(x,y,stroke,h,c);
        Rect(x+w-stroke,y,stroke,h,c);
    }

    public void Divider(float x, float y, float span, Color col, float gap = 14)
    {
        var clear = Fade(col,0);
        Wash(x-span,y,span-gap,1.35f,clear,col,true);
        Wash(x+gap,y,span-gap,1.35f,col,clear,true);
        Diamond(x-gap,y,3.8f,3.8f,col);
        Diamond(x+gap,y,3.8f,3.8f,col);
        if (gap <= 18) Star(x,y,10,col);
    }

    public void Arrow(float x, float y, int dir, Color col)
    {
        Line(x-dir*5,y-9,x+dir*4,y,2,col);
        Line(x-dir*5,y+9,x+dir*4,y,2,col);
    }

    public void Key(string name, float x, float y, float size, Color color, float width = 0)
    {
        var w = width <= 0 ? size * 1.04f : width;
        var left = x - w / 2;
        var top = y - size / 2;
        Rect(left,top,w,size+2,Fade(Ink,.95f));
        Wash(left,top,w,size,Fade(color,.19f),Fade(color,.035f));
        Frame(left,top,w,size,Fade(color,.9f),1.4f);
        Rect(left,top+size,w,2,Fade(color,.4f));
        Text(name,x,y,size*.64f,color,true,.4f);
    }

    public void Logo(float x, float y, float w)
      => Image(_logo,x,y,w,w/3,new(0,0,1,1),Color.white);

    public void Portrait(Species kind, float x, float y, float size)
    {
        if (!_portraits.TryGetValue(kind,out var portrait))
            _portraits[kind] = portrait = Resources.Load<Texture2D>("Bestiary/" + kind);
        Image(portrait,x,y,size,size,new(0,0,1,1),Color.white);
    }

    public void Icon(Gift gift, float x, float y, float size, float opacity = 1)
    {
        var i = (int)gift;
        var uv = new Rect(i%4*.25f+.002f,.75f-i/4*.25f+.002f,.246f,.246f);
        Image(_sigils,x,y,size,size,uv,Fade(Color.white,opacity));
    }

    void Image(Texture texture, float x, float y, float w, float h, Rect uv, Color color)
    {
        x -= w/2;
        y -= h/2;
        Quad(new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h),color,color,color,color,texture,uv);
    }

    static Vertex V(Vector2 p, Color32 col, float u, float v)
      => new() { position = new(p.x,p.y,Vertex.nearZ), tint = col, uv = new(u,v) };

    void Draw(MeshGenerationContext context)
    {
        for (var i = 0; i < _marks.Count;)
        {
            var start = i;
            var tex = _marks[i].Texture;
            while (i < _marks.Count && _marks[i].Texture == tex) i++;
            var count = i - start;
            var mesh = context.Allocate(count*4,count*6,tex);
            for (var j = start; j < i; j++)
            {
                var m = _marks[j];
                var uv = m.UV;
                mesh.SetNextVertex(V(m.A,m.CA,uv.xMin,uv.yMax));
                mesh.SetNextVertex(V(m.B,m.CB,uv.xMax,uv.yMax));
                mesh.SetNextVertex(V(m.C,m.CC,uv.xMax,uv.yMin));
                mesh.SetNextVertex(V(m.D,m.CD,uv.xMin,uv.yMin));
                var k = (j-start)*4;
                mesh.SetNextIndex((ushort)k);
                mesh.SetNextIndex((ushort)(k+1));
                mesh.SetNextIndex((ushort)(k+2));
                mesh.SetNextIndex((ushort)k);
                mesh.SetNextIndex((ushort)(k+2));
                mesh.SetNextIndex((ushort)(k+3));
            }
        }
    }
}

} // namespace Cryptbound
