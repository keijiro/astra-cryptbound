using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

public sealed partial class CryptGame
{
    sealed class Spark
    {
        public Vector3 Pos, Velocity;
        public Color Tint;
        public float Life;
    }

    sealed class Number
    {
        public Vector3 Pos;
        public string Text;
        public float Life;
    }

    readonly List<Spark> _sparks = new();
    readonly List<Number> _numbers = new();

    void OnEffect(string name, Vector2 at, float value)
    {
        var volume = name switch
        {
            "Swing" => .35f, "Hit" => .48f, "Guard" => .48f, "Counter" => .72f,
            "Roar" => .54f, "Rise" => .44f, "Death" => .58f, _ => .86f
        };
        _sounds.PlayOneShot(_clips[name == "Gate" ? "OpenGate" : name], volume);
        if (name == "Swing" || name == "Cue" || name == "Spell" || name == "Death") return;
        var large = name == "Counter" || name == "Parry" || name == "Gate";
        _shake = Max(_shake, large ? .46f : name == "Hurt" || name == "Smash" ? .32f : .095f);
        if (large) _flare = name == "Counter" ? .86f : .52f;
        if (name == "Hit")
            _numbers.Add(new Number { Pos = World(at,1.8f), Text = value.ToString("0"), Life = .71f });
        var color = name == "Guard" || name == "Parry" ? Ice : name == "Hurt" ? Color.red : Gold;
        for (var i = 0; i < (large ? 82 : 16); i++)
        {
            var velocity = Random.insideUnitSphere * (large ? 9 : 4) + Vector3.up * 2;
            var pos = World(at,1.41f) + Vector3.forward * (at == _run.Hero ? .52f : -.58f);
            _sparks.Add(new Spark { Pos = pos, Velocity = velocity, Life = Random.Range(.21f,.78f),
                                   Tint = Color.Lerp(color, Color.white, Random.value * .52f) });
        }
    }

    void DrawEffects(float dt)
    {
        if (_last == Phase.Parry) dt *= .13f;
        if (_last == Phase.Reward) dt = 0;
        for (var i = _sparks.Count-1; i >= 0; i--)
        {
            var p = _sparks[i];
            p.Life -= dt;
            if (p.Life < 0 || p.Pos.y < 0) { _sparks.RemoveAt(i); continue; }
            p.Velocity += Vector3.down * (dt*9);
            p.Pos += p.Velocity*dt;
            var tilt = Rad2Deg * Atan2(p.Velocity.y,p.Velocity.x);
            Shape(p.Pos,new(.29f*p.Life,.024f),p.Tint,4,tilt);
            Glow(p.Pos,p.Tint,.22f,.62f);
        }
        for (var i = _numbers.Count-1; i >= 0; i--)
        {
            var n = _numbers[i];
            n.Life -= dt;
            n.Pos += Vector3.up*(dt*1.28f);
            if (n.Life < 0) _numbers.RemoveAt(i);
        }
        for (var i = 0; i < 94; i++)
        {
            var p = new Vector3(Sin(i*72.4f)*3.71f+.21f*Sin(_time+i),
                                Repeat(i*1.69f+_time*.33f,4.7f),
                                Floor(_eye.z/18)*18 + Repeat(i*3.41f,18));
            if (p.z < _eye.z) p.z += 18;
            Glow(p, i%3==0 ? Ice : Gold, .083f + .04f*Sin(i), .74f);
        }
    }
}

} // namespace Cryptbound
