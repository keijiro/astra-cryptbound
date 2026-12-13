using System;
using System.Numerics;
using static System.MathF;

namespace Cryptbound.Tests {

// Exercise the same public simulation API that the player uses. No Unity
// scene, graphics, device emulation or external test packages are required.
static class Specifications
{
    static void Check(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    static void Until(Run run, Func<bool> done, Controls keys = default, int frames = 480, int fps = 60)
    {
        for (var i = 0; i < frames && !done(); i++)
        {
            run.Tick(1f / fps, keys);
            keys.AttackDown = keys.GuardDown = false;
        }
        Check(done(), $"Timed out on B{run.Floor} during {run.Phase} at {run.Elapsed:F2}");
    }

    static Run Opening(int fps, int oath = 0)
    {
        var r = new Run(8, oath);
        Until(r, () => r.NextThreat(out _, out var t, out _) && t < .15f, frames: fps*8, fps: fps);
        return r;
    }

    static void Guard()
    {
        var r = new Run(9);
        var guard = new Controls { GuardDown = true, Guard = true };
        Until(r, () => r.NextThreat(out _, out _, out _));
        Until(r, () => r.Exhausted, guard);
        Check(r.Health == r.MaxHealth && r.Energy == 0 && !r.Guarding, "Early block or exhaustion");
        Until(r, () => r.Health < r.MaxHealth, guard);
        Check(!r.Guarding && r.Exhausted, "Holding guard must not rearm");
        Until(r, () => !r.Exhausted);
        Check(r.Energy >= .27f*r.MaxEnergy, "Guard recovery threshold");

        r = Opening(60);
        Until(r, () => r.Phase == Phase.Parry, guard);
        Until(r, () => r.Fighting, new Controls { Attack = true });
        Check(r.Parries == 1 && r.Counters == 0 && r.Health == r.MaxHealth,
              "A held key spent the counter without a new attack press");
    }

    static void Counter(int fps)
    {
        var r = Opening(fps);
        Until(r, () => r.Phase == Phase.Parry, new Controls { GuardDown = true }, fps: fps);
        var energy = r.Energy;
        Check(energy < r.MaxEnergy && r.Health == r.MaxHealth, "Perfect guard cost");
        Until(r, () => r.Phase == Phase.Riposte, new Controls { AttackDown = true }, fps: fps);
        Until(r, () => r.Fighting, fps: fps);
        Check(r.Counters == 1 && r.Energy > energy && r.Kills == 1, "Single counter impact and refund");
        Check(r.Experience > 0 && r.Score > 0 && r.Combo == 1, "Credited a defeated enemy once");
    }

    static void Spells()
    {
        var source = new Foe { Life = 100, Kind = Species.Wisp };
        var b = new Bolt { Source = source, Pos = new(0, 5), Velocity = new(0,-5), Delay = .5f };
        Check(Abs(b.TimeTo(Vector2.Zero) - (1.5f-Sqrt(Bolt.RadiusSquared)/5)) < .001f,
              "Spell contact includes the collision radius and cast delay");
        Check(float.IsInfinity(b.TimeTo(Vector2.UnitX)), "A missing shot should not warn");
        var r = new Run(2);
        Until(r, () => r.Wave > 0);
        r.Foes.Add(source);
        source.Pos = new(2, 7);
        source.Delay = 10;
        r.Bolts.Add(b);
        Until(r, () => r.NextThreat(out var f, out var due, out _) && f == source && due < .18f);
        Until(r, () => r.Phase == Phase.Parry, new Controls { GuardDown = true });
        Check(r.Duelist == source, "Auto-guard targeted the wrong enemy");
        Until(r, () => r.Phase == Phase.Riposte, new Controls { AttackDown = true });
        Until(r, () => r.Fighting);
        Check(!source.Alive && r.Hero.Y < r.Foes[0].Pos.Y, "Returning magic crossed the front line");
    }

    static void Movement()
    {
        var idle = new Run(1);
        Until(idle, () => idle.Wave > 0);
        var side = new Controls { Move = Vector2.UnitX };
        Until(idle, () => idle.Hero.X >= Run.HallWidth, side);
        side.Move = -Vector2.UnitX;
        Until(idle, () => idle.Hero.X <= -Run.HallWidth, side);
        var forward = new Controls { Move = Vector2.UnitY };
        Until(idle, () => idle.Hero.Y > 1, forward);
        Until(idle, () => idle.Hero.Y <= .001f, new Controls { Move = -Vector2.UnitY });
        Check(idle.Foes.All(e => e.Pos.Y > idle.Hero.Y), "Front line crossed the player");
    }

    static void Patterns()
    {
        var r = new Run(67);
        var e = new Foe { Kind = Species.Warden, Life = 1000, Aim = Vector2.Zero,
                          Origin = new(0, 4), Pos = new(0, 4) };
        foreach (var art in new[] { Technique.Crush, Technique.Rush, Technique.Rift,
                                    Technique.Quake, Technique.Sweep, Technique.Pincer })
        {
            e.Art = art;
            Check(r.Threatens(e) == (art != Technique.Pincer), $"Danger at center during {art}");
        }
        Until(r, () => r.Wave > 0);
        Until(r, () => r.Hero.X > 2.34f, new Controls { Move = Vector2.UnitX });
        Check(r.Threatens(e), "Pincer missed an outside lane");
        foreach (var art in new[] { Technique.Crush, Technique.Rush, Technique.Rift,
                                    Technique.Quake, Technique.Sweep })
        {
            e.Art = art;
            Check(!r.Threatens(e), $"Could not sidestep {art}");
        }
    }

    static void Gifts()
    {
        // Hold the first opponent still so every stroke can land on it.
        var r = new Run(13);
        Until(r, () => r.Wave == 1);
        var target = r.Foes[0];
        target.Pos = new(0, 2);
        target.Delay = 20;
        target.Life = target.Maximum = 4000;
        r.Ranks[(int)Gift.Flurry] = 2;
        r.Ranks[(int)Gift.Pyre] = 1;
        var strokes = new List<int>();
        var blasts = 0;
        r.Event += c =>
        {
            if (c.What == Signal.Swing) strokes.Add(c.Value);
            if (c.What == Signal.Blast) blasts++;
        };
        Until(r, () => blasts > 0, new Controls { Attack = true });
        Check(strokes.SequenceEqual(new[] { 0, 1, 2, 0 }) && r.Combo == 4 && !r.Empowered,
              "Twin Fangs sequence or Wildfire charge");

        // Reach the last available rank and then level with every gift full.
        r = new Run(4);
        for (var i = 0; i < r.Ranks.Length; ++i) r.Ranks[i] = r.Talents[i].MaxRank;
        r.Ranks[(int)Gift.Might]--;
        var advance = new Controls { Move = Vector2.UnitY, Attack = true };
        Until(r, () => r.Phase == Phase.Reward, advance, 1500);
        Check(r.ChoiceCount == 1 && r.Choices[0] == Gift.Might, "Last eligible gift");
        r.Learn(1);
        Check(r.Phase == Phase.Reward, "Invalid gift index applied");
        r.Learn(0);
        var level = r.Level;
        Until(r, () => r.Level > level, advance, 1500);
        Check(r.ChoiceCount == 0 && r.Fighting, "Rank cap left a blank choice on screen");

        var fresh = new Run(4);
        Check(fresh.Level == 1 && fresh.Ranks.Sum() == 0 && fresh.Score == 0 &&
              fresh.Health == 320 && fresh.Energy == 180, "A new run inherited temporary bonuses");
    }

    static void ChainLightning()
    {
        var r = Opening(60);
        var secondary = new Foe { Kind = Species.Lord, Pos = new(1, 6), Delay = 15,
                                  Life = 500, Maximum = 500, Armor = 200, Mark = Mark.Bulwark };
        r.Foes.Add(secondary);
        r.Ranks[(int)Gift.Arc] = 2;
        r.Ranks[(int)Gift.Wrath] = 1;
        Until(r, () => r.Phase == Phase.Parry, new Controls { GuardDown = true });
        Until(r, () => r.Phase == Phase.Riposte, new Controls { AttackDown = true });
        Until(r, () => r.Fighting);
        var expected = Round(r.Strength * 5.6f * 1.3f * .5f);
        Check(secondary.Armor == 0 && secondary.Life == secondary.Maximum-expected,
              "A counter should shatter a ward and arc only once");
    }

    static void Progress()
    {
        var r = new Run(3, 1+(int)Gift.Stride);
        Check(r.Speed > new Run(3).Speed, "Starting oath did not apply");
        Until(r, () => r.Wave > 0);
        var press = new Controls { Move = Vector2.UnitY, Attack = true };
        Until(r, () => r.Phase == Phase.Reward, press, 1800);
        var level = r.Level;
        Check(level > 1 && r.MaxHealth > 320 && r.Strength > 37 && r.MaxEnergy > 180, "Base stats");
        var elapsed = r.Elapsed;
        for (var i = 0; i < 30; i++) r.Tick(.1f, press);
        Check(elapsed == r.Elapsed, "Level choice must pause combat");
        var choice = r.Choices[1];
        var rank = r.Rank(choice);
        r.Learn(-1);
        Check(r.Phase == Phase.Reward, "Invalid skill index");
        r.Learn(1);
        Check(r.Rank(choice) == rank + 1 && r.Fighting, "Learn and resume");

        var dawn = Opening(60, 1+(int)Gift.Dawn);
        Until(dawn, () => !dawn.HasDawn, frames: 4800);
        Check(dawn.Health > 0 && dawn.Fighting, "Second Dawn did not prevent death");
        Until(dawn, () => dawn.Phase == Phase.End && dawn.Clock > .65f, frames: 4800);
        Check(dawn.Health == 0, "Death and result fade");
    }

    public static void Verify()
    {
        Guard();
        foreach (var fps in new[] { 15, 24, 30, 60, 90, 120, 144 }) Counter(fps);
        Spells();
        Movement();
        Patterns();
        Gifts();
        ChainLightning();
        Progress();
    }
}

} // namespace Cryptbound.Tests
