using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

public sealed partial class CryptGame
{
    void DrawCast()
    {
        var g = _run;
        foreach (var e in g.Enemies) DrawEnemy(e);
        foreach (var b in g.Bolts)
        {
            var color = b.Caster.Boss ? Gold : b.Caster.Elite ? Violet : Ice;
            for (var i = 0; i < 8; i++)
            {
                var t = Clamp01((b.Remaining + .014f * i) / b.Duration);
                var p = World(Vector2.Lerp(b.Target,b.Origin,t), Lerp(1.25f,2,t) + .45f * Sin(t*PI));
                Glow(p, color, 1.38f - .14f*i, 1.25f - .15f*i);
                if (i == 0)
                {
                    Glow(p,Color.white,.36f,2);
                    Shape(p,Vector2.one*.55f,color,2);
                }
            }
            Shape(World(b.Target,.04f),Vector2.one*1.95f,color,2,flat:true);
        }

        var riposte = g.Phase == Phase.Riposte;
        var tHit = riposte ? Ease(g.Age / .27f) * (1 - Ease((g.Age-.47f)/.61f)) : 0;
        var floatY = Sin(_time * 3.55f) * .045f;
        var h = World(g.Hero, 1.08f + floatY);
        if (riposte) h = Vector3.Lerp(h, World(g.Nemesis.Pos,1.35f) - Vector3.forward * 1.45f, tHit);
        if (g.Phase == Phase.Dead) h.y -= Ease(g.Age) * 1.8f;
        if (g.Phase == Phase.Victory)
            h = Vector3.Lerp(h, new Vector3(0,1.18f,g.End + 4), Ease((g.Age - .9f) / 3.55f));
        var progress = 1 - g.Attack / .38f;
        var slash = riposte ? tHit : Ease(progress / .3f) * (1 - Ease((progress-.33f)/.67f));
        var guard = g.Guarding ? 1 : 0;
        var lean = g.Strafe * -5 - 5*g.Aim + 12*slash + g.Hurt*15;
        var yaw = 14*g.Aim;
        var sword = h + new Vector3(.65f + g.Aim*.25f - slash*.83f, -.25f + .39f*slash, -.05f + .52f*slash);
        var tilt = -48 + 12*g.Advance + 128*slash - guard * 20;
        if (!riposte && g.Combo > 0)
        {
            // A rising cut, then a forward thrust and a heavy finisher.
            if (g.Combo == 1)
            {
                sword.y += (.62f - progress * 1.35f) * -slash;
                tilt -= 62 * slash;
            }
            else if (g.Combo == 2)
            {
                sword.z += .56f * slash;
                tilt -= 113 * slash;
            }
            else tilt += 37 * slash;
        }
        var shield = h + new Vector3(-.62f+.68f*guard+.2f*g.Aim, -.04f + guard*.39f, .21f + guard*.46f);
        Shape(new Vector3(h.x,.021f,h.z), new(2.75f,1.54f), Color.black,1,flat:true);
        Glow(h - Vector3.up * .7f,Ice,1.55f,.42f);
        ImagePart("Knight-v2", new(200,0,646,1024), h, 1.94f, lean, heat:g.Hurt*2, yaw:yaw);
        ImagePart("Knight", new(49,138,373,775), shield, 1.27f+guard*.2f, -19+guard*21+g.Block*38, yaw:28+yaw);
        // Rotate about the grip, including its offset from the sprite center.
        sword += Quaternion.Euler(0,yaw,tilt) * Vector3.up * .46f;
        ImagePart("Knight", new(1210,0,280,961), sword, 1.51f, tilt, yaw:yaw);
        if (guard > 0)
        {
            var p = shield - new Vector3(0,0,.08f);
            Glow(p,Ice,2.7f,.36f+g.Block*4);
            Shape(p,Vector2.one*(1.85f+g.Block),new(.23f,.64f,1,.43f),2);
        }
        if (slash > .1f)
        {
            var arc = h + new Vector3(g.Aim*.88f,.22f,.68f);
            Shape(arc,new(3.6f,1.07f),new(1,.71f,.35f,slash),3,g.Combo%2==0?24:-32);
            Glow(arc,Gold,2.7f,.38f*slash);
        }
        if (riposte && tHit > 0)
        {
            var at = World(g.Nemesis.Pos,1.6f) - Vector3.forward*.5f;
            Shape(at,new(12,.24f),Color.white,4,33);
            Shape(at,new(8,.09f),Gold,4,-24);
            Glow(at,Gold,5,tHit*1.8f);
            Shape(at,Vector2.one*(g.Age*9),new(1,.69f,.24f,tHit),2);
        }
    }

