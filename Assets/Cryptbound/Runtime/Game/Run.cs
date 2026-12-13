using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;

namespace Cryptbound {

// Independent of the presentation clock. Only Advance, Guard and Strike are
// needed in combat. Cinematic holds and rewards suspend the encounter clock.
public enum Phase
{
    Enter, Fight, Reveal, Parry, Riposte, Reward, Shatter, Clear, Descend, Death, End
}

public enum Species { Knight, Bones, Wisp, Lord, Revenant, Warden }
public enum ActionState { Seek, Prepare, Release, Recover, Dazed, Dead }
public enum Technique { Slash, Cut, Magic, Crush, Sweep, Quake, Volley, Rush, Pincer, Rift }
public enum Mark { None, Swift, Bulwark, Ravenous, Echoing }
public enum Signal
{
    Spawn, Windup, Swing, Launch, Hit, Critical, Evade, Hurt, Block, Break,
    Perfect, Retaliate, Blast, Kill, Appear, Enrage, Destroy, Clear, Gate,
    Next, Level, Learn, Heal, Fall, Denied, Miss, Siphon
}

public struct Controls
{
    public Vector2 Move;
    public bool Attack, AttackDown, Guard, GuardDown;
}

public sealed class Foe
{
    public Species Kind;
    public Vector2 Pos, Aim, Origin;
    public ActionState State;
    public Technique Art;
    public Mark Mark;
    public float Life, Maximum, Time, Duration, Delay, Flinch, Flash, Lane;
    public int Serial, Step, Chain, Pattern;
    public float Armor;
    public float SpeedFactor => (Mark == Mark.Swift ? 1.21f : 1) * (Champion ? 1.12f : 1);
    public bool Furious, Mirrored, Champion;
    public bool Boss => Kind == Species.Warden;
    public bool Caster => Kind == Species.Wisp || Kind == Species.Revenant;
    public bool Elite => Kind == Species.Lord || Kind == Species.Revenant;
    public bool Alive => Life > 0;
    public float Reach => Boss ? 3.65f : Elite ? 2.45f : 2.15f;
    public float Progress => Duration <= 0 ? 0 : Min(1, Time / Duration);
    public float Remaining => Max(0, Duration - Time);

    public void Act(ActionState state, float duration)
    {
        State = state;
        Time = 0;
        Duration = duration;
    }
}

public sealed class Bolt
{
    public Foe Source;
    public Vector2 Pos, Velocity;
    public float Age, Delay;
    public bool Echo;
    public bool Alive = true;
    public const float RadiusSquared = .55f;

    public float TimeTo(Vector2 hero)
    {
        if (!Alive || !Source.Alive) return float.PositiveInfinity;
        var d = hero - Pos;
        var speed = Velocity.Length();
        var length = Vector2.Dot(d,Velocity) / speed;
        var offset = RadiusSquared - d.LengthSquared() + length * length;
        if (offset < 0 || length < 0) return float.PositiveInfinity;
        return Max(0, (length - Sqrt(offset)) / speed + Max(0, Delay));
    }
}

public readonly struct Cue
{
    public readonly Signal What;
    public readonly Foe Who;
    public readonly Vector2 Where;
    public readonly int Value;

    public Cue(Signal what, Foe who, Vector2 where, int value)
      => (What, Who, Where, Value) = (what, who, where, value);
}

public sealed partial class Run
{
    public const float ParryLength = 1.55f;
    public const float CounterLength = 1.02f;
    public const float CounterHit = .42f;
    public const float HallWidth = 2.61f;
    public const int LastCircle = 8;
    public const float SealRange = 12;
    public readonly List<Foe> Foes = new();
    public readonly List<Bolt> Bolts = new();
    public readonly Random Dice;
    public event Action<Cue> Event;

