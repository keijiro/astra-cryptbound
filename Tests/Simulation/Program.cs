using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static System.MathF;

namespace Cryptbound.Tests {

// A deterministic, imperfect player. Timings include the actual cinematics
// and a configurable reading allowance for each choice. No stats are injected.
sealed class Simulation
{
    readonly Gift[] _priority =
    {
        Gift.Flurry, Gift.Might, Gift.Wrath, Gift.Arc, Gift.Thirst, Gift.Pyre, Gift.Vigor,
        Gift.Focus, Gift.Dawn, Gift.Stride, Gift.Reaper, Gift.Renewal, Gift.Time,
        Gift.Crystal, Gift.Bastion, Gift.Grace
    };
    readonly Random _random;
    readonly Run _run;
    readonly float _accuracy;
    readonly int _fps;
    readonly bool _hold;
    readonly HashSet<Technique> _attacks = new();
    float _reaction, _guard, _selectionTime;
    bool _spending;
    int _shrines, _clears;

    public float Campaign { get; private set; }
    public int Depth => _run.Floor;
    public int Kills => _run.Kills;
    public int Level => _run.Level;
    public int Counters => _run.Counters;
    public int Elapsed => (int)(_run.Elapsed + _selectionTime);
    public IEnumerable<Technique> Attacks => _attacks;

    public Simulation(int seed, float accuracy, int fps, bool hold)
    {
        _random = new Random(67 * seed);
        _run = new Run(seed);
        _run.Event += Event;
        _accuracy = accuracy;
        _fps = fps;
        _hold = hold;
    }

    void Event(Cue cue)
    {
        if (cue.What == Signal.Windup) _attacks.Add(cue.Who.Art);
        if (cue.What == Signal.Siphon) _shrines++;
        if (cue.What == Signal.Clear) _clears++;
        if (cue.What == Signal.Next)
        {
            if (_clears != _run.Floor - 1 || _shrines != _clears)
                throw new Exception("Skipped a gate or shrine");
            if (_run.Floor == Run.LastCircle + 1)
                Campaign = _run.Elapsed + _selectionTime;
        }
    }

    void Pick()
    {
        var r = _run;
        var choices = r.Choices.Take(r.ChoiceCount).ToArray();
        if (choices.Length is < 1 or > 3 || choices.Distinct().Count() != choices.Length ||
            choices.Any(g => r.Rank(g) >= r.Talents[(int)g].MaxRank))
            throw new Exception("Invalid choice set");
        _selectionTime += 5;
        var pick = choices.OrderBy(g => Array.IndexOf(_priority, g)).First();
        r.Learn(Array.IndexOf(choices,pick));
    }

    Controls Decide(float dt)
    {
        var r = _run;
        var keys = new Controls { Move = Vector2.UnitY, Attack = _hold };
        if (r.Target is { Alive: true } foe)
        {
            var d = foe.Pos-r.Hero;
            if (Abs(d.X) > .52f) keys.Move.X = Sign(d.X);
            if (d.Y < (foe.Boss ? 2.86f : 1.66f)) keys.Move.Y = 0;
            if (d.Length() < (foe.Boss ? 4 : 3.41f)) keys.Attack = true;
        }
        if (r.Shrine > 0 && r.Shrine-r.Hero.Y < 7)
        {
            var side = r.Health < .83f*r.MaxHealth ? -1 : 1;
            if (r.Hero.X*side < .58f) keys.Move.X = side;
        }
        if (r.Phase == Phase.Parry)
        {
            if (r.Clock > .52f) keys.AttackDown = true;
            keys.Attack = false;
        }
        if (!r.Fighting) return keys;
        _guard -= dt;
        if (r.NextThreat(out _, out var due, out _) && due < .36f)
        {
            if (!_spending)
            {
                _spending = true;
                _reaction = _random.NextDouble() < _accuracy ?
                    .096f+(float)_random.NextDouble()*.117f : 0;
            }
            if (_guard <= 0 && due <= _reaction)
            {
                _guard = .22f;
                keys.GuardDown = true;
            }
        }
        else _spending = false;
        keys.Guard = _guard > 0;
        return keys;
    }

    public void Play()
    {
        var r = _run;
        var dt = 1f / _fps;
        int frames = 0;
        while (r.Phase != Phase.End && r.Floor <= 18 && frames++ < 4200*_fps)
        {
            if (r.Phase == Phase.Reward) { Pick(); continue; }
            r.Tick(dt, Decide(dt));
            if (!float.IsFinite(r.Hero.X+r.Hero.Y) || Abs(r.Hero.X) > Run.HallWidth+.001f ||
                r.Health < 0 || r.Health > r.MaxHealth || r.Energy < 0 || r.Energy > r.MaxEnergy ||
                r.Foes.Count > 7 || r.Bolts.Count > 50 || r.Counters > r.Parries)
                throw new Exception($"Invalid state on B{r.Floor}, wave {r.Wave}");
        }
        if (r.Phase != Phase.End && r.Floor <= 18) throw new Exception("Stalled run");
    }
}

static class Program
{
    static void Main(string[] args)
    {
        Specifications.Verify();
        Console.WriteLine("Guard, parry, counter, projectiles, movement, death and skill checks passed.");
        int count = args.Length == 0 ? 10 : int.Parse(args[0]);
        var coverage = new HashSet<Technique>();
        foreach (var hold in new[] { true, false })
        foreach (var accuracy in new[] { 0f, .45f, .7f, .88f })
        {
            var samples = new List<Simulation>();
            for (var i = 0; i < count; i++)
            {
                var run = new Simulation(i,accuracy,i % 3 == 0 ? 30 : 60,hold);
                run.Play();
                samples.Add(run);
                coverage.UnionWith(run.Attacks);
            }
            var clears = samples.Where(s => s.Campaign > 0).ToArray();
            var seconds = clears.Length > 0 ? clears.Average(s => s.Campaign) : 0;
            Console.WriteLine($"{(hold ? "Held" : "Close")} X | {accuracy:P0} attempts | " +
                $"B8 cleared {clears.Length}/{count} | mean to Abyss {seconds/60:F2} min | " +
                $"mean depth {samples.Average(s => s.Depth):F1} | max B{samples.Max(s => s.Depth)}");
            if (accuracy > .8f && clears.Length == 0) throw new Exception("No campaign completed");
        }
        if (!Enum.GetValues<Technique>().All(coverage.Contains)) throw new Exception("Missing attack coverage");
        Console.WriteLine("All attack patterns encountered.");
    }
}

} // namespace Cryptbound.Tests
