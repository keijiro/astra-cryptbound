using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

public sealed partial class Delve
{
    public float Strafe, Advance;
    public float SwingTime => .63f - .045f * Rank(Skill.Chain);

    void StepHero(float dt, Controls input)
    {
        Hurt = Max(0, Hurt - dt);
        Block = Max(0, Block - dt);
        Broken = Max(0, Broken - dt);
        Attack = Max(0, Attack - dt);
        _swingDelay -= dt;
        _nextCue -= dt;
        _grace -= dt;
        _rest -= dt;
        _chainTime -= dt;
        _blessed -= dt;
        _parry -= dt;
        if (!input.Guard) _released = true;
        var press = (input.Press || _queuedGuard) && _rest < .3f;
        Guarding = (input.Guard || press || _parry > 0) && _released && Broken <= 0 && Stamina > 0;
        if (Guarding)
        {
            if (press)
            {
                _parry = Window;
                _swingDelay = Max(.16f, _swingDelay);
                Attack = 0;
                Drain(8);
            }
            Drain(36 * dt);
        }
        else if (_rest <= 0 && Broken <= 0)
            Stamina = Min(Capacity, Stamina + (37 + Rank(Skill.Renewal) * 10) * dt);

        var axis = Vector2.ClampMagnitude(input.Axis, 1);
        var speed = (3.6f + Rank(Skill.Stride) * .62f) * (Guarding ? .55f : Attack > .18f ? .56f : 1);
        var pos = Hero + axis * (dt * speed);
        var front = End - 1;
        Target = null;
        var best = float.MaxValue;
        foreach (var e in Enemies)
        {
            if (!e.Alive) continue;
            front = Min(front, e.Pos.y - (e.Boss ? 2.24f : 1.58f));
            var d = (pos - e.Pos).magnitude;
            var priority = Guarding && e.Charging ? e.Windup : d;
            if (Guarding)
                foreach (var b in Bolts)
                    if (b.Caster == e && Vector2.Distance(b.Target, pos) < 1)
                        priority = Min(priority, b.Remaining);
            if (priority >= best) continue;
            best = priority;
            Target = e;
        }
        pos.x = Clamp(pos.x, -2.85f, 2.85f);
        pos.y = Min(front, Max(pos.y, Max(0, (Wave - 1) * Spacing - 5)));
        Strafe = Lerp(Strafe, axis.x, dt * 10);
        Advance = Lerp(Advance, (pos.y - Hero.y) / (speed * dt), dt * 10);
        Hero = pos;
        var direction = Target == null ? 0 : (Target.Pos - Hero).normalized.x;
        Aim = Lerp(Aim, direction, dt * 12);
        if ((!input.Strike && !_queuedAttack) || Guarding || Broken > .62f || _swingDelay > 0) return;
        Combo = _chainTime > 0 ? (Combo + 1) % (1 + Rank(Skill.Chain)) : 0;
        _chainTime = 1.1f;
        _swingDelay = SwingTime;
        Attack = .38f;
        Emit("Swing", Hero, Combo);
        if (Target == null || best > Range) return;
        var power = Power * (1 + .24f * Combo);
        if (Hp < MaxHp * .45f) power *= 1 + Rank(Skill.Wrath) * .28f;
        if (_random.NextDouble() < .06f + Rank(Skill.Precision) * .1f) power *= 1.8f;
        Damage(Target, power);
        foreach (var e in Enemies)
            if (e.Alive && e != Target && (e.Pos - Hero).magnitude <= Range)
                Damage(e, power * (.18f + Rank(Skill.Sundering) * .22f));
        _freeze = .043f;
    }

    void Drain(float cost)
    {
        _rest = .55f;
        Stamina = Max(0, Stamina - cost);
        if (Stamina > 0 || !Guarding) return;
        Guarding = _released = false;
        _parry = 0;
        Broken = 1.2f;
        Emit("Break", Hero);
    }

    void Damage(Enemy e, float amount)
    {
        e.Hp = Max(0, e.Hp - amount);
        e.Flash = .19f;
        Emit("Hit", e.Pos, Round(amount));
        if (e.Alive) return;
        e.Windup = 0;
        Bolts.RemoveAll(b => b.Caster == e);
        Kills++;
        Xp += e.Boss ? 135 : e.Elite ? 57 : 35;
        Hp = Min(MaxHp, Hp + Rank(Skill.Siphon) * 3);
        Emit(e.Boss ? "Smash" : "Break", e.Pos);
    }

    void Counter()
    {
        Stamina = Min(Capacity, Stamina + Capacity * .55f);
        Hp = Min(MaxHp, Hp + Rank(Skill.Mercy) * .036f * MaxHp);
        var power = Power * (5.4f + Rank(Skill.Echo) * 1.35f);
        Damage(Nemesis, power);
        Nemesis.Windup = 0;
        Nemesis.Chain = 0;
        Nemesis.Delay = 1.25f;
        foreach (var e in Enemies)
            if (e.Alive && e != Nemesis && Rank(Skill.Sundering) > 0)
                Damage(e, power * .1f * Rank(Skill.Sundering));
        Bolts.Clear();
        Emit("Counter", Nemesis.Pos);
        _freeze = .12f;
    }

