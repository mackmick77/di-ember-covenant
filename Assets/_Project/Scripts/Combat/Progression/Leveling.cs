using System;
using EmberCovenant.Combat.Content;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>What one XP award changed.</summary>
    public readonly struct LevelUp
    {
        public readonly int CharacterLevels;
        public readonly int ClassLevels;
        /// <summary>Stats added by the new character levels.</summary>
        public readonly UnitStats StatGains;

        public LevelUp(int characterLevels, int classLevels, UnitStats statGains)
        {
            CharacterLevels = characterLevels;
            ClassLevels = classLevels;
            StatGains = statGains;
        }

        /// <summary>One talent point per class level gained.</summary>
        public int TalentPoints => ClassLevels;
    }

    /// <summary>
    /// XP curves and level-ups (GDD Progression). Battle XP feeds both the character level (stats)
    /// and the active class's level (talent points). All numbers are placeholders.
    /// </summary>
    public static class Leveling
    {
        public const int MaxCharacterLevel = 50;
        public const int MaxClassLevel = 20;
        public const int MasteryClassLevel = 15;
        public const int CharacterXpPerLevel = 100;
        public const int ClassXpPerLevelStep = 50;

        /// <summary>XP from <paramref name="level"/> to the next character level: a flat 100.</summary>
        public static int CharacterXpToNext(int level) => level >= MaxCharacterLevel ? 0 : CharacterXpPerLevel;

        /// <summary>XP from <paramref name="level"/> to the next class level: 50, 100, 150, ...</summary>
        public static int ClassXpToNext(int level) => level >= MaxClassLevel ? 0 : ClassXpPerLevelStep * level;

        /// <summary>Total class XP needed to reach a class level from level 1.</summary>
        public static int ClassXpTotalFor(int level)
        {
            int total = 0;
            for (int l = 1; l < Math.Min(level, MaxClassLevel); l++) total += ClassXpToNext(l);
            return total;
        }

        /// <summary>
        /// Adds XP to the hero's character level and active class level, applying every level-up.
        /// Each character level adds the active class's growth to the hero's stats.
        /// </summary>
        public static LevelUp GainXp(HeroRecord h, int xp)
        {
            if (xp < 0) throw new ArgumentOutOfRangeException(nameof(xp));
            var cls = PrototypeContent.Classes[h.ClassId];

            int charLevels = 0;
            var gains = default(UnitStats);
            if (h.Level < MaxCharacterLevel)
            {
                h.Xp += xp;
                while (h.Level < MaxCharacterLevel && h.Xp >= CharacterXpToNext(h.Level))
                {
                    h.Xp -= CharacterXpToNext(h.Level);
                    h.Level++;
                    charLevels++;
                    gains += cls.Growth;
                }
                if (h.Level >= MaxCharacterLevel) h.Xp = 0;
                h.Gains += gains;
            }

            int classLevels = 0;
            int cl = h.ClassLevel(h.ClassId);
            if (cl < MaxClassLevel)
            {
                int cx = h.ClassXpOf(h.ClassId) + xp;
                while (cl < MaxClassLevel && cx >= ClassXpToNext(cl))
                {
                    cx -= ClassXpToNext(cl);
                    cl++;
                    classLevels++;
                }
                h.ClassLevels[h.ClassId] = cl;
                h.ClassXp[h.ClassId] = cl >= MaxClassLevel ? 0 : cx;
            }
            return new LevelUp(charLevels, classLevels, gains);
        }
    }
}
