using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Cryptbound {

// The warden keeps its three rigid body parts. Decorations inherit the
// torso pose while the floating seals turn independently behind it.
sealed class Regalia
{
    readonly Art _art;
    readonly Transform _mount;
    readonly Transform[] _sets = new Transform[9];
    Transform _active;
    int _style;
    public Color Tint { get; private set; }

    public Regalia(Art art, Transform body)
    {
        _art = art;
        _mount = Art.Node("Insignia",body);
        _mount.localScale = one/body.localScale.x;
    }

    public void Dress(int floor, float time, float death, Color light, Radiance fx)
    {
        var style = floor <= Run.LastCircle ? floor : 2+(floor-9)%7;
        if (_style != style)
        {
            _style = style;
            if (_active != null) _active.gameObject.SetActive(false);
            _active = _sets[style] ??= Make(style);
            _active.gameObject.SetActive(true);
            Tint = style switch
            {
                2 => new(.84f,.87f,.66f),
                3 => new(.64f,1.08f,1.53f),
                4 => new(.57f,.36f,.28f),
                5 => new(1.56f,1.32f,1.83f),
                6 => new(.56f,.83f,.57f),
                7 => new(.36f,.28f,.42f),
                8 => new(1.25f,.84f,.42f),
                _ => Color.white
            };
        }
        var fall = 1-Ease(death);
        _mount.localScale = one*(Max(.0001f,fall)/_mount.parent.localScale.x);
        if (style is 5 or 8)
        {
            var direction = style == 5 ? -1 : 1;
            _active.localRotation = Quaternion.Euler(0,0,direction*(time*6+death*85));
            var radius = style == 5 ? 1.78f : 1.97f;
            var count = style == 5 ? 9 : 12;
            for (var i = 0; i < count; i++)
            {
                var a = 2*PI*i/count;
                var p = _active.TransformPoint(new(Sin(a)*radius,Cos(a)*radius,.105f));
                fx.Halo(p,.51f,light*fall*.86f);
                fx.Sprite(p,.17f,.17f,light*fall*2.55f,7,a+time*.73f);
            }
        }
        if (style == 4)
        {
            for (var i = 0; i < 2; i++)
            {
                var vent = _active.GetChild(i).TransformPoint(new(0,.78f,.037f));
                fx.Flame(vent,Art.Amber*fall,.46f*fall,i+1);
            }
        }
        if (style == 7)
        {
            for (var i = 0; i < 2; i++)
            {
                var pendant = _active.GetChild(i);
                pendant.localRotation = Quaternion.Euler(6*Sin(time*2+i),time*27,
                                                         12*Sin(time*2.12f+i*3));
                fx.Flame(pendant.TransformPoint(down*1.33f),light*fall,.71f*fall,i);
            }
        }
    }

    static float Ease(float death) => SmoothStep(0,1,Clamp01((death-.06f)*1.15f));

    Transform Make(int style)
    {
        var node = Art.Node("Guardian " + style,_mount);
        if (style == 2)
        {
            var jewel = new Stonework();
            jewel.Block(zero,new(.205f,.145f,.07f),1.15f);
            jewel.Block(up*.145f,new(.072f,.23f,.057f),1.36f);
            jewel.Block(up*.253f,new(.094f,.094f,.066f),1.5f,45);
            var mesh = jewel.Finish(_art,"Crown");
            for (var i = 0; i < 12; i++)
            {
                var q = Quaternion.Euler(0,i*30,0);
                var plate = Art.Draw("Finial",mesh,_art.Trim,node,new(0,1.4f,.11f));
                plate.localPosition += q*forward*.371f;
                plate.localRotation = q;
                plate.localScale = new(1,i%3 == 0 ? 1.92f : 1.11f,1);
            }
        }
        else if (style is 3 or 4 or 6)
        {
            var prop = style == 3 ? "Frost" : style == 4 ? "Caldera" : "Thorns";
            for (var side = -1; side <= 1; side += 2)
            {
                var thorn = style == 6;
                var height = thorn ? 2.32f : style == 3 ? 1.38f : 1.96f;
                var y = thorn ? .32f : style == 3 ? .49f : .54f;
                var offset = new Vector3(.91f*side,y,style == 3 ? -.17f : .04f);
                var horn = _art.Prop(prop,node,offset,height);
                horn.localRotation = Quaternion.Euler(-9,20*side,-side*(thorn ? 31 : 26));
                if (thorn) horn.localScale = new(1.83f,height,1.73f);
            }
        }
        else if (style is 5 or 8)
        {
            node.localPosition = new(0,.21f,-1.05f);
            var sun = style == 8;
            var count = sun ? 12 : 9;
            var radius = sun ? 1.97f : 1.78f;
            var rim = new Stonework();
            var spokes = new Stonework();
            for (var i = 0; i < count*4; i++)
            {
                var a = PI*.5f*i/count;
                var dir = new Vector3(Sin(a),Cos(a),0);
                var angle = -a*Rad2Deg;
                rim.Block(dir*radius,new(1.52f*radius/count,.078f,.12f),1,angle,.012f);
                rim.Block(dir*(radius-.22f),new(1.48f*(radius-.22f)/count,.039f,.06f),.83f,angle,.008f);
                if (i%4 == 0)
                {
                    spokes.Block(dir*radius,new(.21f,.21f,.18f),1.37f,angle+45,.02f);
                    spokes.Block(dir*(radius-.255f),new(.092f,.32f,.09f),1.17f,angle);
                    if (sun) spokes.Block(dir*(radius+.29f),new(.078f,.56f,.11f),1.55f,angle);
                }
                else if (sun || i%2 == 0)
                    spokes.Block(dir*(radius+.079f),new(.042f,.255f,.063f),1.11f,angle);
            }
            Art.Draw("Seal",rim.Finish(_art,"Annulus"),_art.Trim,node);
            Art.Draw("Teeth",spokes.Finish(_art,"Rays"),_art.Trim,node);
        }
        else if (style == 7)
        {
            var arch = new Stonework();
            for (var side = -1; side <= 1; side+=2)
            {
                var pivot = Art.Node("Chain",node,new(side*1.86f,1.04f,-.51f));
                _art.Prop("Cage",pivot,down*1.63f,1.64f);
                arch.Block(new(side*1.27f,.83f,-.51f),new(1.54f,.145f,.17f),.89f,side*21);
                arch.Block(new(side*1.85f,1.05f,-.51f),one*.23f,1.28f,45);
            }
            Art.Draw("Yoke",arch.Finish(_art,"Yoke"),_art.Trim,node);
        }
        return node;
    }
}

} // namespace Cryptbound
