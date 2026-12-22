using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Crafting;
using EmberCovenant.Combat.Progression;
using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// The screens of the base (IMGUI, drawn by <see cref="BattleHud"/>): the stores bar, building
    /// labels, a crafter's workshop and the Barracks where heroes change gear. Every change goes
    /// through <see cref="BattleController"/>, which saves at once. The rules are in the core
    /// (<see cref="Workshop"/>, <see cref="Equipment"/>).
    /// </summary>
    public sealed class TownScreens
    {
        private const string Grey = "#8a93a3";
        private const string Green = "#6be08a";
        private const string Orange = "#ffa646";
        private const string Red = "#ff9a8a";
        private const string GoldHex = "#ffd25a";

        private readonly BattleController _ctl;
        private readonly HudStyles _s;
        private readonly ProgressionScreens _progression;
        private readonly Action _toBattle;

        private TownPlace? _open;
        private string _crafterId;
        private string _heroId;
        private Recipe _recipe;
        private readonly List<string> _chosen = new List<string>();
        private GearItem _confirmSalvage;
        private string _flash;
        private Vector2 _listScroll, _detailScroll, _gearScroll;

        public TownScreens(BattleController ctl, HudStyles styles, ProgressionScreens progression, Action toBattle)
        {
            _ctl = ctl;
            _s = styles;
            _progression = progression;
            _toBattle = toBattle;
        }

        /// <summary>A building's screen covers the town.</summary>
        public bool IsPanelOpen => _open.HasValue;

        public void Open(TownPlace place, string crafterId = null)
        {
            _flash = null;
            _confirmSalvage = null;
            _chosen.Clear();
            _listScroll = _detailScroll = _gearScroll = Vector2.zero;
            if (place == TownPlace.Watchtower)
            {
                _open = null;
                _toBattle();
                return;
            }
            _open = place;
            _crafterId = crafterId;
            _recipe = crafterId != null ? PrototypeCrafting.RecipesOf(crafterId).First() : null;
            if (_heroId == null) _heroId = _ctl.Party.Heroes.First().Id;
        }

        public void Close() => _open = null;

        // ===================== the town =====================

        /// <summary>The town view: stores on top, a label per building, and the way out. Reports click-blocking rects.</summary>
        public void DrawTown(float w, float h, Func<Vector3, Vector2?> toGui, Action<Rect> block)
        {
            var top = new Rect(8, 8, w - 16, 74);
            block(top);
            GUILayout.BeginArea(top, _s.Panel);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Lanternfall", _s.BigTitle, GUILayout.Width(170));
            GUILayout.BeginVertical();
            Stores();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (_ctl.SaveNotice != null)
                GUI.Label(new Rect(16, 86, w - 32, 40), $"<color={Red}>{_ctl.SaveNotice}</color>", _s.Text);

            // Far buildings first, so near labels draw on top.
            var cam = _ctl.Camera.transform;
            foreach (var b in _ctl.Town.Buildings.OrderByDescending(x => Vector3.Dot(x.transform.position, cam.forward)))
            {
                var p = toGui(b.LabelPoint);
                if (!p.HasValue) continue;
                var r = new Rect(p.Value.x - 82, Mathf.Max(88, p.Value.y - 40), 164, 44); // stay below the stores bar
                block(r);
                bool hovered = b == _ctl.HoveredBuilding;
                if (GUI.Button(r, $"<b>{b.Title}</b>{Dot(b)}\n<size=11>{b.Subtitle}</size>", hovered ? _s.TabSelected : _s.Tab))
                    Open(b.Place, b.CrafterId);
            }

            bool dev = BattleController.DevTools;
            var bottom = new Rect((w - 620) / 2, h - 60, 620, 48);
            block(bottom);
            GUILayout.BeginArea(bottom);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<  Rotate (Q)", _s.Button, GUILayout.Height(44))) _ctl.Camera.Rotate(-1);
            if (GUILayout.Button("March to battle", _s.BigButton, GUILayout.Width(220), GUILayout.Height(44))) Open(TownPlace.Watchtower);
            if (GUILayout.Button("Rotate (E)  >", _s.Button, GUILayout.Height(44))) _ctl.Camera.Rotate(1);
            if (dev && GUILayout.Button($"<color={Orange}>Test: +5 materials</color>", _s.Button, GUILayout.Height(44)))
                _ctl.DevGiveMaterials(5);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>An orange dot on the Barracks while talent points wait.</summary>
        private string Dot(TownBuilding b)
        {
            if (b.Place != TownPlace.Barracks) return "";
            int points = _ctl.Party.Heroes.Sum(PointsOf);
            return points > 0 ? $"  <color={Orange}><b>● {points}</b></color>" : "";
        }

        private static int PointsOf(HeroRecord h) => Math.Max(0, TalentRules.PointsAvailable(h, PrototypeTalents.TreeFor(h.ClassId)));

        private void Stores()
        {
            var town = _ctl.Party.Town;
            GUILayout.Label("Materials:  " + string.Join("    ", PrototypeCrafting.Materials.Values
                .Select(m => $"<color={(m.Tier > 1 ? GoldHex : "#e6ebf2")}>{m.Name} <b>{town.MaterialCount(m.Id)}</b></color>")), _s.Text);
            GUILayout.Label("Battle items:  " + string.Join("    ", ItemIds()
                .Select(id => $"{PrototypeContent.Abilities[id].Name} <b>{town.ItemCount(id)}</b>")), _s.Text);
        }

        private static IEnumerable<string> ItemIds() =>
            PrototypeCrafting.Recipes.Values.Where(r => !r.IsGear).Select(r => r.ItemId);

        // ===================== building screens =====================

        public void DrawPanel(float w, float h)
        {
            if (!_open.HasValue) return;
            var r = new Rect(16, 16, w - 32, h - 32);
            GUILayout.BeginArea(r, _s.Panel);
            if (_open == TownPlace.Workshop) DrawWorkshop(r.width);
            else DrawBarracks(r.width);
            GUILayout.EndArea();
        }

        private void Header(string title, string subtitle)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(title, _s.BigTitle, GUILayout.ExpandWidth(false));
            GUILayout.Space(16);
            GUILayout.Label(subtitle, _s.Hint);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Back to town", _s.BigButton, GUILayout.Width(140), GUILayout.Height(34))) Close();
            GUILayout.EndHorizontal();
        }

        // ---------- workshop ----------

        private void DrawWorkshop(float width)
        {
            var town = _ctl.Party.Town;
            var crafter = town.Crafter(_crafterId);
            var def = crafter.Definition;
            Header(def.Building, $"\"{def.Greeting}\"");
            Stores();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<b>{def.Name}</b>, {def.Craft} level {crafter.Level}", _s.Text, GUILayout.Width(230));
            GUILayout.BeginVertical(GUILayout.Width(260));
            if (crafter.Level < Workshop.MaxCrafterLevel) _s.Bar("XP", crafter.Xp, Workshop.XpToNext(crafter.Level), Palette.Gold);
            GUILayout.EndVertical();
            GUILayout.Space(12);
            GUILayout.Label($"<color={Grey}>{def.Trait}</color>", _s.Small);
            GUILayout.EndHorizontal();
            GUILayout.Label(_flash ?? " ", _s.Text);

            bool gear = PrototypeCrafting.RecipesOf(_crafterId).Any(x => x.IsGear);
            float col = (width - 60) / (gear ? 3f : 2f);
            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.Width(col));
            GUILayout.Label("What to make", _s.Title);
            _listScroll = GUILayout.BeginScrollView(_listScroll);
            foreach (var r in PrototypeCrafting.RecipesOf(_crafterId)) RecipeRow(town, crafter, r);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.Space(10);

            GUILayout.BeginVertical(GUILayout.Width(col));
            _detailScroll = GUILayout.BeginScrollView(_detailScroll);
            RecipeDetail(town, crafter);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            if (gear)
            {
                GUILayout.Space(10);
                GUILayout.BeginVertical(GUILayout.Width(col));
                GUILayout.Label($"Gear {def.Name} made", _s.Title);
                _gearScroll = GUILayout.BeginScrollView(_gearScroll);
                FinishedGear(town, crafter);
                GUILayout.EndScrollView();
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
        }

        private void RecipeRow(TownState town, CrafterRecord crafter, Recipe r)
        {
            var check = Workshop.Check(town, r);
            string note = check == CraftCheck.CanCraft ? $"<color={Green}>Ready to craft</color>"
                : check == CraftCheck.CrafterLevelTooLow ? $"<color={Grey}>Needs {crafter.Definition.Name} at level {r.MinCrafterLevel}</color>"
                : $"<color={Grey}>Needs more materials</color>";
            string who = r.IsGear ? $"  <color={Grey}>{ClassNames(r)}</color>" : r.Amount > 1 ? $" x{r.Amount}" : "";
            if (GUILayout.Button($"<b>{r.Name}</b>{who}\n<size=11>{note}</size>", r == _recipe ? _s.TabSelected : _s.Tab, GUILayout.Height(42)) && r != _recipe)
            {
                _recipe = r;
                _chosen.Clear();
                _flash = null;
            }
        }

        private static string ClassNames(Recipe r) => string.Join(", ", r.ClassIds.Select(c => PrototypeContent.Classes[c].Name));

        private void RecipeDetail(TownState town, CrafterRecord crafter)
        {
            var r = _recipe;
            GUILayout.Label(r.Name, _s.Title);
            if (r.IsGear)
            {
                GUILayout.Label($"{r.Slot} for {ClassNames(r)}", _s.Text);
                GUILayout.Label($"<color={Green}>{StatText(r.Stats)}</color>", _s.Text);
                int slots = Workshop.SlotsAt(crafter.Level);
                GUILayout.Space(6);
                GUILayout.Label($"Modifiers ({_chosen.Count} of {slots})", _s.Title);
                GUILayout.Label($"<color={Grey}>Optional. You can also add one later while a slot is open.</color>", _s.Small);
                foreach (var m in PrototypeCrafting.ModifiersFor(r.Slot.Value))
                {
                    bool on = _chosen.Contains(m.Id);
                    bool levelOk = crafter.Level >= m.MinCrafterLevel;
                    GUI.enabled = levelOk && crafter.Level >= r.MinCrafterLevel;
                    string cost = levelOk ? CostText(town, m.Cost) : $"<color={Grey}>needs level {m.MinCrafterLevel}</color>";
                    if (GUILayout.Button($"<b>{m.Prefix}</b>  {m.Effect}\n<size=11>{cost}</size>", on ? _s.TabSelected : _s.Tab, GUILayout.Height(40)))
                    {
                        if (on) _chosen.Remove(m.Id);
                        else
                        {
                            if (_chosen.Count >= slots) _chosen.RemoveAt(0); // picking another swaps the oldest out
                            _chosen.Add(m.Id);
                        }
                    }
                    GUI.enabled = true;
                }
            }
            else GUILayout.Label(r.Description + $" Makes {r.Amount}. Every battle also comes with free supplies: 1 tonic and 1 draught.", _s.Text);

            GUILayout.Space(8);
            GUILayout.Label("Cost:  " + CostText(town, Workshop.TotalCost(r, _chosen)), _s.Text);
            if (r.IsGear) GUILayout.Label($"<color={Grey}>{Workshop.MasterworkChance(crafter):0.#}% masterwork chance: better stats and an extra slot.</color>", _s.Small);
            var check = Workshop.Check(town, r, _chosen);
            GUI.enabled = check == CraftCheck.CanCraft;
            if (GUILayout.Button(check == CraftCheck.CanCraft ? $"Craft {r.Name}" : Reason(check), _s.BigButton, GUILayout.Height(44))) Craft(crafter, r);
            GUI.enabled = true;
        }

        private void Craft(CrafterRecord crafter, Recipe r)
        {
            var res = _ctl.Craft(r, _chosen.ToList());
            if (res == null) return;
            string name = crafter.Definition.Name;
            var parts = new List<string>
            {
                res.Gear != null
                    ? res.Gear.IsMasterwork ? $"<color={GoldHex}><b>Masterwork!</b></color> {res.Gear.Name} is in the armory with an open slot."
                        : $"{res.Gear.Name} is in the armory. Equip it at the Barracks."
                    : $"{res.ItemsMade} {r.Name}{(res.ItemsMade > 1 ? "s" : "")} added to your battle items.",
            };
            if (res.ExtraItem) parts.Add($"{name} poured one extra.");
            if (res.Refunded != null) parts.Add($"{name} saved 1 {PrototypeCrafting.Materials[res.Refunded].Name}.");
            if (res.LevelsGained > 0) parts.Add($"<b>{name} is now level {crafter.Level}!</b>");
            _flash = $"<color={Green}>{string.Join(" ", parts)}</color>";
            _chosen.Clear();
        }

        /// <summary>This crafter's finished gear, worn or spare: change modifiers here, break down spares.</summary>
        private void FinishedGear(TownState town, CrafterRecord crafter)
        {
            var all = _ctl.Party.Heroes.SelectMany(h => h.Gear.Values.Select(g => (item: g, hero: h)))
                .Concat(town.Armory.Select(g => (item: g, hero: (HeroRecord)null)))
                .Where(x => x.item.Recipe.CrafterId == crafter.Id).ToList();
            if (all.Count == 0) GUILayout.Label("Nothing yet. Finished pieces show up here, so you can change their modifiers.", _s.Hint);
            foreach (var (item, hero) in all)
            {
                GUILayout.BeginVertical(_s.NodeLocked);
                GearTitle(item);
                GUILayout.Label($"<color={Grey}>{(hero != null ? $"Worn by {hero.Name}" : "In the armory")}</color>", _s.Small);
                foreach (var id in item.Modifiers.ToList())
                {
                    var m = PrototypeCrafting.Modifiers[id];
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{m.Prefix}: {m.Effect}", _s.Small);
                    if (GUILayout.Button("Pull out", _s.Button, GUILayout.Width(74)))
                    {
                        _ctl.RemoveModifier(item, id);
                        _flash = $"{m.Prefix} pulled out. Its materials are lost, and the slot is open.";
                    }
                    GUILayout.EndHorizontal();
                }
                if (item.OpenSlots > 0)
                {
                    GUILayout.Label($"{item.OpenSlots} open slot{(item.OpenSlots > 1 ? "s" : "")}. Add:", _s.Small);
                    foreach (var m in PrototypeCrafting.ModifiersFor(item.Slot))
                    {
                        var check = Workshop.CheckAddModifier(town, item, m.Id);
                        if (check == CraftCheck.ModifierDoesNotFit || check == CraftCheck.CrafterLevelTooLow) continue;
                        GUI.enabled = check == CraftCheck.CanCraft;
                        if (GUILayout.Button($"{m.Effect}  <size=11>{CostText(town, m.Cost)}</size>", _s.Button))
                        {
                            int ups = _ctl.AddModifier(item, m.Id);
                            _flash = $"<color={Green}>Now it's the {item.Name}.{(ups > 0 ? $" <b>{crafter.Definition.Name} is now level {crafter.Level}!</b>" : "")}</color>";
                        }
                        GUI.enabled = true;
                    }
                }
                if (hero == null)
                {
                    bool sure = _confirmSalvage == item;
                    string value = string.Join(", ", Workshop.SalvageValue(item).Select(c => $"{c.amount} {PrototypeCrafting.Materials[c.material].Name}"));
                    if (GUILayout.Button(sure ? $"<color={Orange}>Click again to break it down</color>" : $"Break down for {value}", _s.Button))
                    {
                        if (sure)
                        {
                            _flash = $"{item.Name} broken down for {value}.";
                            _ctl.Salvage(item);
                            _confirmSalvage = null;
                        }
                        else _confirmSalvage = item;
                    }
                }
                GUILayout.EndVertical();
            }
        }

        // ---------- barracks ----------

        private void DrawBarracks(float width)
        {
            var party = _ctl.Party;
            var hero = party.Find(_heroId) ?? party.Heroes.First();
            Header("Barracks", "Gear works from the next battle on.");
            GUILayout.BeginHorizontal();
            foreach (var x in party.Heroes)
            {
                int p = PointsOf(x);
                var label = $"{x.Name}  <color={Grey}>Lv {x.Level} {PrototypeContent.Classes[x.ClassId].Name}</color>" +
                            (p > 0 ? $"  <color={Orange}><b>● {p}</b></color>" : "");
                if (GUILayout.Button(label, x == hero ? _s.TabSelected : _s.Tab, GUILayout.Height(34)))
                {
                    _heroId = x.Id;
                    _flash = null;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(_flash ?? " ", _s.Text);

            float col = (width - 60) / 3f;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(col));
            HeroStats(hero);
            GUILayout.EndVertical();
            GUILayout.Space(10);
            _gearScroll = GUILayout.BeginScrollView(_gearScroll);
            GUILayout.BeginHorizontal();
            foreach (var slot in new[] { GearSlot.Weapon, GearSlot.Armor })
            {
                GUILayout.BeginVertical(GUILayout.Width(col));
                GearColumn(party, hero, slot);
                GUILayout.EndVertical();
                GUILayout.Space(8);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndHorizontal();
        }

        private void HeroStats(HeroRecord h)
        {
            GUILayout.Label("Battle stats", _s.Title);
            UnitStats b = HeroFactory.BaseStats(h), g = HeroFactory.GearedStats(h), t = HeroFactory.BattleStats(h);
            void Row(string n, int x, int gear, int total)
            {
                string from = (gear != x ? $"  <color={GoldHex}>+{gear - x} gear</color>" : "") +
                              (total != gear ? $"  <color={Green}>+{total - gear} talents</color>" : "");
                GUILayout.Label($"{n}  <b>{total}</b>{from}", _s.Text);
            }
            Row("Max HP", b.MaxHp, g.MaxHp, t.MaxHp);
            Row("Max EP", b.MaxEp, g.MaxEp, t.MaxEp);
            Row("Strength", b.Strength, g.Strength, t.Strength);
            Row("Intellect", b.Intellect, g.Intellect, t.Intellect);
            Row("Spirit", b.Spirit, g.Spirit, t.Spirit);
            Row("Toughness", b.Toughness, g.Toughness, t.Toughness);
            Row("Agility", b.Agility, g.Agility, t.Agility);
            Row("Move", b.Move, g.Move, t.Move);
            Row("Jump", b.Jump, g.Jump, t.Jump);
            Row("Speed", b.Speed, g.Speed, t.Speed);
            GUILayout.Space(8);
            int p = PointsOf(h);
            if (GUILayout.Button(p > 0 ? $"<color={Orange}>●</color>  Spend {p} talent point{(p > 1 ? "s" : "")}" : "View talents",
                    _s.BigButton, GUILayout.Height(40)))
                _progression.OpenTalents(h.Id);
        }

        private void GearColumn(PartyProgress party, HeroRecord hero, GearSlot slot)
        {
            GUILayout.Label(slot.ToString(), _s.Title);
            hero.Gear.TryGetValue(slot, out var worn);
            GUILayout.BeginVertical(_s.NodeLearned);
            if (worn == null) GUILayout.Label($"<color={Grey}>Basic {slot.ToString().ToLowerInvariant()}, no bonuses</color>", _s.Text);
            else
            {
                GearTitle(worn);
                ModifierLines(worn);
                if (GUILayout.Button("Take off", _s.Button))
                {
                    _ctl.Unequip(hero, slot);
                    _flash = $"{worn.Name} went back to the armory.";
                }
            }
            GUILayout.EndVertical();

            var spare = party.Town.Armory.Where(g => g.Slot == slot && g.FitsClass(hero.ClassId)).ToList();
            GUILayout.Label(spare.Count > 0 ? "In the armory" : NothingHere(hero, slot), _s.Small);
            var now = HeroFactory.BattleStats(hero);
            foreach (var g in spare)
            {
                GUILayout.BeginVertical(_s.NodeLocked);
                GearTitle(g);
                ModifierLines(g);
                var change = Equipment.StatsWith(hero, g) - now;
                string text = StatText(change);
                GUILayout.Label($"If worn: {(text.Length > 0 ? text : "same stats")}", _s.Small);
                if (GUILayout.Button("Equip", _s.Button))
                {
                    _ctl.Equip(hero, g);
                    _flash = $"<color={Green}>{hero.Name} now has the {g.Name}.</color>";
                }
                GUILayout.EndVertical();
            }
        }

        private static string NothingHere(HeroRecord hero, GearSlot slot)
        {
            var r = PrototypeCrafting.Recipes.Values.First(x => x.Slot == slot && x.ClassIds.Contains(hero.ClassId));
            var c = PrototypeCrafting.Crafters[r.CrafterId];
            return $"<color={Grey}>Nothing spare for {hero.Name}. {c.Name} at the {c.Building} can make the {r.Name}.</color>";
        }

        // ---------- shared text ----------

        private void GearTitle(GearItem g)
        {
            GUILayout.Label($"<b>{(g.IsMasterwork ? $"<color={GoldHex}>{g.Name}</color>" : g.Name)}</b>", _s.Text);
            GUILayout.Label($"<color={Green}>{StatText(g.Stats)}</color>", _s.Small);
        }

        /// <summary>Modifier effects that aren't in the stat line, such as crit chance.</summary>
        private void ModifierLines(GearItem g)
        {
            foreach (var m in g.Modifiers.Select(id => PrototypeCrafting.Modifiers[id]).Where(m => m.Apply != null))
                GUILayout.Label($"<color={Green}>{m.Effect}</color>", _s.Small);
            if (g.OpenSlots > 0) GUILayout.Label($"<color={Grey}>{g.OpenSlots} open modifier slot{(g.OpenSlots > 1 ? "s" : "")}</color>", _s.Small);
        }

        private static string Reason(CraftCheck c)
        {
            switch (c)
            {
                case CraftCheck.CrafterLevelTooLow: return "Crafter level too low";
                case CraftCheck.NotEnoughMaterials: return "Not enough materials";
                case CraftCheck.NoOpenSlot: return "Too many modifiers";
                default: return "That modifier doesn't fit";
            }
        }

        /// <summary>"4 Iron (6), 1 Hide (0)" with what's in store in brackets, red when short.</summary>
        private static string CostText(TownState town, IEnumerable<(string material, int amount)> cost) =>
            string.Join(",  ", cost.Select(c =>
            {
                int have = town.MaterialCount(c.material);
                return $"<color={(have >= c.amount ? "#e6ebf2" : Red)}>{c.amount} {PrototypeCrafting.Materials[c.material].Name} (have {have})</color>";
            }));

        /// <summary>"+3 Str, +12 HP", skipping zeros.</summary>
        public static string StatText(UnitStats s)
        {
            var parts = new List<string>();
            void S(string n, int v)
            {
                if (v != 0) parts.Add($"{(v > 0 ? "+" : "")}{v} {n}");
            }
            S("HP", s.MaxHp);
            S("EP", s.MaxEp);
            S("Strength", s.Strength);
            S("Intellect", s.Intellect);
            S("Spirit", s.Spirit);
            S("Toughness", s.Toughness);
            S("Agility", s.Agility);
            S("Move", s.Move);
            S("Jump", s.Jump);
            S("Speed", s.Speed);
            return string.Join(", ", parts);
        }
    }
}