    void Impact(Enemy e, float weight)
    {
        if (_grace > 0 || !Combat) return;
        if (Guarding && _parry > 0)
        {
            _resume = Phase;
            Nemesis = e;
            Enter(Phase.Parry);
            Emit("Parry", Hero);
            return;
        }
        if (Guarding)
        {
            Drain(weight * 34 * (1 - .13f * Rank(Skill.Bulwark)));
            Block = .3f;
            Emit("Guard", Hero);
            _grace = .14f;
        }
        else
        {
            var scale = (1 + .105f * (Floor - 1)) * Pow(1.24f, Max(0, Floor - 10));
            var damage = Round(30 * weight * scale * (1 - .065f * Rank(Skill.Bulwark)));
            Hp = Max(0, Hp - damage);
            Hurt = .43f;
            _grace = .52f;
            _freeze = .065f;
            Emit("Hurt", Hero, damage);
            if (Hp <= 0)
            {
                Enter(Phase.Dead);
                Emit("Death", Hero);
            }
        }
    }

    void StepEnemies(float dt)
    {
        for (var i = Bolts.Count - 1; i >= 0; i--)
        {
            var b = Bolts[i];
            b.Remaining -= dt;
            if (b.Remaining > 0) continue;
            Bolts.RemoveAt(i);
            if (Vector2.Distance(b.Target, Hero) <= .99f) Impact(b.Caster, b.Caster.Elite ? 1.16f : .88f);
            if (!Combat) return;
        }
        Enemies.RemoveAll(e => !e.Alive && e.Death > .72f);
        foreach (var e in Enemies)
        {
            e.Flash = Max(0, e.Flash - dt);
            e.Swing = Max(0, e.Swing - dt);
            e.Spawn += dt;
            if (!e.Alive) { e.Death += dt; continue; }
            if (e.Charging)
            {
                e.Windup = Max(0, e.Windup - dt);
                if (!e.Charging) Release(e);
                if (!Combat) return;
                continue;
            }
            e.Delay -= dt;
            if (e.Swing > .18f) continue;
            var diff = Hero - e.Pos;
            var reach = e.Ranged ? 10 : e.Reach;
            var dist = diff.magnitude;
            if (dist > reach - .21f)
            {
                var speed = e.Boss ? 3.25f : e.Elite ? 2.55f : 2.1f;
                e.Pos += diff.normalized * (dt * speed * Min(1.6f, 1 + .036f * Floor));
            }
            if (!e.Boss)
            {
                foreach (var other in Enemies)
                {
                    if (other == e || !other.Alive) continue;
                    var delta = e.Pos - other.Pos;
                    if (delta.magnitude < 1.45f)
                        e.Pos += delta.normalized * ((1.45f - delta.magnitude) * dt * 5);
                }
                e.Pos.x = Clamp(e.Pos.x, -3, 3);
                e.Pos.y = Max(Hero.y + 1.58f, e.Pos.y);
            }
            if (dist > reach || e.Delay > 0 || _nextCue > 0) continue;
            Telegraph(e);
        }
    }

    void Telegraph(Enemy e)
    {
        e.Aim = Hero;
        e.Pattern++;
        var fury = e.Hp < .48f * e.MaxHp;
        if (e.Boss)
        {
            var beat = (e.Pattern + Floor) % 4;
            e.Move = beat == 0 ? Move.Sweep : beat == 1 && Floor >= 2 ? Move.Burst : Move.Crush;
            if (e.Chain == 0 && beat == 2) e.Chain = fury || Floor >= 4 ? 2 : 1;
        }
        else if (e.Ranged) e.Move = Move.Bolt;
        else e.Move = e.Elite && e.Pattern % 3 == 0 ? Move.Sweep : Move.Slash;
        var seconds = e.Move switch
        {
            Move.Crush => e.Chain > 0 ? .79f : 1.03f, Move.Sweep => 1.24f,
            Move.Bolt => .86f, Move.Burst => .91f, _ => e.Elite ? .79f : .97f
        };
        var rate = Max(.51f, 1 - .025f * (Floor - 1));
        e.Duration = e.Windup = seconds * rate * (e.Boss && fury ? .88f : 1);
        _nextCue = .78f * rate;
        Emit("Cue", e.Pos);
    }

    void Release(Enemy e)
    {
        e.Swing = .37f;
        var quick = e.Chain > 0 || e.Elite && e.Pattern % 3 == 1;
        e.Chain = Max(0, e.Chain - 1);
        e.Delay = quick ? .24f : e.Boss ? .86f : e.Ranged ? 2.4f : 1.36f;
        if (e.Ranged || e.Move == Move.Burst)
        {
            Emit("Spell", e.Pos);
            var n = e.Move == Move.Burst || e.Elite && e.Pattern % 2 == 0 ? 1 : 0;
            for (var i = -n; i <= n; i++)
            {
                var end = Hero + Vector2.right * (i * 1.88f);
                var duration = Clamp(Vector2.Distance(e.Pos, end) * .105f, .51f, 1.05f);
                Bolts.Add(new Bolt { Caster = e, Origin = e.Pos, Target = end, Duration = duration, Remaining = duration });
            }
            return;
        }
        var sweep = e.Move == Move.Sweep;
        Emit(e.Boss ? "Smash" : "Swing", e.Pos);
        if (Vector2.Distance(e.Pos, Hero) > e.Reach + (sweep ? 1 : .35f)) return;
        if (!sweep && Abs(Hero.x - e.Aim.x) > (e.Boss ? 1.52f : 1.06f)) return;
        Impact(e, e.Boss ? (sweep ? 1.8f : 1.52f) : e.Elite ? 1.25f : 1);
    }
}

} // namespace Cryptbound
