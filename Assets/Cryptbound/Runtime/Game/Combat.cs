using System.Numerics;
using static System.MathF;

namespace Cryptbound {

public sealed partial class Run
{
    public float GuardTime { get; private set; }
    public bool Guarding { get; private set; }
    public bool Exhausted { get; private set; }
    public bool Striking => _attack > 0;
    public bool CanParry => !Exhausted && !_relax && !Guarding && _recovery <= 0 && _parryLock <= 0;
    public float Stroke => _attack > 0 ? 1 - _attack / _length : 0;
    public int SwingIndex { get; private set; }
    public float Injury { get; private set; }
    public float BlockRecoil { get; private set; }
    public bool Empowered => _ember == 3 && Rank(Gift.Pyre) > 0;
    public float Facing { get; private set; }

    float _parryLock, _attack, _length, _attackBuffer, _guardBuffer, _recovery;
    float _invulnerable, _regen, _comboWindow;
    bool _connected, _relax, _counterLanded;
    int _chain;

    void ResetMotion()
    {
        _parryLock = _attack = _attackBuffer = _guardBuffer = _recovery = _regen = _comboWindow = 0;
        _invulnerable = Injury = BlockRecoil = Facing = 0;
        _chain = 0;
        Guarding = Exhausted = _relax = false;
        Velocity = Vector2.Zero;
    }

    Foe Closest(bool guarding)
    {
        Foe target = null;
        var best = float.MaxValue;
        if (guarding && NextThreat(out var source, out var due, out _) && due < .8f)
            return source;
        foreach (var e in Foes)
        {
            if (!e.Alive) continue;
            var d = Vector2.DistanceSquared(Hero, e.Pos);
            if (d >= best) continue;
            best = d;
            target = e;
        }
        return target;
    }

    void HeroStep(float dt, Controls keys)
    {
        _parryLock -= dt;
        _invulnerable -= dt;
        _recovery -= dt;
        _regen -= dt;
        _attackBuffer -= dt;
        _guardBuffer -= dt;
        _comboWindow -= dt;
        Injury = Max(0, Injury - dt);
        BlockRecoil = Max(0, BlockRecoil - dt);
        ChainTime -= dt;
        if (ChainTime <= 0) Combo = 0;

        if (keys.AttackDown) _attackBuffer = .2f;
        if (keys.GuardDown) _guardBuffer = .1f;
        if (!keys.Guard) _relax = false;
        var defend = !_relax && (keys.Guard || _guardBuffer > 0 || Guarding && GuardTime < PerfectWindow);
        if (defend && !Exhausted && _recovery <= 0)
        {
            if (!Guarding)
            {
                GuardTime = _guardBuffer > 0 && _parryLock <= 0 ? 0 : 1;
                _parryLock = PerfectWindow + .24f;
                _guardBuffer = 0;
                _attack = _attackBuffer = 0;
                _chain = 0;
            }
            Guarding = true;
            GuardTime += dt;
            Drain(47 * dt);
        }
        else
        {
            Guarding = false;
            if (_regen <= 0) Energy = Min(MaxEnergy, Energy + (44 + Rank(Gift.Grace) * 8) * dt);
            if (Exhausted && Energy >= MaxEnergy * .27f && !keys.Guard) Exhausted = false;
        }

        Target = Closest(Guarding);
        var diff = Target != null ? Target.Pos - Hero : Vector2.UnitY;
        Facing = Atan2(diff.X, Max(.12f, diff.Y));
        var range = Target != null && Target.Boss ? 3.42f : 2.68f;
        if (keys.Move.LengthSquared() > 1) keys.Move = Vector2.Normalize(keys.Move);
        var inReach = Target != null && diff.Length() <= range + 1.05f;
        var speed = Speed * (Guarding ? .46f : Striking && inReach ? .55f + .08f * Rank(Gift.Stride) : 1);
        if (_recovery > 0) speed *= .25f;
        Velocity = Vector2.Lerp(Velocity, keys.Move * speed, 1 - Exp(-dt * 21));
        var pos = Hero + Velocity * dt;

        if (!Guarding && _recovery <= 0 && !Striking && (_attackBuffer > 0 || keys.Attack && inReach))
        {
            if (_comboWindow <= 0 || _chain > Rank(Gift.Flurry)) _chain = 0;
            SwingIndex = _chain++;
            _length = SwingIndex switch { 1 => .41f, 2 => .55f, _ => .72f };
            _attack = _length;
            _connected = false;
            _comboWindow = _length + .33f;
            _attackBuffer = 0;
            Emit(Signal.Swing, Target, SwingIndex);
        }
        if (_attack > 0)
        {
            _attack = Max(0, _attack - dt);
            if (Stroke is > .1f and < .37f && keys.Move.Y >= 0 &&
                diff.Length() > range - .62f && diff.Length() < range + .82f)
                pos += Vector2.Normalize(diff) * (dt * 2.95f);

            if (!_connected && Stroke >= .36f)
            {
                _connected = true;
                Strike(range);
            }
        }

        // Keep the formation in front of the player even if they strafe
        // wide. A slain front rank immediately frees the path.
        var edge = Gate - 2;
        foreach (var e in Foes)
            if (e.Alive) edge = Min(edge, e.Pos.Y - (e.Boss ? 2.06f : 1.14f));
        pos.X = Clamp(pos.X, -HallWidth, HallWidth);
        pos.Y = Max(Max(0, _frontier - 8), Min(edge, pos.Y));
        Hero = pos;
        _frontier = Max(_frontier, pos.Y);
    }

