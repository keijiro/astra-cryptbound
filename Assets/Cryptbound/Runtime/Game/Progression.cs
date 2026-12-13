using System;
using static System.MathF;

namespace Cryptbound {

public enum Gift
{
    Stride, Flurry, Bastion, Vigor,
    Arc, Might, Dawn, Grace,
    Reaper, Thirst, Renewal, Focus,
    Wrath, Time, Pyre, Crystal
}

public readonly struct Talent
{
    public readonly string Name, Detail;
    public readonly int MaxRank;

    public Talent(string name, string detail, int maxRank = 3)
      => (Name, Detail, MaxRank) = (name, detail, maxRank);
}

public sealed partial class Run
{
    public readonly Talent[] Talents = CreateTalents();

    public static Talent[] CreateTalents() => new Talent[]
    {
        new("Windstep", "Move 15% faster. Keep more speed while attacking."),
        new("Twin Fangs", "Add a swift follow-up to your attack chain. Hold X to chain.", 2),
        new("Iron Wall", "Guarding and blocking cost 18% less stamina."),
        new("Undying", "Gain 60 max health and recover 90 health."),
        new("Stormcaller", "Counters arc to every other enemy for 25% of their damage."),
        new("Tempered", "Gain 12% sword damage, including counter strikes.", 4),
        new("Second Dawn", "Survive a fatal hit once per floor with 35% health.", 1),
        new("Featherlight", "Gain 35 max stamina and restore 8 more each second."),
        new("Executioner", "Deal 30% more damage to foes below 40% health."),
        new("Blood Pact", "Restore 8 health whenever you slay an enemy."),
        new("Sanctuary", "Heal an extra 30 health each level and 60 after each guardian."),
        new("Keen Eye", "Gain 10% critical chance. Critical strikes deal double damage."),
        new("Vengeance", "Counters deal 30% more damage and restore 20 more stamina."),
        new("Borrowed Time", "Extend the perfect guard window by 55 milliseconds."),
        new("Wildfire", "Every fourth hit erupts, damaging foes within 4 meters.", 2),
        new("Soulstone", "Gain 18% more experience from every kill.")
    };

    public readonly string[] FloorNames =
    {
        "The Hollow Gate", "Catacombs", "The Sunken Choir", "Vault of Cinders",
        "The Pale Archive", "Chapel of Thorns", "The Black Basilica", "The Last Seal"
    };

    public readonly string[] WardenNames =
    {
        "Granite Watcher", "Ossuary King", "Saint of Silence", "The Pyre Keeper",
        "Oracle of Dust", "Thorn Colossus", "Night Monument", "The Unbound"
    };

    public string Place => Endless ? "The Abyss" : FloorNames[Floor - 1];
    public string Title => Endless ? "Eternal Warden" : WardenNames[Floor - 1];
    public int[] Ranks { get; } = new int[16];
    public Gift[] Choices { get; } = new Gift[3];
    public int ChoiceCount { get; private set; }
    Phase _resume;
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int Needed => 85 + (Level - 1) * 24;
    public int MaxHealth => 320 + 12 * (Level - 1) + 60 * Rank(Gift.Vigor);
    public int MaxEnergy => 180 + 4 * (Level - 1) + 35 * Rank(Gift.Grace);
    public int Strength => (int)Round((37 + 2.35f * (Level - 1)) * (1 + .12f * Rank(Gift.Might)));
    public float Speed => 4.45f * (1 + .15f * Rank(Gift.Stride));
    public float PerfectWindow => .245f + .055f * Rank(Gift.Time);
    public float Health { get; private set; }
    public float Energy { get; private set; }
    public bool HasDawn => Rank(Gift.Dawn) > 0 && _savedOn != Floor;

    int _savedOn, _ember;
    readonly int[] _pool = new int[16];

    public int Rank(Gift gift) => Ranks[(int)gift];

    void Heal(float amount)
    {
        var change = Min(MaxHealth - Health, Round(amount));
        Health += change;
        if (change > 0) Emit(Signal.Heal, null, (int)change);
    }

    void Award(Foe e)
    {
        Kills++;
        WaveKills++;
        var xp = (int)Round((e.Boss ? 225 : e.Champion ? 146 : e.Elite ? 78 : 48) * (1 + .18f * Rank(Gift.Crystal)));
        Experience += xp;
        Score += (e.Boss ? 1500 : e.Champion ? 445 : e.Elite ? 180 : 100) * Floor + 5 * Combo;
        if (Rank(Gift.Thirst) > 0) Heal(8 * Rank(Gift.Thirst));
        Emit(Signal.Kill, e, xp);
        if (Experience >= Needed) _pendingReward = true;
    }

    void LevelUp()
    {
        Experience -= Needed;
        Level++;
        _pendingReward = Experience >= Needed;
        Heal(36 + Rank(Gift.Renewal) * 30);
        Energy = Min(MaxEnergy, Energy + 50);
        var n = 0;
        for (var i = 0; i < Talents.Length; i++)
            if (Ranks[i] < Talents[i].MaxRank) _pool[n++] = i;
        ChoiceCount = Math.Min(Choices.Length, n);
        if (n == 0) return;
        _resume = Phase;
        for (var i = 0; i < ChoiceCount; i++)
        {
            var j = Dice.Next(n);
            Choices[i] = (Gift)_pool[j];
            _pool[j] = _pool[--n];
        }
        Go(Phase.Reward);
        Emit(Signal.Level);
    }

    public void Learn(int index)
    {
        if (Phase != Phase.Reward || index < 0 || index >= ChoiceCount) return;
        var gift = Choices[index];
        Ranks[(int)gift]++;
        if (gift == Gift.Vigor) Heal(90);
        if (gift == Gift.Grace) Energy += 35;
        _invulnerable = .62f;
        _attack = 0;
        _attackBuffer = 0;
        _guardBuffer = 0;
        Go(_resume);
        Emit(Signal.Learn, null, (int)gift);
        if (_pendingReward) LevelUp();
    }
}

} // namespace Cryptbound
