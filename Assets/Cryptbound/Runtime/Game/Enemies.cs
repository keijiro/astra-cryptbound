using System.Numerics;
using static System.MathF;

namespace Cryptbound {

public sealed partial class Run
{
    void EnemyStep(Foe e, float dt)
    {
        switch (e.State)
        {
            case ActionState.Seek:
                Approach(e, dt);
                break;
            case ActionState.Prepare:
                if (e.Art is not (Technique.Quake or Technique.Pincer or Technique.Rift) &&
                    e.Progress < (e.Boss ? .41f : .55f))
                    e.Aim = Hero;
                if (e.Progress < 1) return;
                e.Act(ActionState.Release, e.Caster ? .44f : .32f);
                if (e.Caster) Cast(e);
                else Impact(e);
                break;
            case ActionState.Release:
                if (e.Progress < 1) return;
                if (e.Chain > 0)
                {
                    e.Chain--;
                    WindUp(e, true);
                    return;
                }
                var wait = e.Champion ? .76f : e.Caster ? 1.74f : e.Boss ? (e.Furious ? .54f : .94f) : 1.15f;
                e.Act(ActionState.Recover, wait / Pace);
                break;
            case ActionState.Recover:
            case ActionState.Dazed:
                if (e.Progress >= 1) e.Act(ActionState.Seek, 0);
                break;
        }
    }

    void Approach(Foe e, float dt)
    {
        e.Delay -= dt;
        var offset = Hero - e.Pos;
        var d = offset.Length();
        var reach = e.Caster ? 9.2f : e.Boss && Sequence(e) == Technique.Rush ? 7.5f : e.Reach;
        if (d > reach)
        {
            var speed = e.Caster ? 1.9f : e.Boss ? 2.5f : e.Elite ? 2.15f : 1.56f;
            e.Pos += offset / d * Min(d - reach + .04f, dt * speed * Pace * e.SpeedFactor);
        }
        else if (e.Delay <= 0 && _attackGate <= 0)
        {
            WindUp(e, false);
        }
        else if (e.Caster)
        {
            e.Pos.X += (e.Lane - e.Pos.X) * dt;
        }
    }

    // Each guardian has a distinct five-beat attack order. Counters cancel
    // follow-ups, but never repeat the same opening attack indefinitely.
    Technique Sequence(Foe e)
    {
        const Technique c = Technique.Crush, s = Technique.Sweep, q = Technique.Quake;
        const Technique r = Technique.Rush, p = Technique.Pincer, f = Technique.Rift;
        var index = (e.Pattern + (e.Furious ? 2 : 0)) % 5;
        Technique Pick(Technique a, Technique b, Technique third, Technique d, Technique last)
          => index switch { 0 => a, 1 => b, 2 => third, 3 => d, _ => last };
        return Floor switch
        {
            1 => Pick(c, s, c, q, s),
            2 => Pick(r, c, s, q, r),
            3 => Pick(p, q, c, r, s),
            4 => Pick(f, s, q, c, f),
            5 => Pick(r, p, f, s, q),
            6 => Pick(q, f, s, r, p),
            7 => Pick(s, p, r, c, f),
            8 => Pick(f, r, q, p, c),
            _ => Pick(c, s, q, r, p) switch
            {
                _ when (e.Pattern + Floor) % 3 == 0 => f,
                var a => a
            }
        };
    }

    public static Vector2 PincerPoint(Foe e, int side)
      => new(1.98f * side, e.Aim.Y);

    void WindUp(Foe e, bool follow)
    {
        e.Step++;
        e.Mirrored = e.Step % 2 == 0;
        e.Aim = Hero;
        e.Origin = e.Pos;
        var duration = .97f;
        if (e.Caster)
        {
            e.Art = e.Elite ? Technique.Volley : Technique.Magic;
            duration = e.Elite ? 1.12f : 1.28f;
        }
        else if (e.Boss)
        {
            e.Art = follow ? (e.Chain == 0 && e.Furious && Floor >= 3 ? Technique.Sweep : Technique.Crush)
                           : Sequence(e);
            duration = e.Art switch
            {
                Technique.Quake => 1.45f,
                Technique.Sweep => 1.18f,
                Technique.Rush => 1.28f,
                Technique.Pincer => 1.43f,
                Technique.Rift => 1.32f,
                _ => 1.07f
            };
            if (!follow)
            {
                e.Pattern++;
                if (e.Art is Technique.Crush or Technique.Rush)
                    e.Chain = e.Furious && Floor > 2 ? 2 : 1;
                else if (e.Furious && Floor >= 3 || Floor >= 6 && e.Art == Technique.Pincer)
                    e.Chain = 1;
            }
            else duration = .68f;
            if (e.Furious) duration *= .89f;
        }
        else
        {
            e.Art = e.Mirrored ? Technique.Cut : Technique.Slash;
            if (!follow)
                e.Chain = (e.Champion ? 2 : e.Elite ? 1 : 0) + (e.Mark == Mark.Echoing ? 1 : 0);
            if (e.Elite) duration = follow ? .63f : .85f;
            else if (e.Mirrored) duration = 1.16f;
        }
        e.Act(ActionState.Prepare, Max(.35f, duration / (Pace * e.SpeedFactor)));
        // Stagger the front rank, leaving room to parry separate blows.
        _attackGate = e.Caster ? .58f : e.Duration + .07f;
        Emit(Signal.Windup, e);
    }