    static float Clamp(float value, float min, float max) => Max(min, Min(max, value));

    void Drain(float amount)
    {
        _regen = .56f;
        Energy -= amount * (1 - .18f * Rank(Gift.Bastion));
        if (Energy > 0) return;
        Energy = 0;
        Guarding = false;
        Exhausted = true;
        _recovery = .48f;
        _regen = .84f;
        Emit(Signal.Break);
    }

    void Strike(float reach)
    {
        if (Target == null || !Target.Alive) return;
        var delta = Target.Pos - Hero;
        if (delta.Length() > reach) return;
        var amount = Strength * (SwingIndex == 2 ? 1.7f : SwingIndex == 1 ? 1.18f : 1);
        var nova = Empowered;
        _ember = (_ember + 1) % 4;
        foreach (var e in Foes)
        {
            if (!e.Alive) continue;
            var dist = Vector2.Distance(e.Pos, Hero);
            var primary = Target == e;
            if (!primary && !nova &&
                (dist > reach - .12f || Vector2.Dot(delta, e.Pos - Hero) < .26f * delta.Length() * dist))
                continue;
            if (!primary && nova && Vector2.Distance(e.Pos, Target.Pos) > 4) continue;

            var critical = Dice.NextDouble() < .055 + Rank(Gift.Focus) * .10;
            var hit = primary ? amount : .58f * amount;
            if (nova) hit += Strength * .8f * Rank(Gift.Pyre);
            Damage(e, hit * (critical ? 2 : 1), critical);
            if (primary && e.Alive && !e.Boss && e.State == ActionState.Seek)
                e.Pos.Y += .13f;
        }
        if (nova) Emit(Signal.Blast, Target);
        _hitStop = SwingIndex == 2 || nova ? .085f : .046f;
    }

    void Damage(Foe e, float amount, bool critical)
    {
        if (!e.Alive) return;
        if (e.Armor > 0)
        {
            var absorb = IsCounter ? 0 : Min(amount, e.Armor);
            amount -= absorb;
            e.Armor = IsCounter ? 0 : e.Armor - absorb;
            if (amount <= 0)
            {
                e.Flash = .08f;
                Emit(Signal.Denied, e, (int)Round(absorb));
                return;
            }
        }
        if (e.Life < e.Maximum * .4f) amount *= 1 + .3f * Rank(Gift.Reaper);
        amount = Round(amount);
        e.Life = Max(0, e.Life - amount);
        e.Flinch = .24f;
        e.Flash = .105f;
        Combo++;
        BestCombo = System.Math.Max(BestCombo, Combo);
        ChainTime = 4;
        Emit(critical ? Signal.Critical : Signal.Hit, e, (int)amount);
        if (e.Alive)
        {
            if (e.Boss && !e.Furious && e.Life <= e.Maximum * .5f)
            {
                e.Furious = true;
                e.Chain = 0;
                e.Act(ActionState.Dazed, 1.12f);
                Emit(Signal.Enrage, e);
            }
            return;
        }
        e.Act(ActionState.Dead, 1);
        Award(e);
        if (e.Boss && !IsCounter) Shatter();
    }

