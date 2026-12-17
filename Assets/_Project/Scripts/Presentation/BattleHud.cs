using System.Collections.Generic;
using System.Linq;
using System.Text;
using EmberCovenant.Combat;
using EmberCovenant.Combat.Content;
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

        private GUIStyle _panel, _title, _text, _small, _hint, _button, _chip, _float, _label, _bigTitle;
        private Texture2D _panelTex, _chipHero, _chipEnemy, _chipNow, _barBack, _white;

        private struct FloatText
        {
            public Vector3 World;
            public string Text;
            public Color Color;
            public float Age;
        }

        public void Init(BattleController controller) => _ctl = controller;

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
                _endBody = $"The ford is held after {turns} turns. " + (heroesDown > 0
                    ? $"{heroesDown} hero{(heroesDown > 1 ? "es" : "")} ended the battle as embers and would need rekindling in town."
                    : "Every hero is still standing.");
            }
            else
            {
                _endTitle = "Defeat";
                _endBody = "Every hero has fallen. In the full game you would retry or return to Lanternfall, keeping XP but no loot.";
            }
        }

        /// <summary>True when a screen point (pixels, origin bottom-left, as the Input System reports it) is over a panel.</summary>
        public bool IsPointerOverHud(Vector2 screenPos)
        {
            if (_showIntro || _showEnd) return true;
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

            DrawWorldLabels();
            DrawTimeline(w);
            DrawLeftPanel();
            DrawRightPanel(w, h);
            DrawCornerButtons(w, h);

            if (_showIntro) DrawIntro(w, h);
            if (_showEnd) DrawEnd(w, h);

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
                var label = new StringBuilder(ab.Name);
                if (ab.EpCost > 0) label.Append($"  -  {ab.EpCost} EP");
                if (ab.ItemId != null)
                    label.Append($"  x{(_ctl.Battle.Bag.TryGetValue(ab.ItemId, out var n) ? n : 0)}");
                if (ab.Delay > 0) label.Append($"  (+{ab.Delay} delay)");
                label.Append($"\n<size=11><color=#aab4c4>{BattleText.Range(ab)}</color></size>");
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
            GUILayout.Label(ab.Name + (ab.Delay > 0 ? $"   <color=#ffd25a>+{ab.Delay} delay</color>" : ""), _title);
            GUILayout.Label(BattleText.Range(ab), _small);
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
            if (ab.Kind == AbilityKind.Guard) return $"<b>{d.Name}</b>: -40% damage taken and no flank bonus until next turn.";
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
            GUILayout.Label($"<b><color={Palette.ToHtml(nameColor)}>{u.Name}</color></b>  <color=#aab4c4>{u.Class.Name}, facing {BattleText.FacingName(u.Facing)}" +
                            $"{(u.IsGuarding ? ", Shield Wall" : "")}{(u.IsEmber ? $", ember ({u.EmberCountdown} turns left)" : "")}</color>", _text);
            Bar("HP", u.Hp, u.MaxHp, Palette.Heal);
            if (u.MaxEp > 0) Bar("EP", u.Ep, u.MaxEp, Palette.Ember);
            var c = u.Class;
            GUILayout.Label($"Str {c.Strength}  Int {c.Intellect}  Spi {c.Spirit}  Tou {c.Toughness}  Agi {c.Agility}\n" +
                            $"Spd {c.Speed}  Move {c.Move}  Jump {c.Jump}  CT {u.Ct}", _small);
            GUILayout.Label($"On {BattleText.TerrainName(map.TerrainAt(u.Position))}, height {map.HeightAt(u.Position)}", _small);
        }

        private void Bar(string label, int value, int max, Color color)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _small, GUILayout.Width(24));
            var r = GUILayoutUtility.GetRect(100, 12, GUILayout.ExpandWidth(true));
            r.y += 4;
            r.height = 9;
            GUI.DrawTexture(r, _barBack);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(max > 0 ? (float)value / max : 0), r.height - 2), _white);
            GUI.color = Color.white;
            GUILayout.Label($"{value}/{max}", _small, GUILayout.Width(60));
            GUILayout.EndHorizontal();
        }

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
            var r = new Rect(w - 8 - 430, h - 52, 430, 44);
            BlockRect(r);
            GUILayout.BeginArea(r);
            GUILayout.BeginHorizontal();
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
            var r = new Rect((w - 520) / 2, (h - 420) / 2, 520, 420);
            GUILayout.BeginArea(r, _panel);
            GUILayout.Label("Skirmish at Saltmarsh Ford", _bigTitle);
            GUILayout.Label(
                "Four heroes must rout five Ashborne at the river ford. Turn order runs on a charge-time timeline (top bar). " +
                "On a hero's turn, move and act once each in either order, then pick a facing.\n\n" +
                "- Click your unit (or Move) to see where it can go. Water costs 2 move; climbing is limited by Jump.\n" +
                "- Pick an ability, click a target to preview hit chance and damage, then Confirm.\n" +
                "- Attacks from the side or behind hit more often. Melee gains damage from high ground.\n" +
                "- Fallen heroes become embers. Rekindle them within 3 of their turns or they leave the battle.\n" +
                "- Q / E or the buttons rotate the camera. Mouse wheel zooms. Esc goes back.", _text);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_ctl.Started ? "Back to battle" : "Start battle", _button, GUILayout.Height(40)))
            {
                _showIntro = false;
                _ctl.Begin();
            }
            GUILayout.EndArea();
        }

        private void DrawEnd(float w, float h)
        {
            var r = new Rect((w - 440) / 2, (h - 220) / 2, 440, 220);
            GUILayout.BeginArea(r, _panel);
            GUILayout.Label(_endTitle, _bigTitle);
            GUILayout.Label(_endBody, _text);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Play again", _button, GUILayout.Height(40)))
            {
                _showEnd = false;
                _floats.Clear();
                _ctl.Restart();
            }
            GUILayout.EndArea();
        }

        // ---------- styles ----------

        private void EnsureStyles()
        {
            if (_panel != null && _panelTex != null) return;
            _panelTex = Solid(new Color(0.08f, 0.1f, 0.14f, 0.88f));
            _chipHero = Solid(new Color(0.16f, 0.32f, 0.5f, 1f));
            _chipEnemy = Solid(new Color(0.48f, 0.18f, 0.16f, 1f));
            _chipNow = Solid(new Color(0.7f, 0.55f, 0.15f, 1f));
            _barBack = Solid(new Color(0, 0, 0, 0.65f));
            _white = Solid(Color.white);

            _panel = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 10),
                margin = new RectOffset(0, 0, 0, 0),
                alignment = TextAnchor.UpperLeft,
            };
            _panel.normal.background = _panelTex;

            _text = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, richText = true };
            _text.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
            _small = new GUIStyle(_text) { fontSize = 11 };
            _small.normal.textColor = new Color(0.78f, 0.82f, 0.88f);
            _hint = new GUIStyle(_text) { fontSize = 12, fontStyle = FontStyle.Italic };
            _hint.normal.textColor = new Color(0.7f, 0.76f, 0.85f);
            _title = new GUIStyle(_text) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = false };
            _title.normal.textColor = Palette.Gold;
            _bigTitle = new GUIStyle(_title) { fontSize = 24 };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13, richText = true, padding = new RectOffset(8, 8, 6, 6) };
            _chip = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                padding = new RectOffset(6, 6, 3, 3),
                margin = new RectOffset(2, 2, 2, 2),
                alignment = TextAnchor.MiddleCenter,
            };
            _chip.normal.textColor = Color.white;
            _float = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