    // The HUD and shield use the same earliest contact, including spells.
    public bool NextThreat(out Foe source, out float due, out float interval)
    {
        source = null;
        due = float.PositiveInfinity;
        interval = 1;
        foreach (var e in Foes)
        {
            if (!e.Alive || e.State != ActionState.Prepare || e.Caster ||
                e.Remaining >= due || !Threatens(e)) continue;
            source = e;
            interval = e.Duration;
            due = e.Remaining;
        }
        foreach (var b in Bolts)
        {
            var t = b.TimeTo(Hero);
            if (t >= due || t > 1) continue;
            source = b.Source;
            due = t;
            interval = 1;
        }
        return source != null;
    }

    public bool Threatens(Foe e)
    {
        var d = Vector2.Distance(Hero, e.Pos);
        return e.Art switch
        {
            Technique.Sweep => d <= 4.6f,
            Technique.Quake => Vector2.Distance(Hero, e.Aim) < 2.12f,
            Technique.Pincer => Vector2.Distance(Hero, PincerPoint(e, Hero.X < 0 ? -1 : 1)) <= 1.46f,
            Technique.Rift => Abs(Hero.X - e.Aim.X) < 1.29f && e.Origin.Y - Hero.Y < 9,
            Technique.Rush => Abs(Hero.X - e.Aim.X) < 1.38f && Hero.Y >= e.Aim.Y - 1.52f,
            Technique.Crush => d <= 4.45f && Vector2.Distance(Hero,e.Aim) <= 1.68f,
            _ => d < e.Reach + .65f && Vector2.Distance(Hero,e.Aim) <= 1.48f
        };
    }

    void Impact(Foe e)
    {
        if (e.Art == Technique.Rush)
        {
            e.Pos.X = Clamp(e.Aim.X, -2.43f, 2.43f);
            e.Pos.Y = Max(Hero.Y + 2.22f, Min(e.Origin.Y, e.Aim.Y + 2.38f));
        }
        Emit(Signal.Launch, e);
        if (!Threatens(e)) { Emit(Signal.Evade, e); return; }
        var amount = e.Art switch
        {
            Technique.Pincer => 84,
            Technique.Rift => 76,
            Technique.Rush => 70,
            Technique.Quake => 82,
            _ => e.Boss ? 58 : e.Elite ? 45 : 34
        };
        Incoming(e, amount);
    }

    void Cast(Foe e)
    {
        Emit(Signal.Launch, e);
        var origin = e.Pos + new Vector2(e.Mirrored ? .35f : -.35f, -.35f);
        var target = Hero - origin;
        var speed = (e.Elite ? 8.5f : 7.6f) * Pace;
        var aim = Atan2(target.X, -target.Y);
        void Fire(float angle, float delay)
        {
            var dir = new Vector2(Sin(angle), -Cos(angle));
            Bolts.Add(new Bolt { Pos = origin, Velocity = dir * speed, Delay = delay,
                                 Source = e, Echo = delay > 0 });
        }
        Fire(aim, 0);
        if (e.Mark == Mark.Echoing) Fire(aim, .92f);
        if (e.Champion)
        {
            Fire(aim-.54f, .31f);
            Fire(aim+.54f, .31f);
        }
        if (e.Elite)
        {
            Fire(aim - .28f, .16f);
            Fire(aim + .28f, .16f);
            if (Floor >= 4) Fire(aim, .59f);
        }
    }

    void Projectiles(float dt)
    {
        for (var i = Bolts.Count - 1; i >= 0; --i)
        {
            var b = Bolts[i];
            if (!b.Alive || !b.Source.Alive || b.Pos.Y < Hero.Y - 2 || b.Age > 4 || Abs(b.Pos.X) > 3.8f)
            {
                b.Alive = false;
                Bolts.RemoveAt(i);
                continue;
            }
            b.Delay -= dt;
            if (b.Delay > 0) continue;
            b.Age += dt;
            b.Pos += b.Velocity * dt;
            if (Vector2.DistanceSquared(b.Pos, Hero) > Bolt.RadiusSquared) continue;
            b.Alive = false;
            Incoming(b.Source, b.Source.Elite ? 39 : 29);
            if (!Fighting) return;
        }
    }

    void Separate()
    {
        for (var i = 0; i < Foes.Count; i++)
        {
            var a = Foes[i];
            if (!a.Alive) continue;
            for (var j = i + 1; j < Foes.Count; j++)
            {
                var b = Foes[j];
                if (!b.Alive) continue;
                var delta = b.Pos - a.Pos;
                var d = delta.Length();
                if (d > 1.44f) continue;
                var push = (d < .001f ? Vector2.UnitX : delta / d) * (.5f * (1.44f - d));
                a.Pos -= push;
                b.Pos += push;
            }
            a.Pos.X = Clamp(a.Pos.X, -2.86f, 2.86f);
            a.Pos.Y = Clamp(a.Pos.Y, Hero.Y + (a.Boss ? 2.06f : 1.15f), Gate - 1.3f);
        }
    }
}

} // namespace Cryptbound