    void DrawEnemy(Enemy e)
    {
        var g = _run;
        var boss = e.Boss;
        var t = _time * 3 + e.Lane * 2;
        var dead = boss && g.Phase == Phase.Victory ? g.Age : e.Death;
        var fade = 1 - Ease(dead / (boss ? 1.4f : .68f));
        if (fade <= .01f) return;
        var wind = e.Progress;
        var swing = Sin(e.Swing / .37f * PI);
        var dir = (e.Pattern % 2 == 0 ? -1 : 1);
        var h = boss ? 3.68f : e.Elite ? 2.25f : 2.06f;
        var rise = g.Phase == Phase.Arrival ? 1 - Ease(g.Age / 1.25f) : 0;
        var p = World(e.Pos, (boss ? 2.31f : e.Ranged ? 1.78f : 1.31f) + Sin(t)*.09f
                             + wind*.21f - (1-fade)*1.5f - rise * 3.5f);
        p.z += e.Flash*1.8f + wind*.19f - swing*.44f;
        var flash = e.Flash * 3;
        var heat = wind * wind;
        var lean = e.Flash*39 + wind*11 - swing*16 + Sin(t)*2 + (1-fade)*43;
        var yaw = Clamp((e.Pos.x-g.Hero.x)*9,-24,24);
        Shape(World(e.Pos,.018f),new(h*1.52f,h*.83f),Color.black,1,flat:true);
        if (boss)
        {
            ImagePart("Titan",new(387,0,767,1000),p,h,lean*.42f,flash,heat,fade,1,yaw);
            for (var s = -1; s <= 1; s += 2)
            {
                var active = s == dir || e.Move == Move.Burst || e.Move == Move.Sweep;
                var lift = active ? wind : 0;
                var slam = active ? swing : 0;
                var fist = p + new Vector3(s*(1.64f-.83f*slam),-.62f+lift*2.28f-slam*.43f,-.4f-slam*1.12f);
                ImagePart("Titan",new(s<0?0:1103,378,433,533),fist,1.48f+slam*.46f,
                          s*(lift*62-44*slam-12),flash,lift,fade,2);
                Glow(fist,Gold,2.4f, lift*.78f);
            }
            Glow(p + new Vector3(0,.46f,-.26f), Gold,2.5f,.75f+wind);
        }
        else if (e.Ranged)
        {
            ImagePart("Wraiths", new(e.Elite?900:0,0,892,1024),p,h,lean*.55f,flash,0,fade,yaw:yaw);
            var color = e.Elite ? Violet : Ice;
            var orb = p + new Vector3(-.58f,.1f,-.35f);
            Glow(orb,color,.85f+wind*1.72f,.52f+wind);
            Glow(orb,Color.white,wind*.52f+.07f);
            if (wind > 0) Shape(orb,Vector2.one*(.36f+wind*.64f),color,2);
        }
        else
        {
            var sheet = e.Elite ? "Lord" : "Bone";
            ImagePart(sheet,new(396,0,714,1024),p,h,lean,flash,heat,fade,yaw:yaw);
            var hand = p + new Vector3(-.64f - .18f*wind + swing*.5f,.03f + wind*.61f - swing*.26f,-.21f - swing*.4f);
            var tilt = 18 + 54*wind - 128*swing;
            var blade = hand + Quaternion.Euler(0,0,tilt) * Vector3.up * .46f;
            ImagePart(sheet,new(60,0,300,951),blade,1.68f,tilt,flash,wind,fade);
            var shield = p + new Vector3(.64f+wind*.11f,-.12f-wind*.19f,-.28f);
            ImagePart(sheet,new(1123,166,413,821),shield,1.32f,-16-wind*29,flash,heat,fade,yaw:-18);
            if (wind > 0) Glow(blade-Vector3.forward*.2f,Gold,1.6f,wind);
        }
        if (swing > 0 && !e.Ranged)
            Shape(p-Vector3.forward*.85f,new(3.4f,.9f),new(1,.34f,.09f,swing),3,-32);
    }
}

} // namespace Cryptbound
