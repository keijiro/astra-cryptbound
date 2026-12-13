using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

public enum Phase { Title, Descent, Hunt, Arrival, Duel, Parry, Riposte, Reward, Victory, Dead }
public enum Kind { Skeleton, Ghost, Lord, Specter, Guardian }
public enum Move { Slash, Bolt, Crush, Sweep, Burst }
public enum Skill
{
    Stride, Chain, Edge, Bulwark, Focus, Echo, Mercy,
    Reach, Vigor, Siphon, Sundering, Precision, Resolve, Renewal, Wrath
}

public sealed class Enemy
{
    public Kind Kind;
    public Move Move;
    public Vector2 Pos, Aim;
    public float Hp, MaxHp, Delay, Windup, Duration, Swing, Flash, Death, Spawn;
    public int Pattern, Chain, Lane;
    public bool Boss => Kind == Kind.Guardian;
    public bool Ranged => Kind == Kind.Ghost || Kind == Kind.Specter;
    public bool Elite => Kind == Kind.Lord || Kind == Kind.Specter;
    public bool Alive => Hp > 0;
    public bool Charging => Windup > 0;
    public float Progress => Charging ? 1 - Windup / Duration : 0;
    public float Reach => Boss ? 3.45f : 2.3f;
}

public sealed class Bolt
{
    public Enemy Caster;
    public Vector2 Origin, Target;
    public float Remaining, Duration;
    public Vector2 Pos => Vector2.Lerp(Origin, Target, 1 - Remaining / Duration);
}

public readonly struct Controls
{
    public readonly Vector2 Axis;
    public readonly bool Strike, Guard, Press, Accept;
    public readonly int Choice;

    public Controls(Vector2 axis, bool strike, bool guard, bool press, bool accept, int choice)
        => (Axis, Strike, Guard, Press, Accept, Choice) = (axis, strike, guard, press, accept, choice);
}

public sealed partial class Delve
{
    public readonly List<Enemy> Enemies = new();
    public readonly List<Bolt> Bolts = new();
    public readonly int[] Ranks = new int[Enum.GetValues(typeof(Skill)).Length];
    public readonly Skill[] Offers = new Skill[3];
    public Action<string, Vector2, float> Effect;
    public Phase Phase { get; private set; }
    public Vector2 Hero;
    public Enemy Target, Nemesis;
    public int Floor = 1, Level = 1, Kills, Counters, Wave, Xp, Combo;
    public float Clock, Age, Hp = 320, Stamina = 180, Hurt, Block, Attack, Broken, Aim;
    public bool Guarding;
    public const float Reaction = 1.36f;
    public const float Spacing = 18;
    public int Waves => Min(11, 7 + Floor / 2);
    public float End => Spacing * (Waves + 1);
    public float MaxHp => 320 + 12 * (Level - 1) + Rank(Skill.Vigor) * 48;
    public float Capacity => 180 + 32 * Rank(Skill.Resolve);
    public int Cost => 75 + 15 * Level;
    public float Power => (_blessed > 0 ? 1.25f : 1) * (32 + 2.15f * (Level - 1)) * (1 + .14f * Rank(Skill.Edge));
    public float Range => 3 + .36f * Rank(Skill.Reach);
    public bool Combat => Phase == Phase.Hunt || Phase == Phase.Duel;
    public float Window => .205f + .035f * Rank(Skill.Focus);
    public int Rank(Skill skill) => Ranks[(int)skill];
    public string Region => Floor <= 10 ? _regions[Floor - 1] : "The Endless Vault";
    public string Guardian => _guardians[(Floor - 1) % _guardians.Length];

    readonly string[] _regions = { "The Undercroft", "Hall of Embers", "The Ossuary",
        "Sunken Chapel", "Court of Ash", "The Bell Tower", "Vault of Glass",
        "The Hollow Choir", "Throne of Dust", "The Last Seal" };
    readonly string[] _guardians = { "VORR, THE WARDEN", "ASHEN COLOSSUS", "KARN, THE UNDYING",
        "THE HOLLOW SAINT", "SUN DEVOURER" };
    readonly System.Random _random;
    Phase _resume;
    float _blessed, _swingDelay, _grace, _parry, _rest, _nextCue, _chainTime, _freeze;
    bool _released = true, _queuedGuard, _queuedAttack;
    int _lastFormation = -1;

    public Delve(int seed) => _random = new System.Random(seed);

    void Enter(Phase phase) => (Phase, Age) = (phase, 0);

    void Emit(string name, Vector2 pos, float value = 0) => Effect?.Invoke(name, pos, value);

