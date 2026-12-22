using System.Collections.Generic;
using System.Linq;
using System.Text;
using EmberCovenant.Combat;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Progression;
using UnityEngine;
using Terrain = EmberCovenant.Combat.Terrain;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// The battle UI, drawn with Unity's immediate-mode GUI (OnGUI) so it needs no scene setup,
    /// prefabs or fonts. Placeholder for M0; a styled UI Toolkit version can replace it later.
    /// Reads state from <see cref="BattleController"/> and sends commands back to it.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        private const float ReferenceHeight = 820f;
        private const float LeftWidth = 330f;
        private const float RightWidth = 290f;

        private BattleController _ctl;
        private readonly List<FloatText> _floats = new List<FloatText>();
        private readonly List<Rect> _blockers = new List<Rect>();
        private readonly List<Rect> _pendingBlockers = new List<Rect>();
        private float _scale = 1f;
        private bool _showIntro = true;
        private bool _showEnd;
        private string _endTitle, _endBody;
        private Vector2 _logScroll;

        private readonly HudStyles _styles = new HudStyles();
        private ProgressionScreens _screens;
        private TownScreens _town;
        private bool _confirmStartOver;
        private GUIStyle _panel, _title, _text, _small, _hint, _button, _chip, _float, _label, _bigTitle;
        private Texture2D _chipHero, _chipEnemy, _chipNow, _barBack, _white;

        private struct FloatText
        {
            public Vector3 World;
            public string Text;
            public Color Color;
            public float Age;
        }

        public void Init(BattleController controller)
        {
            _ctl = controller;
            _screens = new ProgressionScreens(controller, _styles);
            _town = new TownScreens(controller, _styles, _screens, () =>
            {
                _ctl.LeaveTown();
                _showIntro = true;
            });
        }

        /// <summary>A building in town was clicked.</summary>
        public void VisitBuilding(TownBuilding building) => _town.Open(building.Place, building.CrafterId);

        private void ReturnToTown()
        {
            _showEnd = false;
            _confirmStartOver = false;
            _floats.Clear();
            _ctl.EnterTown();
        }

        public void Float(UnitView view, string text, Color color)
        {
            if (view == null) return;
            _floats.Add(new FloatText { World = view.HeadPoint, Text = text, Color = color, Age = 0 });
        }

        public void ShowEnd(BattleOutcome outcome, int turns, int heroesDown)
        {
            _showEnd = true;
            if (outcome == BattleOutcome.Victory)
            {
                _endTitle = "Victory";
                _endBody = $"{_ctl.Scenario.VictoryLine} after {turns} turns. " + (heroesDown > 0
                    ? $"{heroesDown} hero{(heroesDown > 1 ? "es" : "")} ended the battle as embers and are rekindled back in town."
                    : "Every hero is still standing.");
            }
            else
            {
                _endTitle = "Defeat";
                _endBody = "Every hero has fallen. You keep the XP but bring home no materials.";
            }
        }

        /// <summary>True when a screen point (pixels, origin bottom-left, as the Input System reports it) is over a panel.</summary>
        public bool IsPointerOverHud(Vector2 screenPos)
        {
            if (_screens != null && _screens.ShowTalents) return true;
            if (_ctl.InTown ? _town.IsPanelOpen : _showIntro || _showEnd) return true;
            var gui = new Vector2(screenPos.x, Screen.height - screenPos.y) / _scale;
            foreach (var r in _blockers) if (r.Contains(gui)) return true;
            return false;
        }

        private void Update()
        {
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                f.Age += Time.deltaTime;
                if (f.Age > 1.4f) _floats.RemoveAt(i);
                else _floats[i] = f;
            }
        }

        // ---------- drawing ----------

        private void OnGUI()
        {
            if (_ctl == null || _ctl.Battle == null) return;
            EnsureStyles();
            _scale = Mathf.Clamp(Screen.height / ReferenceHeight, 0.75f, 3f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1));
            float w = Screen.width / _scale, h = Screen.height / _scale;

            if (Event.current.type == EventType.Layout) _pendingBlockers.Clear();

            // Buttons can switch screens mid-event; finish this event on the screens it began with.
            bool inTown = _ctl.InTown, panel = _town.IsPanelOpen, talents = _screens.ShowTalents, intro = _showIntro, end = _showEnd;
            if (inTown)
            {
                if (!talents && !panel) _town.DrawTown(w, h, ToGui, BlockRect);
            }
            else
            {
                DrawWorldLabels();
                DrawTimeline(w);
                DrawLeftPanel();
                DrawRightPanel(w, h);
                DrawCornerButtons(w, h);
            }

            if (talents) _screens.DrawTalents(w, h);
            else if (inTown)
            {
                if (panel) _town.DrawPanel(w, h);
            }
            else if (intro) DrawIntro(w, h);
            else if (end) DrawEnd(w, h);

            if (Event.current.type == EventType.Repaint)
            {
                _blockers.Clear();
                _blockers.AddRange(_pendingBlockers);
                _pendingBlockers.Clear();
            }
        }

        /// <summary>Records the last GUILayout rect (offset by an area origin) as a click blocker.</summary>
        private void Block(Vector2 areaOrigin)
        {
            if (Event.current.type != EventType.Repaint) return;
            var r = GUILayoutUtility.GetLastRect();
            r.position += areaOrigin;
            _pendingBlockers.Add(r);
        }

        private void BlockRect(Rect r)
        {
            if (Event.current.type == EventType.Repaint) _pendingBlockers.Add(r);
        }

        private Vector2? ToGui(Vector3 world)
        {
            var cam = _ctl.Camera.Camera;
            var s = cam.WorldToScreenPoint(world);
            if (s.z < 0) return null;
            return new Vector2(s.x, Screen.height - s.y) / _scale;
        }

        private void DrawWorldLabels()
        {
            var hovered = _ctl.HoveredUnit;
            foreach (var u in _ctl.Battle.Units)
            {
                if (u.IsFaded) continue;
                var v = _ctl.ViewOf(u);
                if (v == null) continue;
                var p = ToGui(v.HeadPoint);
                if (!p.HasValue) continue;
                var c = p.Value;
                if (u.IsEmber)
                {
                    Shadowed(new Rect(c.x - 50, c.y - 20, 100, 18), $"{u.Name} ({u.EmberCountdown})", _label, Palette.Ember);
                    continue;
                }
                // HP bar
                var bar = new Rect(c.x - 22, c.y - 6, 44, 6);
                GUI.DrawTexture(bar, _barBack);
                var fill = new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * u.Hp / u.MaxHp, bar.height - 2);
                GUI.color = u.Team == Team.Heroes ? Palette.Heal : Palette.Damage;
                GUI.DrawTexture(fill, _white);
                GUI.color = Color.white;
                if (u == _ctl.Active || u == hovered)
                    Shadowed(new Rect(c.x - 60, c.y - 24, 120, 18), u.Name,
                        _label, u.Team == Team.Heroes ? Palette.AllyText : Palette.FoeText);
            }

            foreach (var f in _floats)
            {
                var p = ToGui(f.World);
                if (!p.HasValue) continue;
                var c = p.Value;
                float rise = f.Age * 28f;
                var col = f.Color;
                col.a = Mathf.Clamp01(1.6f - f.Age);
                Shadowed(new Rect(c.x - 80, c.y - 44 - rise, 160, 26), f.Text, _float, col);
            }
        }

        private static void Shadowed(Rect r, string text, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, color.a * 0.8f);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        private void DrawTimeline(float w)
        {
            var battle = _ctl.Battle;
            var current = _ctl.Turn != null && !_ctl.Turn.IsOver && _ctl.Active != null && !_ctl.Active.IsFaded ? _ctl.Active : null;
            var order = battle.Outcome == BattleOutcome.InProgress
                ? battle.PredictTurnOrder(10, current)
                : new List<BattleUnit>();
            var area = new Rect(8, 8, w - 16, 40);
            GUILayout.BeginArea(area);
            GUILayout.BeginHorizontal(_panel);
            GUILayout.Label("Turn order", _title, GUILayout.Width(86));
            for (int i = 0; i < order.Count; i++)
            {
                var u = order[i];
                var tex = i == 0 && current != null ? _chipNow : u.Team == Team.Heroes ? _chipHero : _chipEnemy;
                _chip.normal.background = tex;
                string label = u.IsEmber ? $"* {u.Name} ({u.EmberCountdown})" : u.Name;
                GUILayout.Label(label, _chip);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Block(area.position);
            GUILayout.EndArea();
        }

        private void DrawLeftPanel()
        {
            var origin = new Vector2(8, 56);
            GUILayout.BeginArea(new Rect(origin.x, origin.y, LeftWidth, 900));
            GUILayout.BeginVertical(_panel);

            var act = _ctl.Active;
            if (act != null && _ctl.Battle.Outcome == BattleOutcome.InProgress)
            {
                GUILayout.Label(act.Team == Team.Heroes ? "Your turn" : "Enemy turn", _title);
                UnitCard(act);
            }
            else GUILayout.Label(_ctl.Battle.Outcome != BattleOutcome.InProgress ? "Battle over" : "Waiting", _title);

            GUILayout.Space(4);
            GUILayout.Label(Hint(), _hint);

            if (_ctl.IsPlayerTurn && !_ctl.Busy)
            {
                GUILayout.Space(4);
                switch (_ctl.Mode)
                {
                    case PlayerMode.Menu: DrawMenu(act); break;
                    case PlayerMode.Move:
                        if (GUILayout.Button("Back", _button)) _ctl.Back();
                        break;
                    case PlayerMode.Facing:
                        if (GUILayout.Button($"Keep facing {BattleText.FacingName(act.Facing)} and end turn", _button))
                            _ctl.EndTurnKeepingFacing();
                        if ((!_ctl.Turn.HasActed || !_ctl.Turn.HasMoved) && GUILayout.Button("Back", _button)) _ctl.Back();
                        break;
                    case PlayerMode.Target: DrawPreview(act); break;
                }
            }
            GUILayout.EndVertical();
            Block(origin);
            GUILayout.EndArea();
        }

        private string Hint()
        {
            var act = _ctl.Active;
            if (_ctl.Battle.Outcome != BattleOutcome.InProgress) return "Battle over.";
            if (!_ctl.IsPlayerTurn) return act != null && act.Team == Team.Enemies ? $"{act.Name} is acting..." : "";
            switch (_ctl.Mode)
            {
                case PlayerMode.Menu: return "Move and act once each, in either order. Click your unit to move.";
                case PlayerMode.Move: return "Click a blue tile to move. Esc or Back to cancel.";
                case PlayerMode.Target: return "Click a highlighted target to preview, then Confirm (or click it again).";
                case PlayerMode.Facing: return "Click a gold tile or use the arrow keys to choose a facing and end the turn.";
                default: return "";
            }
        }

        private void DrawMenu(BattleUnit u)
        {
            var turn = _ctl.Turn;
            GUILayout.BeginHorizontal();
            GUI.enabled = turn.CanMove;
            if (GUILayout.Button("Move", _button)) _ctl.SetMode(PlayerMode.Move);
            GUI.enabled = true;
            if (turn.CanUndoMove)
            {
                if (GUILayout.Button("Undo move", _button)) _ctl.UndoMove();
            }
            else if (GUILayout.Button(turn.HasActed ? "End turn" : "Wait (-25% delay)", _button)) _ctl.WaitOrEndTurn();
            GUILayout.EndHorizontal();

            foreach (var id in PrototypeContent.HeroActions(u))
            {
                var ab = _ctl.Battle.Ability(id);
                if (id == PrototypeContent.Firepot && !_ctl.Battle.CanUse(u, ab)) continue; // only listed when you brought some
                var label = new StringBuilder(ab.Name);
                int ep = _ctl.Battle.EpCostFor(u, ab), delay = _ctl.Battle.DelayFor(u, ab);
                if (ep > 0) label.Append($"  -  {ep} EP");
                if (ab.ItemId != null)
                    label.Append($"  x{(_ctl.Battle.Bag.TryGetValue(ab.ItemId, out var n) ? n : 0)}");
                if (delay > 0) label.Append($"  (+{delay} delay)");
                label.Append($"\n<size=11><color=#aab4c4>{BattleText.Range(ab, _ctl.Battle.MaxRangeFor(u, ab))}</color></size>");
                GUI.enabled = _ctl.CanChoose(id);
                if (GUILayout.Button(label.ToString(), _button)) _ctl.SetMode(PlayerMode.Target, id);
                GUI.enabled = true;
            }
            if (turn.CanUndoMove && GUILayout.Button("Wait (-25% delay)", _button)) _ctl.WaitOrEndTurn();
        }

        private void DrawPreview(BattleUnit u)
        {
            var battle = _ctl.Battle;
            var ab = battle.Ability(_ctl.SelectedAbility);
            int delay = battle.DelayFor(u, ab);
            GUILayout.Label(ab.Name + (delay > 0 ? $"   <color=#ffd25a>+{delay} delay</color>" : ""), _title);
            GUILayout.Label(BattleText.Range(ab, battle.MaxRangeFor(u, ab)), _small);
            if (ab.Target != TargetKind.Self)
                GUILayout.Label("<color=#a8dcff>Pale blue</color>: in range   <color=#ff9a3d>Orange</color>: valid target   " +
                                "<color=#b08cc8>Dark purple</color>: blocked (line of sight or height)", _small);
            var t = _ctl.PreviewTile;
            if (!t.HasValue)
            {
                var reason = _ctl.HoverBlockReason();
                if (reason != null) GUILayout.Label($"<color=#ff9a8a>{reason}</color>", _text);
                GUILayout.Label(_ctl.HasValidTargets
                    ? "Pick a target in the bright orange area."
                    : "No valid targets in range from here. Move closer or pick another action.", _hint);
                if (GUILayout.Button("Cancel", _button)) _ctl.Back();
                return;
            }

            var targets = battle.AffectedUnits(u, ab, t.Value);
            if (targets.Count == 0) GUILayout.Label("No units in the area.", _hint);
            foreach (var d in targets) GUILayout.Label(PreviewLine(u, ab, d), _text);

            GUILayout.BeginHorizontal();
            GUI.enabled = _ctl.SelectedTarget.HasValue;
            if (GUILayout.Button(_ctl.SelectedTarget.HasValue ? "Confirm" : "Click to select", _button)) _ctl.Confirm();
            GUI.enabled = true;
            if (GUILayout.Button("Cancel", _button)) _ctl.Back();
            GUILayout.EndHorizontal();
        }

        private string PreviewLine(BattleUnit u, AbilityDefinition ab, BattleUnit d)
        {
            var battle = _ctl.Battle;
            if (ab.Kind == AbilityKind.Guard)
                return $"<b>{d.Name}</b>: -{Mathf.RoundToInt((float)(1 - CombatMath.GuardMultiplier(d)) * 100)}% damage taken and no flank bonus until next turn.";
            var o = CombatMath.Preview(battle.Map, u, ab, d);
            if (ab.Kind == AbilityKind.Revive) return $"<b>{d.Name}</b> returns with <b>{o.MinAmount}</b> HP";
            if (ab.Kind == AbilityKind.Heal) return $"<b>{d.Name}</b> heals <b>{o.MinAmount}-{o.MaxAmount}</b> HP ({d.Hp}/{d.MaxHp})";

            bool ally = !d.IsEnemyOf(u);
            var sb = new StringBuilder();
            sb.Append($"<b><color={(ally ? Palette.ToHtml(Palette.AllyText) : Palette.ToHtml(Palette.FoeText))}>{d.Name}{(ally ? " (ally!)" : "")}</color></b>");
            if (o.Direction != AttackDirection.Front) sb.Append($"  [{(o.Direction == AttackDirection.Back ? "Back" : "Side")}]");
            if (ab.IsMelee && o.HeightDifference != 0)
            {
                int pct = Mathf.Clamp(o.HeightDifference, -CombatMath.MaxHeightBonusLevels, CombatMath.MaxHeightBonusLevels) * 10;
                sb.Append($"  [{(o.HeightDifference > 0 ? "High" : "Low")} ground {(pct > 0 ? "+" : "")}{pct}%]");
            }
            if (battle.Map.TerrainAt(d.Position) == Terrain.TallGrass && ab.Kind == AbilityKind.Physical) sb.Append("  [Grass -20 hit]");
            if (d.IsGuarding) sb.Append("  [Shield Wall]");
            sb.Append($"\n<size=18><b>{o.HitChance}%</b></size> hit  -  <b>{o.MinAmount}-{o.MaxAmount}</b> dmg  -  {o.CritChance}% crit  -  HP {d.Hp}/{d.MaxHp}");
            if (o.MinAmount >= d.Hp) sb.Append("  <color=#ffd25a><b>KO</b></color>");
            var c = battle.CounterPreview(u, ab, d);
            if (c.HasValue)
            {
                var basic = battle.Ability(d.Class.Abilities[0]);
                sb.Append($"\n<color={Palette.ToHtml(Palette.FoeText)}>Counter: {basic.Name}, {c.Value.HitChance}% for {c.Value.MinAmount}-{c.Value.MaxAmount}</color>");
            }
            return sb.ToString();
        }

        private void UnitCard(BattleUnit u)
        {
            var map = _ctl.Battle.Map;
            var nameColor = u.Team == Team.Heroes ? Palette.AllyText : Palette.FoeText;
            var record = u.HeroId != null ? _ctl.Party.Find(u.HeroId) : null;
            string level = record != null ? $"Lv {record.Level} " : "";
            GUILayout.Label($"<b><color={Palette.ToHtml(nameColor)}>{u.Name}</color></b>  <color=#aab4c4>{level}{u.Class.Name}, facing {BattleText.FacingName(u.Facing)}" +
                            $"{(u.IsGuarding ? ", Shield Wall" : "")}{(u.IsEmber ? $", ember ({u.EmberCountdown} turns left)" : "")}</color>", _text);
            Bar("HP", u.Hp, u.MaxHp, Palette.Heal);
            if (u.MaxEp > 0) Bar("EP", u.Ep, u.MaxEp, Palette.Ember);
            var c = u.Stats;
            GUILayout.Label($"Str {c.Strength}  Int {c.Intellect}  Spi {c.Spirit}  Tou {c.Toughness}  Agi {c.Agility}\n" +
                            $"Spd {c.Speed}  Move {c.Move}  Jump {c.Jump}  CT {u.Ct}", _small);
            GUILayout.Label($"On {BattleText.TerrainName(map.TerrainAt(u.Position))}, height {map.HeightAt(u.Position)}", _small);
        }

        private void Bar(string label, int value, int max, Color color) => _styles.Bar(label, value, max, color);

        private void DrawRightPanel(float w, float h)
        {
            var origin = new Vector2(w - RightWidth - 8, 56);
            GUILayout.BeginArea(new Rect(origin.x, origin.y, RightWidth, h - 56 - 64));
            GUILayout.BeginVertical(_panel);
            GUILayout.Label("Inspect", _title);
            var hovered = _ctl.HoveredUnit;
            if (hovered != null) UnitCard(hovered);
            else GUILayout.Label("Hover a unit to see its stats.", _hint);
            GUILayout.EndVertical();
            Block(origin);

            GUILayout.Space(8);
            GUILayout.BeginVertical(_panel, GUILayout.Height(Mathf.Min(260, h * 0.35f)));
            GUILayout.Label("Battle log", _title);
            _logScroll = GUILayout.BeginScrollView(_logScroll);
            foreach (var line in _ctl.Log) GUILayout.Label(line, _small);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            Block(origin);
            GUILayout.EndArea();
        }

        private void DrawCornerButtons(float w, float h)
        {
            bool autoWin = BattleController.DevTools && _ctl.Started && _ctl.Battle.Outcome == BattleOutcome.InProgress;
            float width = autoWin ? 560 : 430;
            var r = new Rect(w - 8 - width, h - 52, width, 44);
            BlockRect(r);
            GUILayout.BeginArea(r);
            GUILayout.BeginHorizontal();
            if (autoWin && GUILayout.Button("<color=#ffa646>Test: Auto win</color>", _button)) _ctl.AutoWin();
            if (GUILayout.Button("<  Rotate (Q)", _button)) _ctl.Camera.Rotate(-1);
            if (GUILayout.Button("Rotate (E)  >", _button)) _ctl.Camera.Rotate(1);
            if (GUILayout.Button(_ctl.FastEnemies ? "Fast enemies: on" : "Fast enemies: off", _button))
                _ctl.FastEnemies = !_ctl.FastEnemies;
            if (GUILayout.Button("Help", _button)) _showIntro = true;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawIntro(float w, float h)
        {
            var r = new Rect((w - 600) / 2, (h - 680) / 2, 600, 680);
            GUILayout.BeginArea(r, _panel);
            GUILayout.Label(_ctl.Scenario.Title, _bigTitle);
            DrawScenarioPicker();
            GUILayout.Label(
                "Turn order runs on a charge-time timeline (top bar). " +
                "On a hero's turn, move and act once each in either order, then pick a facing.\n\n" +
                "- Click your unit (or Move) to see where it can go. Water costs 2 move; climbing is limited by Jump. " +
                "Walls, fences, trees and deep water block the way; arrows and spells fly over fences and water.\n" +
                "- Pick an ability, click a target to preview hit chance and damage, then Confirm.\n" +
                "- Attacks from the side or behind hit more often. Melee gains damage from high ground.\n" +
                "- Fallen heroes become embers. Rekindle them within 3 of their turns or they leave the battle.\n" +
                "- Q / E or the buttons rotate the camera. Mouse wheel zooms. Esc goes back.\n" +
                "- After the battle, heroes earn XP, level up and get talent points. Beaten enemies leave materials for your crafters.", _text);
            GUILayout.Space(8);
            DrawPartySummary();
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (!_ctl.Started && GUILayout.Button("Back to Lanternfall", _button, GUILayout.Width(180), GUILayout.Height(40))) ReturnToTown();
            if (GUILayout.Button(_ctl.Started ? "Back to battle" : "Start battle", _styles.BigButton, GUILayout.Height(40)))
            {
                _showIntro = false;
                _ctl.Begin();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>Battlefield buttons (only before the battle starts) and the chosen one's description.</summary>
        private void DrawScenarioPicker()
        {
            if (!_ctl.Started)
            {
                GUILayout.BeginHorizontal();
                foreach (var s in PrototypeScenarios.All)
                {
                    string label = s == _ctl.Scenario ? $"<color=#ffd25a><b>● {s.Name}</b></color>" : s.Name;
                    if (GUILayout.Button(label, _button, GUILayout.Height(34))) _ctl.SelectScenario(s);
                }
                GUILayout.EndHorizontal();
            }
            int foes = _ctl.Battle.Units.Count(u => u.Team == Team.Enemies);
            GUILayout.Label($"{_ctl.Scenario.Blurb} <color=#aab4c4>({foes} Ashborne)</color>", _text);
            GUILayout.Space(4);
        }

        private void DrawEnd(float w, float h)
        {
            _screens.DrawResults(w, h, _endTitle, _endBody, _ctl.LastReport, () =>
            {
                _showEnd = false;
                _floats.Clear();
                _ctl.PlayAgain();
            }, ReturnToTown);
        }

        /// <summary>The intro panel's party section: levels, points to spend, talents and start over.</summary>
        private void DrawPartySummary()
        {
            var party = _ctl.Party;
            GUILayout.Label("Your party", _title);
            if (_ctl.SaveNotice != null) GUILayout.Label($"<color=#ff9a8a>{_ctl.SaveNotice}</color>", _small);
            var sb = new StringBuilder();
            foreach (var h in party.Heroes)
            {
                int p = TalentRules.PointsAvailable(h, PrototypeTalents.TreeFor(h.ClassId));
                sb.Append($"{h.Name} <color=#aab4c4>Lv {h.Level} {PrototypeContent.Classes[h.ClassId].Name}</color>");
                if (p > 0) sb.Append($" <color=#ffa646><b>● {p}</b></color>");
                sb.Append("     ");
            }
            GUILayout.Label(sb.ToString(), _text);
            GUILayout.Label(party.BattlesFought == 0
                ? "<color=#8a93a3>New party. Win (or lose) a battle to earn XP.</color>"
                : $"<color=#8a93a3>Battles fought: {party.BattlesFought}, won: {party.Victories}. Orange dots are talent points to spend.</color>", _small);
            if (!_ctl.Started)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Party and talents", _button, GUILayout.Height(32))) _screens.OpenTalents();
                if (party.BattlesFought > 0 || party.Heroes.Any(x => x.Level > 1 || x.Talents.Count > 0))
                {
                    if (GUILayout.Button(_confirmStartOver ? "<color=#ffa646>Click again: delete the save</color>" : "Start over (level 1)",
                            _button, GUILayout.Height(32)))
                    {
                        if (_confirmStartOver) _ctl.StartOver();
                        _confirmStartOver = !_confirmStartOver;
                    }
                }
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label("<color=#8a93a3>Talents can be changed in town or on the results screen.</color>", _small);
        }

        // ---------- styles ----------

        private void EnsureStyles()
        {
            if (_styles.Ready) return;
            _styles.Build();
            _panel = _styles.Panel;
            _title = _styles.Title;
            _text = _styles.Text;
            _small = _styles.Small;
            _hint = _styles.Hint;
            _button = _styles.Button;
            _chip = _styles.Chip;
            _float = _styles.Float;
            _label = _styles.Label;
            _bigTitle = _styles.BigTitle;
            _chipHero = _styles.ChipHero;
            _chipEnemy = _styles.ChipEnemy;
            _chipNow = _styles.ChipNow;
            _barBack = _styles.BarBack;
            _white = _styles.White;
        }
    }
}