    void Shatter()
    {
        Bolts.Clear();
        ResetMotion();
        Go(Phase.Shatter);
        Emit(Signal.Destroy, Guardian);
    }

    void Incoming(Foe e, float value)
    {
        if (_invulnerable > 0 || !Fighting) return;
        if (Guarding && GuardTime <= PerfectWindow && e.Alive)
        {
            _counterLanded = false;
            Duelist = e;
            Parries++;
            Guarding = false;
            _relax = true;
            _parryLock = 0;
            _attack = 0;
            _attackBuffer = 0;
            _chain = 0;
            Velocity = Vector2.Zero;
            e.Chain = 0;
            e.Act(ActionState.Dazed, 1.04f);
            CounterOrigin = Hero;
            Go(Phase.Parry);
            Emit(Signal.Perfect, e);
            return;
        }

        var hurt = Round(value * Power * (e.Champion ? 1.19f : 1));
        if (Guarding)
        {
            Drain(e.Boss ? 62 : e.Elite ? 46 : 33);
            BlockRecoil = .29f;
            Emit(Signal.Block, e);
            if (!Exhausted) { _invulnerable = .16f; return; }
            hurt = Round(.55f * hurt);
        }
        _invulnerable = .54f;
        _recovery = .21f;
        Guarding = false;
        _attack = 0;
        _chain = 0;
        Injury = .46f;
        Health = Max(0, Health - hurt);
        if (e.Mark == Mark.Ravenous)
            e.Life = Min(e.Maximum, e.Life + hurt * 2);
        Combo = 0;
        Emit(Signal.Hurt, e, (int)hurt);
        if (Health > 0) return;
        if (HasDawn)
        {
            _savedOn = Floor;
            Heal(MaxHealth * .35f);
            _invulnerable = 2;
            Emit(Signal.Learn, null, (int)Gift.Dawn);
            return;
        }
        Go(Phase.Death);
        Emit(Signal.Fall);
    }

    void DoCounter()
    {
        var enemy = Duelist;
        var delta = enemy.Pos - CounterOrigin;
        var direction = Vector2.Normalize(delta);
        var travel = Max(0, delta.Length() - (enemy.Boss ? 2.45f : 1.45f));
        var to = CounterOrigin + direction * travel;
        foreach (var e in Foes)
            if (e.Alive && e != enemy) to.Y = Min(to.Y, e.Pos.Y - 1.18f);
        to.X = Clamp(to.X, -HallWidth, HallWidth);
        var u = Clamp((Clock - .14f) / .27f, 0, 1);
        Hero = Vector2.Lerp(CounterOrigin, to, u * u * (3 - 2 * u));
        if (Clock >= CounterHit && !_counterLanded)
        {
            _counterLanded = true;
            var amount = Strength * 5.6f * (1 + .30f * Rank(Gift.Wrath));
            Counters++;
            Score += 150 * Floor;
            Energy = Min(MaxEnergy, Energy + 90 + Rank(Gift.Wrath) * 20);
            _regen = 0;
            Damage(enemy, amount, true);
            var share = Rank(Gift.Arc) * .25f;
            if (share > 0)
                foreach (var other in Foes)
                    if (other != enemy) Damage(other, amount * share, true);
            foreach (var b in Bolts) b.Alive = false;
            Emit(Signal.Blast, enemy, 1);
        }
        if (Clock < CounterLength) return;
        if (enemy.Boss && !enemy.Alive) { Shatter(); return; }
        _invulnerable = .65f;
        _attackGate = .4f;
        _relax = true;
        _parryLock = 0;
        Go(Phase.Fight);
    }
}

} // namespace Cryptbound