    public void Tick(float dt, Controls input)
    {
        // Keep taps made during hit stop until combat advances again.
        if (_freeze > 0)
        {
            _freeze -= dt;
            if (Combat)
            {
                _queuedGuard |= input.Press;
                _queuedAttack |= input.Strike;
            }
            return;
        }
        Age += dt;
        switch (Phase)
        {
            case Phase.Title:
                if (input.Accept) Enter(Phase.Descent);
                return;
            case Phase.Dead: return;
            case Phase.Descent:
                if (Age >= 1.85f) Enter(Phase.Hunt);
                return;
            case Phase.Arrival:
                if (Age > 2.65f) Enter(Phase.Duel);
                return;
            case Phase.Parry:
                if (input.Accept)
                {
                    Enter(Phase.Riposte);
                    Counters++;
                    Guarding = false;
                    Emit("Swing", Hero);
                }
                else if (Age >= Reaction) Resume();
                return;
            case Phase.Riposte:
                if (Age >= .27f && Age - dt < .27f) Counter();
                if (Age >= 1.08f) Resume();
                return;
            case Phase.Reward:
                if (Age > .28f && input.Choice >= 0) Learn(Offers[input.Choice]);
                return;
            case Phase.Victory:
                if (Age >= 4.65f) Descend();
                return;
        }
        Clock += dt;
        StepHero(dt, input);
        _queuedGuard = _queuedAttack = false;
        if (Phase == Phase.Dead) return;
        StepEnemies(dt);
        if (!Combat) return;
        if (Phase == Phase.Duel && !Enemies.Exists(e => e.Alive))
        {
            Enter(Phase.Victory);
            Guarding = false;
            Bolts.Clear();
            Emit("Gate", Enemies[0].Pos);
            return;
        }
        if (Xp >= Cost)
        {
            Choose();
            return;
        }
        if (Phase == Phase.Hunt && !Enemies.Exists(e => e.Alive) && Hero.y >= Wave * Spacing + 2)
            Spawn();
    }

    void Descend()
    {
        Enemies.Clear();
        Hero = Vector2.zero;
        Wave = 0;
        Floor++;
        Hp = Min(MaxHp, Hp + MaxHp * .32f);
        Stamina = Capacity;
        _nextCue = _swingDelay = _chainTime = _parry = _rest = _grace = 0;
        _released = true;
        Aim = Strafe = Advance = 0;
        Combo = 0;
        Target = Nemesis = null;
        Attack = Hurt = Broken = Block = 0;
        Enter(Phase.Descent);
    }

    void Choose()
    {
        var pool = new List<Skill>();
        for (var i = 0; i < Ranks.Length; i++)
            if (Ranks[i] < 3) pool.Add((Skill)i);
        if (pool.Count < 3)
        {
            // Keep three distinct choices in endless play by offering consumable blessings.
            foreach (var skill in new[] { Skill.Renewal, Skill.Vigor, Skill.Edge })
                if (!pool.Contains(skill)) pool.Add(skill);
        }
        for (var i = 0; i < 3; i++)
        {
            var index = _random.Next(pool.Count);
            Offers[i] = pool[index];
            pool.RemoveAt(index);
        }
        _resume = Phase;
        Enter(Phase.Reward);
        Emit("Rise", Hero);
    }

    void Learn(Skill skill)
    {
        Xp -= Cost;
        Level++;
        var hp = MaxHp;
        var stamina = Capacity;
        if (Rank(skill) < 3) Ranks[(int)skill]++;
        else if (skill == Skill.Renewal) Stamina = Capacity;
        else if (skill == Skill.Vigor) Hp += MaxHp * .3f;
        else _blessed = 18;
        Hp = Min(MaxHp, Hp + MaxHp - hp + .105f * MaxHp);
        Stamina += Capacity - stamina;
        Resume();
    }

    void Resume()
    {
        _grace = .42f;
        _parry = 0;
        Guarding = false;
        Nemesis = null;
        Enter(_resume);
    }

    void Spawn()
    {
        Wave++;
        var z = Wave * Spacing;
        if (Wave > Waves)
        {
            Enemies.Clear();
            Add(Kind.Guardian, 0, z - 3);
            Enter(Phase.Arrival);
            Emit("Roar", Enemies[0].Pos);
            return;
        }
        // Each formation is mirrored independently. Casters occupy the back row.
        var mirror = _random.Next(2) * 2 - 1;
        var count = Min(4, 1 + (Floor + Wave) / 4);
        if (Floor == 1 && Wave == 2) { Add(Kind.Ghost, 1, z - 4); return; }
        var options = Min(6, Floor + 1);
        var formation = _random.Next(options);
        if (formation == _lastFormation) formation = (formation + 1) % options;
        _lastFormation = formation;
        for (var i = 0; i < count; i++)
        {
            var ranged = i > 0 && (formation switch
            {
                0 => false, 1 => i == count - 1, 2 => i == 1,
                3 => i % 2 == 1, 4 => i == 2, _ => i > 1
            });
            var elite = Floor >= 2 && (i == 0 && Wave == Waves ||
                        _random.NextDouble() < Min(.65f, (Floor - 1) * .067f));
            var kind = ranged ? (elite ? Kind.Specter : Kind.Ghost)
                              : (elite ? Kind.Lord : Kind.Skeleton);
            var lane = (count == 1 ? 0 : i switch { 0 => -1, 1 => 1, 2 => 0, _ => -1 }) * mirror;
            Add(kind, lane, z - 5 + i * 1.45f);
        }
    }

    float DepthScale => Pow(1.156f, Min(Floor - 1, 9)) * Pow(1.24f, Max(0, Floor - 10));

    void Add(Kind kind, int lane, float z)
    {
        var e = new Enemy { Kind = kind, Pos = new(lane * 1.88f, z), Lane = lane };
        var hp = kind switch
        {
            Kind.Ghost => 86, Kind.Skeleton => 115, Kind.Lord => 190,
            Kind.Specter => 136, _ => 810 + Floor * 55
        };
        e.MaxHp = e.Hp = hp * DepthScale;
        e.Delay = .55f + .3f * Enemies.Count;
        Enemies.Add(e);
    }
}

} // namespace Cryptbound
