using System;

namespace EmberCovenant.Combat
{
    /// <summary>
    /// A unit's numbers for one battle. Enemies take theirs straight from their class; heroes get
    /// class base + level-up gains + talent bonuses (see <see cref="Progression.HeroFactory"/>).
    /// Also used for per-level growth, where Move, Jump and Speed are usually 0.
    /// </summary>
    public readonly struct UnitStats : IEquatable<UnitStats>
    {
        public readonly int MaxHp;
        public readonly int MaxEp;
        public readonly int Strength;
        public readonly int Intellect;
        public readonly int Spirit;
        public readonly int Toughness;
        public readonly int Agility;
        public readonly int Move;
        public readonly int Jump;
        /// <summary>CT gained per timeline tick.</summary>
        public readonly int Speed;

        public UnitStats(int maxHp, int maxEp, int strength, int intellect, int spirit, int toughness, int agility,
            int move = 0, int jump = 0, int speed = 0)
        {
            MaxHp = maxHp;
            MaxEp = maxEp;
            Strength = strength;
            Intellect = intellect;
            Spirit = spirit;
            Toughness = toughness;
            Agility = agility;
            Move = move;
            Jump = jump;
            Speed = speed;
        }

        public static UnitStats Of(ClassDefinition c) =>
            new UnitStats(c.MaxHp, c.MaxEp, c.Strength, c.Intellect, c.Spirit, c.Toughness, c.Agility, c.Move, c.Jump, c.Speed);

        public static UnitStats operator +(UnitStats a, UnitStats b) => new UnitStats(
            a.MaxHp + b.MaxHp, a.MaxEp + b.MaxEp, a.Strength + b.Strength, a.Intellect + b.Intellect,
            a.Spirit + b.Spirit, a.Toughness + b.Toughness, a.Agility + b.Agility,
            a.Move + b.Move, a.Jump + b.Jump, a.Speed + b.Speed);

        public static UnitStats operator -(UnitStats a, UnitStats b) => new UnitStats(
            a.MaxHp - b.MaxHp, a.MaxEp - b.MaxEp, a.Strength - b.Strength, a.Intellect - b.Intellect,
            a.Spirit - b.Spirit, a.Toughness - b.Toughness, a.Agility - b.Agility,
            a.Move - b.Move, a.Jump - b.Jump, a.Speed - b.Speed);

        /// <summary>Applies percentage bonuses (0.1 = +10%), rounding half up.</summary>
        public UnitStats WithPercent(UnitModifiers m)
        {
            int P(int v, double pct) => pct == 0 ? v : MathUtil.RoundHalfUp(v * (1 + pct));
            return new UnitStats(P(MaxHp, m.MaxHpPct), P(MaxEp, m.MaxEpPct), P(Strength, m.StrengthPct),
                P(Intellect, m.IntellectPct), P(Spirit, m.SpiritPct), P(Toughness, m.ToughnessPct),
                P(Agility, m.AgilityPct), Move, Jump, Speed);
        }

        public bool Equals(UnitStats o) =>
            MaxHp == o.MaxHp && MaxEp == o.MaxEp && Strength == o.Strength && Intellect == o.Intellect &&
            Spirit == o.Spirit && Toughness == o.Toughness && Agility == o.Agility && Move == o.Move &&
            Jump == o.Jump && Speed == o.Speed;

        public override bool Equals(object obj) => obj is UnitStats o && Equals(o);

        public override int GetHashCode() =>
            ((MaxHp * 31 + MaxEp) * 31 + Strength) * 31 + Intellect ^ (Spirit << 8) ^ (Toughness << 12) ^ (Agility << 16);

        public override string ToString() =>
            $"HP {MaxHp} EP {MaxEp} Str {Strength} Int {Intellect} Spi {Spirit} Tou {Toughness} Agi {Agility} Mv {Move} Jp {Jump} Spd {Speed}";
    }
}
