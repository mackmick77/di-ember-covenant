using System.Collections.Generic;
using System.Linq;
using System.Text;
using EmberCovenant.Combat;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Progression;
using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// The post-battle results screen and the talent tree screen (IMGUI, drawn by <see cref="BattleHud"/>).
    /// Reads the party from <see cref="BattleController.Party"/>; every change goes through the
    /// controller, which saves at once. All rules come from the core (<see cref="TalentRules"/>).
    /// </summary>
    public sealed class ProgressionScreens
    {
        private const string Grey = "#8a93a3";
        private const string Green = "#6be08a";
        private const string Orange = "#ffa646";
        private const string GoldHex = "#ffd25a";

        private readonly BattleController _ctl;
        private readonly HudStyles _s;
        private string _heroId;
        private Vector2 _resultsScroll, _treeScroll, _infoScroll;
        private bool _confirmReset;
        private string _flash;

        public ProgressionScreens(BattleController ctl, HudStyles styles)
        {
            _ctl = ctl;
            _s = styles;
        }

        public bool ShowTalents { get; private set; }

        /// <summary>Opens the talent screen on a hero; by default the first one with points to spend.</summary>
        public void OpenTalents(string heroId = null)
        {
            var party = _ctl.Party;
            _heroId = heroId
                      ?? party.Heroes.FirstOrDefault(h => PointsOf(h) > 0)?.Id
                      ?? party.Heroes.FirstOrDefault()?.Id;
            _confirmReset = false;
            _flash = null;
            ShowTalents = true;
        }

        public void CloseTalents()
        {
            ShowTalents = false;
            _ctl.ApplyPartyToNewBattle();
        }

        private static int PointsOf(HeroRecord h) => TalentRules.PointsAvailable(h, PrototypeTalents.TreeFor(h.ClassId));

        private static string ClassName(string classId) => PrototypeContent.Classes[classId].Name;

        // ===================== results =====================

        public void DrawResults(float w, float h, string title, string body, BattleReport report, System.Action playAgain,
            System.Action returnToTown)
        {
            float pw = Mathf.Min(820, w - 40), ph = Mathf.Min(h - 40, 700);
            var r = new Rect((w - pw) / 2, (h - ph) / 2, pw, ph);
            GUILayout.BeginArea(r, _s.Panel);
            GUILayout.Label(title, _s.BigTitle);
            GUILayout.Label(body, _s.Text);
            var party = _ctl.Party;
            GUILayout.Label($"<color={Grey}>Progress saved. Battles fought: {party.BattlesFought}, won: {party.Victories}.</color>", _s.Small);
            if (_ctl.LastLoot.Count > 0)
                GUILayout.Label($"<color={GoldHex}><b>Materials found:</b></color>  " + string.Join(",  ", _ctl.LastLoot
                    .Select(m => $"{m.amount} {PrototypeCrafting.Materials[m.material].Name}")), _s.Text);
            GUILayout.Space(6);

            _resultsScroll = GUILayout.BeginScrollView(_resultsScroll);
            if (report != null)
                foreach (var hr in report.Heroes) HeroResult(hr);
            GUILayout.EndScrollView();

            GUILayout.Space(6);
            int withPoints = party.Heroes.Count(x => PointsOf(x) > 0);
            GUILayout.BeginHorizontal();
            if (withPoints > 0)
            {
                if (GUILayout.Button($"<color={Orange}>●</color>  Spend talent points ({withPoints} hero{(withPoints > 1 ? "es" : "")})",
                        _s.BigButton, GUILayout.Height(44)))
                    OpenTalents();
            }
            else if (GUILayout.Button("View talents", _s.BigButton, GUILayout.Height(44))) OpenTalents();
            if (GUILayout.Button($"Fight again at {_ctl.Scenario.Name}", _s.BigButton, GUILayout.Height(44))) playAgain();
            if (GUILayout.Button("Return to Lanternfall", _s.BigButton, GUILayout.Height(44))) returnToTown();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void HeroResult(HeroReward r)
        {
            var h = _ctl.Party.Find(r.HeroId);
            if (h == null) return;
            GUILayout.BeginVertical(_s.NodeLocked);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"<b><color={Palette.ToHtml(Palette.AllyText)}>{r.Name}</color></b>  <color={Grey}>{ClassName(r.ClassId)}" +
                            $"{(r.Faded ? ", ember faded" : "")}</color>", _s.Text);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"<size=18><b><color={GoldHex}>+{r.Xp} XP</color></b></size>", _s.Text, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
            GUILayout.Label($"<color={Grey}>{string.Join("   ", r.Lines.Select(l => $"{l.Label} {(l.Xp >= 0 ? "+" : "")}{l.Xp}"))}</color>", _s.Small);

            // Character level
            GUILayout.BeginHorizontal();
            GUILayout.Label(r.LeveledUp
                ? $"<color={Green}><b>LEVEL UP!</b></color>  Level {r.LevelBefore} → <b>{r.LevelAfter}</b>"
                : $"Level {r.LevelAfter}", _s.Text, GUILayout.Width(250));
            _s.Bar("XP", h.Xp, Leveling.CharacterXpToNext(h.Level), Palette.Gold, 52, 70);
            GUILayout.EndHorizontal();

            // Class level
            int cl = h.ActiveClassLevel;
            GUILayout.BeginHorizontal();
            GUILayout.Label(r.ClassLeveledUp
                ? $"<color={Green}><b>CLASS UP!</b></color>  {ClassName(r.ClassId)} {r.ClassLevelBefore} → <b>{r.ClassLevelAfter}</b>"
                : $"{ClassName(r.ClassId)} class level {cl}", _s.Text, GUILayout.Width(250));
            if (cl < Leveling.MaxClassLevel) _s.Bar("Class XP", h.ClassXpOf(h.ClassId), Leveling.ClassXpToNext(cl), Palette.AllyText, 52, 70);
            else GUILayout.Label("Max class level", _s.Small);
            GUILayout.EndHorizontal();

            var diff = StatChanges(r.StatsBefore, r.StatsAfter);
            if (diff.Length > 0) GUILayout.Label($"<color={Green}>Stats: {diff}</color>", _s.Small);

            if (r.UnspentPoints > 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{(r.TalentPointsGained > 0 ? $"+{r.TalentPointsGained} talent point{(r.TalentPointsGained > 1 ? "s" : "")}. " : "")}" +
                                $"{r.UnspentPoints} to spend", _s.Badge, GUILayout.ExpandWidth(false));
                if (GUILayout.Button($"Open {r.Name}'s talents", _s.Button, GUILayout.ExpandWidth(false))) OpenTalents(r.HeroId);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            else if (cl < Leveling.MaxClassLevel)
                GUILayout.Label($"<color={Grey}>Next talent point at {ClassName(r.ClassId)} class level {cl + 1}.</color>", _s.Small);

            GUILayout.EndVertical();
        }

        private static string StatChanges(UnitStats a, UnitStats b)
        {
            var parts = new List<string>();
            void S(string n, int x, int y)
            {
                if (x != y) parts.Add($"{n} {x} → {y} ({(y > x ? "+" : "")}{y - x})");
            }
            S("HP", a.MaxHp, b.MaxHp);
            S("EP", a.MaxEp, b.MaxEp);
            S("Str", a.Strength, b.Strength);
            S("Int", a.Intellect, b.Intellect);
            S("Spi", a.Spirit, b.Spirit);
            S("Tou", a.Toughness, b.Toughness);
            S("Agi", a.Agility, b.Agility);
            S("Move", a.Move, b.Move);
            S("Spd", a.Speed, b.Speed);
            return string.Join(",  ", parts);
        }

        // ===================== talents =====================

        public void DrawTalents(float w, float h)
        {
            var party = _ctl.Party;
            var hero = party.Find(_heroId) ?? party.Heroes.First();
            var tree = PrototypeTalents.TreeFor(hero.ClassId);

            var r = new Rect(16, 16, w - 32, h - 32);
            GUILayout.BeginArea(r, _s.Panel);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Talents", _s.BigTitle, GUILayout.ExpandWidth(false));
            GUILayout.Space(16);
            foreach (var x in party.Heroes)
            {
                int p = PointsOf(x);
                var label = $"{x.Name}  <color={Grey}>Lv {x.Level} {ClassName(x.ClassId)}</color>" +
                            (p > 0 ? $"  <color={Orange}><b>● {p}</b></color>" : "");
                if (GUILayout.Button(label, x == hero ? _s.TabSelected : _s.Tab, GUILayout.Height(34)) && x != hero)
                {
                    _heroId = x.Id;
                    _confirmReset = false;
                    _flash = null;
                }
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Done", _s.BigButton, GUILayout.Width(110), GUILayout.Height(34))) CloseTalents();
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            GUILayout.BeginHorizontal();
            float infoW = 290;
            GUILayout.BeginVertical(GUILayout.Width(infoW));
            _infoScroll = GUILayout.BeginScrollView(_infoScroll);
            HeroSummary(hero, tree);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.Space(10);

            GUILayout.BeginVertical();
            Legend();
            _treeScroll = GUILayout.BeginScrollView(_treeScroll);
            GUILayout.BeginHorizontal();
            float colW = Mathf.Max(220, (r.width - infoW - 60) / 3f);
            foreach (var b in tree.Branches) BranchColumn(hero, b, colW);
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void Legend()
        {
            GUILayout.BeginHorizontal();
            _s.Swatch(HudStyles.CanLearnFill, HudStyles.CanLearnBorder, "Green: can learn now");
            _s.Swatch(HudStyles.LearnedFill, HudStyles.LearnedBorder, "Gold: learned");
            _s.Swatch(HudStyles.LockedFill, HudStyles.LockedBorder, "Grey: locked (reason shown)");
            _s.Swatch(HudStyles.PlannedFill, HudStyles.PlannedBorder, "Dark: planned, not in this build");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        private void HeroSummary(HeroRecord h, TalentTree tree)
        {
            string cls = ClassName(h.ClassId);
            GUILayout.Label($"<b><color={Palette.ToHtml(Palette.AllyText)}>{h.Name}</color></b>, {cls}", _s.Title);
            GUILayout.Label($"Character level {h.Level}", _s.Text);
            if (h.Level < Leveling.MaxCharacterLevel) _s.Bar("XP", h.Xp, Leveling.CharacterXpToNext(h.Level), Palette.Gold, 52, 70);
            int cl = h.ActiveClassLevel;
            GUILayout.Label($"{cls} class level {cl}{(h.HasMastered(h.ClassId) ? " (mastered)" : "")}", _s.Text);
            if (cl < Leveling.MaxClassLevel) _s.Bar("Class XP", h.ClassXpOf(h.ClassId), Leveling.ClassXpToNext(cl), Palette.AllyText, 52, 70);
            GUILayout.Space(8);

            int points = TalentRules.PointsAvailable(h, tree);
            if (points > 0)
                GUILayout.Label($"{points} talent point{(points > 1 ? "s" : "")} to spend", _s.Badge);
            else
                GUILayout.Label($"<color={Grey}>No points to spend. Each {cls} class level gives 1 point" +
                                $"{(cl < Leveling.MaxClassLevel ? $"; next at level {cl + 1}" : "")}.</color>", _s.Small);
            GUILayout.Label($"<color={Grey}>Spent {TalentRules.PointsSpent(h, tree)} of {TalentRules.PointsEarned(h, h.ClassId)} earned.</color>", _s.Small);
            if (_flash != null) GUILayout.Label($"<color={Green}>{_flash}</color>", _s.Small);
            GUILayout.Space(8);

            GUILayout.Label("Battle stats", _s.Title);
            var baseStats = HeroFactory.GearedStats(h);
            var battle = HeroFactory.BattleStats(h);
            void Row(string n, int b, int t)
            {
                GUILayout.Label(t == b ? $"{n}  <b>{t}</b>" : $"{n}  <b>{t}</b>  <color={Green}>(+{t - b} from talents)</color>", _s.Small);
            }
            Row("Max HP", baseStats.MaxHp, battle.MaxHp);
            Row("Max EP", baseStats.MaxEp, battle.MaxEp);
            Row("Strength", baseStats.Strength, battle.Strength);
            Row("Intellect", baseStats.Intellect, battle.Intellect);
            Row("Spirit", baseStats.Spirit, battle.Spirit);
            Row("Toughness", baseStats.Toughness, battle.Toughness);
            Row("Agility", baseStats.Agility, battle.Agility);
            GUILayout.Label($"Move {battle.Move}   Jump {battle.Jump}   Speed {battle.Speed}", _s.Small);
            GUILayout.Space(8);

            GUILayout.Label("How talents work", _s.Title);
            GUILayout.Label("Click a green talent to spend 1 point. Tier 1 is open from the start. Tier 2 opens with 3 points " +
                            "in that branch, tier 3 with 6, tier 4 with 10 and the capstone with 14. You can take only one " +
                            "capstone. Talents work in the next battle.", _s.Small);
            GUILayout.Space(8);

            if (TalentRules.PointsSpent(h, tree) > 0)
            {
                if (GUILayout.Button(_confirmReset ? $"<color={Orange}>Click again to refund all of {h.Name}'s points</color>" : "Reset talents (free in the prototype)", _s.Button))
                {
                    if (_confirmReset)
                    {
                        _ctl.ResetTalents(h);
                        _flash = "Points refunded. Saved.";
                        _confirmReset = false;
                    }
                    else _confirmReset = true;
                }
            }
#if UNITY_EDITOR
            GUILayout.Space(4);
            if (GUILayout.Button("<color=#aab4c4>Dev: +100 XP to every hero</color>", _s.Button))
            {
                _ctl.DevGiveXp(100);
                _flash = "Dev: +100 XP to everyone. Saved.";
            }
#endif
        }

        private void BranchColumn(HeroRecord h, TalentBranch b, float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            int inBranch = TalentRules.PointsInBranch(h, b);
            GUILayout.Label($"{b.Name} <color={Grey}>({b.Theme})</color>", _s.Title);
            GUILayout.Label($"<color={Grey}>{inBranch} point{(inBranch == 1 ? "" : "s")} in this branch</color>", _s.Small);
            GUILayout.Space(4);
            foreach (var n in b.Nodes) NodeBox(h, n, inBranch);
            GUILayout.EndVertical();
            GUILayout.Space(8);
        }

        private void NodeBox(HeroRecord h, TalentNode n, int inBranch)
        {
            int rank = h.TalentRank(n.Id);
            var check = TalentRules.Check(h, n);
            GUIStyle style = n.IsPlanned ? _s.NodePlanned
                : rank > 0 ? _s.NodeLearned
                : check == TalentCheck.CanLearn ? _s.NodeCanLearn
                : _s.NodeLocked;

            GUILayout.BeginVertical(style, GUILayout.MinHeight(104));
            string tier = n.IsCapstone ? "Capstone" : $"Tier {n.Tier}";
            int req = TalentRules.RequiredBranchPoints(n);
            string nameColor = n.IsPlanned ? Grey : rank > 0 ? GoldHex : check == TalentCheck.CanLearn ? Green : "#c9d0da";
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<b><color={nameColor}>{n.Name}</color></b>", _s.Text);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"<color={Grey}>{tier}{(req > 0 ? $", {req} pts" : "")}</color>", _s.Small, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();

            if (n.IsPlanned)
            {
                GUILayout.Label($"<color={Grey}><i>{n.Effect(1)}</i></color>", _s.Small);
                GUILayout.EndVertical();
                return;
            }

            GUILayout.Label($"Rank {Pips(rank, n.MaxRank)}  {rank}/{n.MaxRank}", _s.Small);
            if (rank > 0) GUILayout.Label($"Now: <b>{n.Effect(rank)}</b>", _s.Small);
            if (rank < n.MaxRank) GUILayout.Label($"<color=#aab4c4>{(rank == 0 ? "Rank 1" : "Next")}: {n.Effect(rank + 1)}</color>", _s.Small);

            switch (check)
            {
                case TalentCheck.CanLearn:
                    if (GUILayout.Button($"<color={Green}><b>+ Learn{(rank > 0 ? $" rank {rank + 1}" : "")}</b></color>  (1 point)", _s.Button))
                    {
                        _ctl.LearnTalent(h, n);
                        _flash = $"Learned {n.Name} rank {rank + 1}. Saved.";
                        _confirmReset = false;
                    }
                    break;
                case TalentCheck.MaxRank:
                    GUILayout.Label($"<color={GoldHex}>Maxed</color>", _s.Small);
                    break;
                case TalentCheck.NoPoints:
                    GUILayout.Label($"<color={Grey}>No points to spend</color>", _s.Small);
                    break;
                case TalentCheck.NeedsBranchPoints:
                    GUILayout.Label($"<color={Orange}>Locked: needs {req} points in {n.Branch.Name} (has {inBranch})</color>", _s.Small);
                    break;
                case TalentCheck.OneCapstoneOnly:
                    GUILayout.Label($"<color={Orange}>Locked: you already have a capstone</color>", _s.Small);
                    break;
            }
            GUILayout.EndVertical();
        }

        private static string Pips(int rank, int max)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < max; i++) sb.Append(i < rank ? $"<color={GoldHex}>●</color>" : $"<color={Grey}>○</color>");
            return sb.ToString();
        }
    }
}