    public Phase Phase { get; private set; }
    public float Clock { get; private set; }
    public float Elapsed { get; private set; }
    public float WorldTime { get; private set; }
    public int Floor { get; private set; } = 1;
    public int Wave { get; private set; }
    public int Waves => _groups.Count;
    public int Kills { get; private set; }
    public int Parries { get; private set; }
    public int Counters { get; private set; }
    public int Score { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public float ChainTime { get; private set; }
    public Vector2 Hero { get; private set; }
    public Vector2 Velocity { get; private set; }
    public Foe Target { get; private set; }
    public Foe Duelist { get; private set; }
    public Foe Guardian { get; private set; }
    public Vector2 CounterOrigin { get; private set; }
    public float Gate => Trigger(Waves + 1) + SealRange;
    public float Distance => Max(0, Gate - Hero.Y);
    public float LastStep { get; private set; }
    public bool Endless => Floor > LastCircle;
    public bool Fighting => Phase == Phase.Fight;
    public bool IsCounter => Phase == Phase.Parry || Phase == Phase.Riposte;
    public int Cleared => Floor - 1 + (Guardian != null && !Guardian.Alive ? 1 : 0);
    public int WaveKills { get; private set; }
    public int Blessing { get; private set; }
    public float Shrine { get; private set; } = -1;

    float _frontier;
    int _serial;
    bool _waveActive, _pendingReward;
    float _hitStop, _attackGate;
    readonly List<Species[]> _groups = new();

    public Run(int seed, int oath = 0)
    {
        Dice = new Random(seed);
        if (oath > 0) Ranks[oath - 1] = 1;
        Health = MaxHealth;
        Energy = MaxEnergy;
        NextFloor();
    }

    void Emit(Signal what, Foe who = null, int value = 0)
      => Event?.Invoke(new Cue(what, who, who?.Pos ?? Hero, value));

    void Go(Phase phase)
    {
        Phase = phase;
        Clock = 0;
    }

    void NextFloor()
    {
        Foes.Clear();
        Bolts.Clear();
        Target = Duelist = Guardian = null;
        Hero = Velocity = Vector2.Zero;
        _frontier = 0;
        Wave = WaveKills = Blessing = Combo = 0;
        ChainTime = 0;
        _waveActive = _pendingReward = false;
        _attackGate = _hitStop = 0;
        Shrine = -1;
        ResetMotion();
        BuildFloor();
        Go(Phase.Enter);
        Emit(Signal.Next);
    }

    public void Tick(float dt, Controls keys)
    {
        // Subdivide long frames so that a projectile cannot skip a guard
        // and a single key edge can never be spent twice.
        for (var left = Min(.15f, dt); left > .000001f;)
        {
            var step = Min(left, 1f / 90);
            Step(step, keys);
            keys.GuardDown = keys.AttackDown = false;
            left -= step;
        }
    }

    void Step(float dt, Controls keys)
    {
        LastStep = 0;
        if (Phase == Phase.End) { Clock = Min(Clock + dt, 3); return; }
        if (Phase == Phase.Reward) return;
        if (Phase != Phase.Death) Elapsed += dt;
        if (_hitStop > 0 && Fighting)
        {
            _hitStop -= dt;
            if (keys.GuardDown) _guardBuffer = .12f;
            if (keys.AttackDown) _attackBuffer = .15f;
            return;
        }
        Clock += dt;
        switch (Phase)
        {
            case Phase.Enter:
                if (Clock > 1.68f || Clock > .55f && (keys.AttackDown || keys.Move.Y > 0))
                    Go(Phase.Fight);
                return;
            case Phase.Reveal:
                if (Clock > 3.05f)
                {
                    Go(Phase.Fight);
                    Guardian.Delay = .3f;
                }
                return;
            case Phase.Parry:
                if (keys.AttackDown)
                {
                    Go(Phase.Riposte);
                    Emit(Signal.Retaliate, Duelist);
                }
                else if (Clock >= ParryLength)
                {
                    _invulnerable = .38f;
                    Go(Phase.Fight);
                    Emit(Signal.Miss);
                }
                return;
            case Phase.Riposte:
                foreach (var e in Foes)
                {
                    e.Flash = Max(0, e.Flash - dt);
                    e.Flinch = Max(0, e.Flinch - dt);
                    if (!e.Alive && !e.Boss) e.Time += dt;
                }
                DoCounter();
                return;
            case Phase.Shatter:
                Guardian.Flash = Max(0, Guardian.Flash - dt);
                if (Clock >= 2.18f)
                {
                    Go(Phase.Clear);
                    Heal(MaxHealth * .27f + Rank(Gift.Renewal) * 60);
                    Energy = MaxEnergy;
                    Emit(Signal.Clear);
                }
                return;
            case Phase.Clear:
                if (Clock >= 3 || Clock > 1 && keys.AttackDown)
                {
                    Go(Phase.Descend);
                    Emit(Signal.Gate);
                }
                return;
            case Phase.Descend:
                if (Clock > 2.45f)
                {
                    Floor++;
                    NextFloor();
                    if (Experience >= Needed) LevelUp();
                }
                return;
            case Phase.Death:
                if (Clock > 2.08f) Go(Phase.End);
                return;
        }

        LastStep = dt;
        WorldTime += dt;
        _attackGate -= dt;
        for (var i = Foes.Count - 1; i >= 0; --i)
        {
            var e = Foes[i];
            e.Time += dt;
            e.Flash = Max(0, e.Flash - dt);
            e.Flinch = Max(0, e.Flinch - dt);
            if (!e.Alive && e.Time > 1.15f) Foes.RemoveAt(i);
        }

        if (_pendingReward && _attack <= .01f)
        {
            _pendingReward = false;
            LevelUp();
            return;
        }

        HeroStep(dt, keys);
        if (!Fighting) return;
        foreach (var e in Foes)
        {
            if (e.Alive) EnemyStep(e, dt);
            if (!Fighting) return;
        }

        Separate();
        Projectiles(dt);
        if (!Fighting) return;
        Progress();
    }

    float Trigger(int wave)
      => wave == 1 ? 0 : 4 + (wave - 1) * (22 + Min(Floor, 4));

    void Progress()
    {
        if (_waveActive)
        {
            foreach (var e in Foes) if (e.Alive) return;
            Bolts.Clear();
            _waveActive = false;
            if (Wave == (Waves + 1) / 2)
                Shrine = Trigger(Wave + 1) - 4;
        }

        if (Shrine > 0 && Hero.Y >= Shrine - .35f)
        {
            Blessing = Hero.X < 0 ? 1 : 2;
            Shrine = -1;
            if (Blessing == 1) Heal(MaxHealth * .25f);
            else { Energy = MaxEnergy; Experience += Needed / 3; }
            Emit(Signal.Siphon, null, Blessing);
            if (Experience >= Needed) _pendingReward = true;
        }
        if (Hero.Y < Trigger(Wave + 1)) return;
        Wave++;
        _waveActive = true;
        WaveKills = 0;
        if (Wave > Waves)
        {
            ResetMotion();
            Energy = MaxEnergy;
            Guardian = Spawn(Species.Warden, 0, Gate - 4.6f);
            Target = Guardian;
            Go(Phase.Reveal);
            Emit(Signal.Appear, Guardian);
            return;
        }
        var group = _groups[Wave - 1];
        var champion = Floor > 1 && group.Length == 1 && (group[0] is Species.Lord or Species.Revenant);
        var side = Dice.Next(2) == 0 ? -1 : 1;
        for (var i = 0; i < group.Length; ++i)
        {
            var lane = group.Length == 1 ? (Wave == 1 ? .24f : side * 1.1f) :
                       group.Length == 2 ? (i == 0 ? -.85f : 1.65f) * side :
                       (i == 0 ? 0 : i == 1 ? 1.85f : -1.85f) * side;
            var enemy = Spawn(group[i], lane, Hero.Y + (Wave == 1 ? 5.75f : 8.2f) + i * 1.4f, champion);
            enemy.Delay = .4f + i * .65f;
            if (Floor >= 3 && (Wave % 2 == 0 || Floor >= 6))
            {
                var marked = (Floor + Wave) % group.Length;
                if (i == marked || Floor >= 8 && i == (marked + 1) % group.Length)
                {
                    enemy.Mark = (Mark)(1 + (Wave + i * 3 + Floor) % Math.Min(4, Floor - 2));
                    if (enemy.Mark == Mark.Bulwark) enemy.Armor = Round(enemy.Maximum * .47f);
                }
            }
        }
    }

    void BuildFloor()
    {
        const Species s = Species.Bones, l = Species.Lord, w = Species.Wisp, r = Species.Revenant;
        _groups.Clear();
        // Front rank first. An introduction, a shuffled middle and a set piece.
        void Group(params Species[] types) => _groups.Add(types);
        if (Floor == 1)
        {
            Group(s); Group(s, s); Group(w); Group(s, w); Group(s, s); Group(l);
            return;
        }
        if (Floor == 2)
        {
            Group(s, w); Group(s, l); Group(w, w); Group(l);
            Group(s, s, w); Group(r); Group(l, w); Group(l, l);
            return;
        }
        Group(Floor % 2 == 0 ? l : s, Floor % 3 == 0 ? r : w);
        var bag = new[]
        {
            new[] { s, s, r }, new[] { l, w }, new[] { s, w, w },
            new[] { s, l, s }, new[] { l, r }, new[] { l, l },
            new[] { s, r, w }, new[] { s, s, l }, new[] { r, w },
            new[] { s, r }, new[] { w, s, l }, new[] { r, l, r }
        };
        var count = Floor switch { 3 => 7, 4 => 8, < 7 => 9, _ => 10 };
        for (var i = 0; i < count; i++)
        {
            var j = Dice.Next(i, bag.Length);
            (bag[i], bag[j]) = (bag[j], bag[i]);
            var pack = bag[i];
            if (Floor >= 5 && i % 2 == 0)
                pack[0] = pack[0] == s ? l : pack[0] == w ? r : pack[0];
            if (Floor >= 7 && pack.Length == 2 && i != 0)
                pack = new[] { pack[0], pack[1], i % 2 == 1 ? l : w };
            Group(pack);
            if (i == 2) Group(Floor % 2 == 0 ? l : r);
            if (i == 6 && Floor >= 5) Group(Floor % 2 == 0 ? r : l);
        }
        if (Floor % 3 == 0) Group(l, l, r);
        else if (Floor % 2 == 0) Group(l, r, w);
        else Group(l, l, l);
    }

    Foe Spawn(Species kind, float x, float z, bool champion = false)
    {
        var hp = kind switch
        {
            Species.Lord => 285, Species.Wisp => 122, Species.Revenant => 217,
            Species.Warden => 1380 + (Floor - 1) * 371, _ => 165
        };
        var life = Round(hp * Vitality * (champion ? 4.14f : 1));
        var e = new Foe { Kind = kind, Life = life, Maximum = life,
                          Lane = x, Pos = new(x, z), Serial = ++_serial, Champion = champion };
        Foes.Add(e);
        Emit(Signal.Spawn, e);
        return e;
    }

    float Extra => Max(0, Floor - LastCircle);
    float Depth => Min(Floor - 1, LastCircle - 1);
    float Vitality => (1 + Depth * .252f + Depth * Depth * .035f) * (1 + Extra * .28f + Extra * Extra * .066f);
    float Power => (1 + Depth * .114f + Depth * Depth * .013f) * (1 + Extra * .32f + Extra * Extra * .05f);
    float Pace => 1 + Depth * .047f + .085f * Extra;
}

} // namespace Cryptbound
