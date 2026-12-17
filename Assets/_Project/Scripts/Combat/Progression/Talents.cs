using System;
using System.Collections.Generic;
using System.Linq;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>
    /// One talent. Each rank costs 1 point. <see cref="Apply"/> adds the talent's effect at a given
    /// rank to a unit's modifiers; a talent without one is shown in the tree but is not in this build yet.
    /// </summary>
    public sealed class TalentNode
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>1-5; 5 is the capstone.</summary>
        public int Tier { get; }
        public int MaxRank { get; }
        /// <summary>Player-facing effect at a total rank, e.g. rank 2 -> "+10% Toughness and max HP".</summary>
        public Func<int, string> Effect { get; }
        /// <summary>Adds the effect at a total rank. Null for planned talents.</summary>
        public Action<UnitModifiers, int> Apply { get; }
        public TalentBranch Branch { get; internal set; }

        public TalentNode(string id, string name, int tier, int maxRank, Func<int, string> effect, Action<UnitModifiers, int> apply)
        {
            Id = id;
            Name = name;
            Tier = tier;
            MaxRank = maxRank;
            Effect = effect;
            Apply = apply;
        }

        /// <summary>Shown in the tree but can't be learned in this build.</summary>
        public bool IsPlanned => Apply == null;
        public bool IsCapstone => Tier == TalentRules.CapstoneTier;
    }

    public sealed class TalentBranch
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>One word for what the branch is about, e.g. "protect".</summary>
        public string Theme { get; }
        /// <summary>Tier 1 first.</summary>
        public IReadOnlyList<TalentNode> Nodes { get; }
        public TalentTree Tree { get; internal set; }

        public TalentBranch(string id, string name, string theme, params TalentNode[] nodes)
        {
            Id = id;
            Name = name;
            Theme = theme;
            Nodes = nodes;
            foreach (var n in nodes) n.Branch = this;
        }
    }

    /// <summary>A class's talent tree: 3 branches of 5 tiers (GDD).</summary>
    public sealed class TalentTree
    {
        public string ClassId { get; }
        public IReadOnlyList<TalentBranch> Branches { get; }

        public TalentTree(string classId, params TalentBranch[] branches)
        {
            ClassId = classId;
            Branches = branches;
            foreach (var b in branches) b.Tree = this;
        }

        public IEnumerable<TalentNode> AllNodes => Branches.SelectMany(b => b.Nodes);

        public TalentNode Node(string id) =>
            AllNodes.FirstOrDefault(n => n.Id == id) ?? throw new KeyNotFoundException($"Unknown talent '{id}'.");
    }

    /// <summary>Whether a hero can put a point into a talent, and if not, why.</summary>
    public enum TalentCheck
    {
        CanLearn,
        /// <summary>No unspent points in this class.</summary>
        NoPoints,
        MaxRank,
        /// <summary>Not enough points in the branch for this tier yet.</summary>
        NeedsBranchPoints,
        /// <summary>A capstone is already taken in another branch.</summary>
        OneCapstoneOnly,
        /// <summary>Shown for planning, but not in this build.</summary>
        NotInThisBuild,
        /// <summary>The talent belongs to a class the hero isn't using.</summary>
        WrongClass,
    }

    /// <summary>
    /// Talent point rules (GDD): every class level from 2 grants 1 point (19 at level 20). Tier 2 needs
    /// 3 points in the branch, tier 3 needs 6, tier 4 needs 10, the capstone 14. Only one capstone.
    /// </summary>
    public static class TalentRules
    {
        public const int CapstoneTier = 5;
        /// <summary>Points needed in a branch to open each tier (index 0 = tier 1).</summary>
        public static readonly int[] TierRequirement = { 0, 3, 6, 10, 14 };
        /// <summary>Max ranks per tier, chosen so each tier's requirement is reachable: 3+3 = 6, +4 = 10, +4 = 14.</summary>
        public static readonly int[] TierMaxRank = { 3, 3, 4, 4, 1 };

        public static int PointsEarned(HeroRecord h, string classId) => Math.Max(0, h.ClassLevel(classId) - 1);

        public static int PointsInBranch(HeroRecord h, TalentBranch b) => b.Nodes.Sum(n => h.TalentRank(n.Id));

        public static int PointsSpent(HeroRecord h, TalentTree t) => t.Branches.Sum(b => PointsInBranch(h, b));

        public static int PointsAvailable(HeroRecord h, TalentTree t) => PointsEarned(h, t.ClassId) - PointsSpent(h, t);

        public static int RequiredBranchPoints(TalentNode n) => TierRequirement[n.Tier - 1];

        public static TalentCheck Check(HeroRecord h, TalentNode n)
        {
            var tree = n.Branch.Tree;
            if (tree.ClassId != h.ClassId) return TalentCheck.WrongClass;
            if (n.IsPlanned) return TalentCheck.NotInThisBuild;
            if (h.TalentRank(n.Id) >= n.MaxRank) return TalentCheck.MaxRank;
            if (PointsInBranch(h, n.Branch) < RequiredBranchPoints(n)) return TalentCheck.NeedsBranchPoints;
            if (n.IsCapstone && tree.Branches.Any(b => b != n.Branch && b.Nodes.Any(o => o.IsCapstone && h.TalentRank(o.Id) > 0)))
                return TalentCheck.OneCapstoneOnly;
            if (PointsAvailable(h, tree) <= 0) return TalentCheck.NoPoints;
            return TalentCheck.CanLearn;
        }

        /// <summary>Spends one point on the talent. Throws if <see cref="Check"/> doesn't allow it.</summary>
        public static void Learn(HeroRecord h, TalentNode n)
        {
            var c = Check(h, n);
            if (c != TalentCheck.CanLearn) throw new InvalidOperationException($"Can't learn {n.Name}: {c}.");
            h.Talents[n.Id] = h.TalentRank(n.Id) + 1;
        }

        /// <summary>
        /// Refunds every point in the tree. The GDD charges gold for this at the Barracks; the
        /// prototype has no gold yet, so it's free.
        /// </summary>
        public static void Reset(HeroRecord h, TalentTree t)
        {
            foreach (var n in t.AllNodes) h.Talents.Remove(n.Id);
        }

        /// <summary>The combined effect of the hero's ranks in this tree.</summary>
        public static UnitModifiers BuildModifiers(HeroRecord h, TalentTree t)
        {
            var m = new UnitModifiers();
            if (t == null) return m;
            foreach (var n in t.AllNodes)
            {
                int r = Math.Min(h.TalentRank(n.Id), n.MaxRank);
                if (r > 0 && n.Apply != null) n.Apply(m, r);
            }
            return m;
        }
    }
}
