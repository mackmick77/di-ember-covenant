using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Crafting;
using EmberCovenant.Combat.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmberCovenant.Presentation
{
    /// <summary>What the player is doing during a hero's turn.</summary>
    public enum PlayerMode
    {
        /// <summary>Not the player's turn (enemy acting, animating, intro or battle over).</summary>
        None,
        /// <summary>Choosing between move, an ability, wait or undo.</summary>
        Menu,
        /// <summary>Picking a blue tile to move to.</summary>
        Move,
        /// <summary>Picking a target for <see cref="BattleController.SelectedAbility"/>.</summary>
        Target,
        /// <summary>Picking the facing that ends the turn.</summary>
        Facing,
    }

    /// <summary>
    /// Runs the game between two places: Lanternfall (the base) and one battle at a time. For a battle:
    /// the timeline loop, the player's turn state machine, enemy turns and the
    /// animations between them. All rules live in <see cref="Battle"/> and <see cref="Turn"/>;
    /// this class only decides what to ask the core and what to show.
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        private const int MaxLogLines = 40;

        private readonly IRandom _rng = new SystemRandom();
        private readonly Dictionary<BattleUnit, UnitView> _views = new Dictionary<BattleUnit, UnitView>();
        private readonly List<string> _log = new List<string>();
        private readonly List<GridPos> _validTargets = new List<GridPos>();
        private readonly List<GridPos> _rangeTiles = new List<GridPos>();
        private readonly List<GridPos> _blockedTiles = new List<GridPos>();
        private BoardView _board;
        private Transform _unitRoot;
        private BattleCamera _camera;
        private BattleHud _hud;
        private int _generation;
        private GridPos? _lastHover;

        public Battle Battle { get; private set; }
        /// <summary>The battlefield being fought on (picked on the intro panel).</summary>
        public Scenario Scenario { get; private set; } = PrototypeScenarios.SaltmarshFord;
        /// <summary>The unit whose turn it is, or null between turns.</summary>
        public BattleUnit Active { get; private set; }
        public Turn Turn { get; private set; }
        public PlayerMode Mode { get; private set; }
        public string SelectedAbility { get; private set; }
        /// <summary>The target tile picked in <see cref="PlayerMode.Target"/>, waiting for Confirm.</summary>
        public GridPos? SelectedTarget { get; private set; }
        /// <summary>The tile under the pointer, if any.</summary>
        public GridPos? Hover { get; private set; }
        /// <summary>True while an animation plays; input is ignored.</summary>
        public bool Busy { get; private set; }
        public bool Started { get; private set; }
        public bool FastEnemies { get; set; }
        public IReadOnlyList<string> Log => _log;
        public BattleCamera Camera => _camera;
        public Dictionary<GridPos, PathNode> Reach { get; private set; }

        /// <summary>The player is in Lanternfall; the battlefield is hidden.</summary>
        public bool InTown { get; private set; }
        public TownView Town { get; private set; }
        /// <summary>The building under the pointer while in town, if any.</summary>
        public TownBuilding HoveredBuilding { get; private set; }

        /// <summary>The saved game: heroes (levels, talents, gear) and the town. Loaded once, saved after every change.</summary>
        public PartyProgress Party { get; private set; }
        /// <summary>XP and level-ups from the last finished battle, for the results screen.</summary>
        public BattleReport LastReport { get; private set; }
        /// <summary>Materials brought home from the last finished battle.</summary>
        public IReadOnlyList<(string material, int amount)> LastLoot { get; private set; } = new List<(string, int)>();
        /// <summary>A problem with the save file worth telling the player about, or null.</summary>
        public string SaveNotice { get; private set; }

        public void Init(BattleCamera cam, BattleHud hud)
        {
            _camera = cam;
            _hud = hud;
            Party = ProgressStore.Load(out var notice);
            SaveNotice = notice;
            Town = TownView.Create(transform);
            InTown = true;
            NewBattle();
        }

        // ---------- setup ----------

        private void NewBattle()
        {
            if (_board != null) Destroy(_board.gameObject);
            if (_unitRoot != null) Destroy(_unitRoot.gameObject);
            _views.Clear();
            _log.Clear();

            Battle = Scenario.CreateBattle(Party);
            LastReport = null;

            _board = new GameObject("Board").AddComponent<BoardView>();
            _board.transform.SetParent(transform, false);
            _board.Build(Battle.Map);

            _unitRoot = new GameObject("Units").transform;
            _unitRoot.SetParent(transform, false);
            foreach (var u in Battle.Units) _views[u] = UnitView.Create(u, _board, _unitRoot);

            ShowPlace();
            Active = null;
            Turn = null;
            Mode = PlayerMode.None;
            SelectedAbility = null;
            SelectedTarget = null;
            Busy = false;
            AddLog($"{Scenario.Title}. Rout the Ashborne!");
        }

        /// <summary>Shows the town or the battlefield, whichever the player is at, and points the camera at it.</summary>
        private void ShowPlace()
        {
            Town.gameObject.SetActive(InTown);
            _board.gameObject.SetActive(!InTown);
            _unitRoot.gameObject.SetActive(!InTown);
            HoveredBuilding = null;
            if (InTown) _camera.Focus(Town.Center, 8.4f);
            else _camera.Focus(_board.Center, 7.5f);
        }

        /// <summary>From the results screen or the intro panel: back to Lanternfall.</summary>
        public void EnterTown()
        {
            StopAllCoroutines();
            _generation++;
            Started = false;
            InTown = true;
            NewBattle();
        }

        /// <summary>Out to the battlefield, with the party's current gear and items. The intro panel starts the battle.</summary>
        public void LeaveTown()
        {
            if (!InTown) return;
            InTown = false;
            NewBattle();
        }

        /// <summary>Starts the battle loop (from the intro panel).</summary>
        public void Begin()
        {
            if (Started) return;
            Started = true;
            StartCoroutine(RunBattle(++_generation));
        }

        /// <summary>Throws the battle away and starts a fresh one.</summary>
        public void Restart()
        {
            StopAllCoroutines();
            _generation++;
            NewBattle();
            Started = true;
            StartCoroutine(RunBattle(_generation));
        }

        /// <summary>"Fight again" on the results screen: a fresh battle with the party's new levels and talents.</summary>
        public void PlayAgain() => Restart();

        /// <summary>Before the battle starts, switches to another battlefield.</summary>
        public void SelectScenario(Scenario scenario)
        {
            if (Started || scenario == null || scenario == Scenario) return;
            Scenario = scenario;
            NewBattle();
        }

        /// <summary>Before the battle starts, rebuilds it so talent or level changes show up at once.</summary>
        public void ApplyPartyToNewBattle()
        {
            if (!Started) NewBattle();
        }

        // ---------- progression (called by the progression screens) ----------

        public void LearnTalent(HeroRecord hero, TalentNode node)
        {
            if (TalentRules.Check(hero, node) != TalentCheck.CanLearn) return;
            TalentRules.Learn(hero, node);
            SaveParty();
        }

        public void ResetTalents(HeroRecord hero)
        {
            TalentRules.Reset(hero, PrototypeTalents.TreeFor(hero.ClassId));
            SaveParty();
        }

        // ---------- town (called by the town screens) ----------

        /// <summary>Crafts and saves. Null if the crafter can't make it right now.</summary>
        public CraftResult Craft(Recipe recipe, IReadOnlyList<string> modifierIds)
        {
            if (Workshop.Check(Party.Town, recipe, modifierIds) != CraftCheck.CanCraft) return null;
            var result = Workshop.Craft(Party.Town, recipe, _rng, modifierIds);
            SaveParty();
            return result;
        }

        /// <summary>Adds a modifier to finished gear. Returns the crafter levels gained.</summary>
        public int AddModifier(GearItem item, string modifierId)
        {
            if (Workshop.CheckAddModifier(Party.Town, item, modifierId) != CraftCheck.CanCraft) return 0;
            int levels = Workshop.AddModifier(Party.Town, item, modifierId);
            SaveParty();
            return levels;
        }

        public void RemoveModifier(GearItem item, string modifierId)
        {
            Workshop.RemoveModifier(item, modifierId);
            SaveParty();
        }

        public void Salvage(GearItem item)
        {
            Workshop.Salvage(Party.Town, item);
            SaveParty();
        }

        public void Equip(HeroRecord hero, GearItem item)
        {
            Equipment.Equip(Party, hero, item);
            SaveParty();
        }

        public void Unequip(HeroRecord hero, GearSlot slot)
        {
            Equipment.Unequip(Party, hero, slot);
            SaveParty();
        }

        /// <summary>Testing aid: some of every material.</summary>
        public void DevGiveMaterials(int amount)
        {
            foreach (var id in PrototypeCrafting.Materials.Keys) Party.Town.AddMaterial(id, amount);
            SaveParty();
        }

        /// <summary>Show testing tools (Auto win, +XP): in the Editor and in development builds only.</summary>
        public static bool DevTools => Application.isEditor || Debug.isDebugBuild;

        /// <summary>
        /// Testing aid: every enemy crumbles and the battle ends in victory, with XP and the results
        /// screen as usual. Works at any point, even mid-animation.
        /// </summary>
        public void AutoWin()
        {
            if (!Started || Battle.Outcome != BattleOutcome.InProgress) return;
            StopAllCoroutines();
            int generation = ++_generation;
            Battle.ForceVictory();
            foreach (var v in _views.Values) v.StopAnimating();
            AddLog("Test: Auto win. Every enemy crumbles.");
            StartCoroutine(EndBattle(generation));
        }

        /// <summary>Editor testing aid: gives every hero XP without fighting.</summary>
        public void DevGiveXp(int xp)
        {
            foreach (var h in Party.Heroes) Leveling.GainXp(h, xp);
            SaveParty();
        }

        /// <summary>Deletes the save and starts a level 1 party (from the intro panel).</summary>
        public void StartOver()
        {
            ProgressStore.Delete();
            Party = PartyProgress.NewGame();
            SaveNotice = null;
            StopAllCoroutines();
            _generation++;
            Started = false;
            NewBattle();
        }

        private void SaveParty()
        {
            try
            {
                ProgressStore.Save(Party);
            }
            catch (System.Exception e)
            {
                SaveNotice = "Couldn't save progress: " + e.Message;
                Debug.LogError("Ember Covenant: " + SaveNotice);
            }
        }

        public UnitView ViewOf(BattleUnit u) => u != null && _views.TryGetValue(u, out var v) ? v : null;

        public BattleUnit HoveredUnit => Hover.HasValue ? Battle.UnitAt(Hover.Value) : null;

        // ---------- the timeline loop ----------

        private IEnumerator RunBattle(int generation)
        {
            yield return null;
            while (generation == _generation && Battle.Outcome == BattleOutcome.InProgress)
            {
                var u = Battle.NextActor();
                Active = u;
                Turn = Battle.BeginTurn(u);
                SyncAll();
                Refresh();

                if (Turn.WasEmberTick)
                {
                    if (u.IsFaded) AddLog($"{u.Name}'s ember fades. They leave the battle (rekindle them in town).");
                    else
                    {
                        AddLog($"{u.Name}'s ember flickers. {u.EmberCountdown} turn{(u.EmberCountdown > 1 ? "s" : "")} left.");
                        _hud.Float(ViewOf(u), $"Ember: {u.EmberCountdown}", Palette.Ember);
                    }
                    SyncAll();
                    yield return Pause(0.65f);
                    continue;
                }

                if (u.Team == Team.Heroes)
                {
                    SetMode(PlayerMode.Menu);
                    while (generation == _generation && !Turn.IsOver && Battle.Outcome == BattleOutcome.InProgress)
                        yield return null;
                }
                else
                {
                    yield return EnemyTurn(u, generation);
                }
                if (generation != _generation) yield break;
                Mode = PlayerMode.None;
                Refresh();
                yield return Pause(0.15f);
            }
            if (generation != _generation) yield break;
            yield return EndBattle(generation);
        }

        /// <summary>Shows the board as it ended, then awards XP, saves and opens the results screen.</summary>
        private IEnumerator EndBattle(int generation)
        {
            Active = null;
            Turn = null;
            Mode = PlayerMode.None;
            Busy = false;
            SyncAll();
            Refresh();
            yield return Pause(0.7f);
            if (generation != _generation) yield break;
            LastReport = BattleRewards.Award(Party, Battle);
            LastLoot = BattleSupplies.BringHome(Party, Battle, _rng);
            SaveParty();
            _hud.ShowEnd(Battle.Outcome, Battle.TurnNumber,
                Battle.Units.Count(x => x.Team == Team.Heroes && (x.IsDown || x.IsFaded)));
        }

        private IEnumerator EnemyTurn(BattleUnit u, int generation)
        {
            yield return Pause(0.38f);
            var plan = EnemyAi.Plan(Battle, u);
            if (plan.MoveTo.HasValue)
            {
                var path = Turn.Move(plan.MoveTo.Value);
                Refresh();
                yield return ViewOf(u).AnimateMove(path, StepSeconds);
            }
            if (generation != _generation) yield break;
            if (plan.AbilityId != null && plan.Target.HasValue)
            {
                var target = Battle.UnitAt(plan.Target.Value);
                if (target != null && target.IsAlive)
                {
                    yield return Pause(0.15f);
                    var result = Turn.Act(plan.AbilityId, plan.Target.Value, _rng);
                    yield return PlayResult(result);
                }
            }
            if (generation != _generation) yield break;
            Facing? face = null;
            if (u.IsAlive)
            {
                var nearest = Battle.FoesOf(u).OrderBy(f => f.Position.ManhattanTo(u.Position)).FirstOrDefault();
                if (nearest != null) face = FacingExtensions.Toward(u.Position, nearest.Position, u.Facing);
            }
            if (!Turn.IsOver) FinishTurn(face);
            yield return Pause(0.2f);
        }

        private float StepSeconds => FastEnemies && Active != null && Active.Team == Team.Enemies ? 0.07f : 0.16f;

        private object Pause(float seconds) =>
            new WaitForSeconds(FastEnemies && Active != null && Active.Team == Team.Enemies ? seconds * 0.35f : seconds);

        private void FinishTurn(Facing? facing)
        {
            var burn = Turn.End(facing);
            if (burn.HasValue)
            {
                var e = burn.Value;
                AddLog($"{e.Unit.Name} is burned by the ember vent for {e.Amount}.");
                _hud.Float(ViewOf(e.Unit), "-" + e.Amount, Palette.Damage);
                if (e.Unit.IsEmber) AddLog($"{e.Unit.Name} falls and becomes an ember. {e.Unit.EmberCountdown} turns to rekindle them.");
            }
            Mode = PlayerMode.None;
            SyncAll();
            Refresh();
        }

        // ---------- showing an action ----------

        private IEnumerator PlayResult(ActionResult result)
        {
            Busy = true;
            var user = ViewOf(result.User);
            if (result.Target != result.User.Position && user != null)
                yield return user.AnimateLunge(_board.TileTop(result.Target), 0.22f);

            foreach (var e in result.Events)
            {
                AddLog(BattleText.Describe(result, e));
                var v = ViewOf(e.Unit);
                switch (e.Type)
                {
                    case CombatEventType.Damaged:
                        _hud.Float(v, (e.IsCrit ? "Crit! -" : "-") + e.Amount, Palette.Damage);
                        if (v != null) StartCoroutine(v.AnimateHit(0.25f));
                        break;
                    case CombatEventType.Countered:
                        yield return Pause(0.3f);
                        var src = ViewOf(e.Source);
                        if (src != null) yield return src.AnimateLunge(v.transform.position, 0.2f);
                        _hud.Float(v, "Counter -" + e.Amount, Palette.Damage);
                        if (v != null) StartCoroutine(v.AnimateHit(0.25f));
                        break;
                    case CombatEventType.Missed:
                    case CombatEventType.CounterMissed:
                        _hud.Float(v, "Miss", Palette.Miss);
                        break;
                    case CombatEventType.Healed:
                        _hud.Float(v, "+" + e.Amount, Palette.Heal);
                        break;
                    case CombatEventType.Rekindled:
                        _hud.Float(v, "Rekindled!", Palette.Ember);
                        break;
                    case CombatEventType.BecameEmber:
                        _hud.Float(v, "Ember", Palette.Ember);
                        break;
                    case CombatEventType.Chilled:
                        _hud.Float(v, $"Chilled -{e.Amount} CT", Palette.RangeHighlight);
                        break;
                    case CombatEventType.Rushed:
                        _hud.Float(v, $"Bloodrush +{e.Amount} CT", Palette.Gold);
                        break;
                }
            }
            if (result.Ability != null && result.Ability.Kind == AbilityKind.Guard)
                _hud.Float(user, "Shield Wall", Palette.Shield);
            yield return new WaitForSeconds(0.3f);
            SyncAll();
            yield return Pause(0.35f);
            Busy = false;
        }

        // ---------- player commands (called by the HUD and by input) ----------

        public bool IsPlayerTurn => Mode != PlayerMode.None && Turn != null && !Turn.IsOver;

        public void SetMode(PlayerMode mode, string abilityId = null)
        {
            if (Busy || Turn == null || Turn.IsOver) return;
            if (mode == PlayerMode.Move && !Turn.CanMove) return;
            if (mode == PlayerMode.Target && !CanChoose(abilityId)) return;
            Mode = mode;
            SelectedAbility = mode == PlayerMode.Target ? abilityId : null;
            SelectedTarget = null;
            Reach = mode == PlayerMode.Move ? Turn.ReachableTiles() : null;
            _validTargets.Clear();
            _rangeTiles.Clear();
            _blockedTiles.Clear();
            if (mode == PlayerMode.Target)
            {
                var ab = Battle.Ability(abilityId);
                for (int x = 0; x < Battle.Map.Width; x++)
                    for (int y = 0; y < Battle.Map.Height; y++)
                    {
                        var p = new GridPos(x, y);
                        var check = Battle.CheckRange(Active, ab, p);
                        if (check == RangeCheck.InRange) _rangeTiles.Add(p);
                        else if (check != RangeCheck.OutOfReach) _blockedTiles.Add(p);
                        if (Battle.IsValidTarget(Active, ab, p)) _validTargets.Add(p);
                    }
            }
            Refresh();
        }

        /// <summary>True when the active hero can pick this ability now.</summary>
        public bool CanChoose(string abilityId) =>
            abilityId != null && Turn != null && Turn.CanAct && Battle.CanUse(Active, Battle.Ability(abilityId));

        public bool HasValidTargets => _validTargets.Count > 0;

        public void Back()
        {
            if (Mode == PlayerMode.Menu || !IsPlayerTurn) return;
            SetMode(PlayerMode.Menu);
        }

        public void UndoMove()
        {
            if (Busy || Turn == null || !Turn.CanUndoMove) return;
            Turn.UndoMove();
            SyncAll();
            SetMode(PlayerMode.Menu);
        }

        /// <summary>Wait (or End turn after acting): go pick a facing.</summary>
        public void WaitOrEndTurn() => SetMode(PlayerMode.Facing);

        public void EndTurnKeepingFacing()
        {
            if (Busy || Mode != PlayerMode.Facing) return;
            FinishTurn(null);
        }

        public void ChooseFacing(Facing f)
        {
            if (Busy || Mode != PlayerMode.Facing) return;
            FinishTurn(f);
        }

        public void Confirm()
        {
            if (Busy || Mode != PlayerMode.Target || !SelectedTarget.HasValue) return;
            StartCoroutine(DoAct(SelectedAbility, SelectedTarget.Value));
        }

        public void ClickTile(GridPos p)
        {
            if (Busy || !IsPlayerTurn) return;
            var u = Active;
            switch (Mode)
            {
                case PlayerMode.Move:
                    if (Reach == null || !Reach.ContainsKey(p)) return;
                    if (p == u.Position)
                    {
                        SetMode(PlayerMode.Menu);
                        return;
                    }
                    StartCoroutine(DoMove(p));
                    break;
                case PlayerMode.Target:
                    if (!_validTargets.Contains(p)) return;
                    if (SelectedTarget == p)
                    {
                        Confirm();
                        return;
                    }
                    SelectedTarget = p;
                    Refresh();
                    break;
                case PlayerMode.Facing:
                    if (p != u.Position) ChooseFacing(FacingExtensions.Toward(u.Position, p, u.Facing));
                    break;
                case PlayerMode.Menu:
                    if (p == u.Position && Turn.CanMove) SetMode(PlayerMode.Move);
                    break;
            }
        }

        private IEnumerator DoMove(GridPos destination)
        {
            Busy = true;
            Mode = PlayerMode.None;
            Refresh();
            var path = Turn.Move(destination);
            yield return ViewOf(Active).AnimateMove(path, StepSeconds);
            Busy = false;
            SetMode(Turn.HasActed ? PlayerMode.Facing : PlayerMode.Menu);
        }

        private IEnumerator DoAct(string abilityId, GridPos target)
        {
            var u = Active;
            Mode = PlayerMode.None;
            Refresh();
            var result = Turn.Act(abilityId, target, _rng);
            yield return PlayResult(result);
            if (Battle.Outcome != BattleOutcome.InProgress) yield break;
            if (!u.IsAlive)
            {
                FinishTurn(null);
                yield break;
            }
            SetMode(Turn.HasMoved ? PlayerMode.Facing : PlayerMode.Menu);
        }

        // ---------- input ----------

        private void Update()
        {
            if (Battle == null) return;
            if (InTown)
            {
                UpdateTown();
                return;
            }
            UpdateHover();
            if (!Started || Busy || !IsPlayerTurn) return;

            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame && !_hud.IsPointerOverHud(pointer.position.ReadValue()))
            {
                var p = PickTile(pointer.position.ReadValue());
                if (p.HasValue) ClickTile(p.Value);
            }

            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) Back();
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && Mode == PlayerMode.Target) Confirm();
            if (Mode == PlayerMode.Facing)
            {
                Vector2? dir = null;
                if (kb.upArrowKey.wasPressedThisFrame) dir = Vector2.up;
                else if (kb.rightArrowKey.wasPressedThisFrame) dir = Vector2.right;
                else if (kb.downArrowKey.wasPressedThisFrame) dir = Vector2.down;
                else if (kb.leftArrowKey.wasPressedThisFrame) dir = Vector2.left;
                if (dir.HasValue) ChooseFacing(_camera.ScreenDirectionToFacing(dir.Value));
            }
        }

        /// <summary>
        /// Hover and click on buildings. Clicks count on release, so the press can't also hit a button
        /// on the screen that opens.
        /// </summary>
        private void UpdateTown()
        {
            HoveredBuilding = null;
            var pointer = Pointer.current;
            if (pointer == null) return;
            var pos = pointer.position.ReadValue();
            if (_hud.IsPointerOverHud(pos)) return;
            if (Physics.Raycast(_camera.Camera.ScreenPointToRay(pos), out var hit, 500f))
                HoveredBuilding = hit.collider.GetComponentInParent<TownBuilding>();
            if (HoveredBuilding != null && pointer.press.wasReleasedThisFrame) _hud.VisitBuilding(HoveredBuilding);
        }

        private void UpdateHover()
        {
            var pointer = Pointer.current;
            GridPos? hover = null;
            if (pointer != null)
            {
                var pos = pointer.position.ReadValue();
                if (!_hud.IsPointerOverHud(pos)) hover = PickTile(pos);
            }
            Hover = hover;
            if (hover != _lastHover)
            {
                _lastHover = hover;
                if (Mode == PlayerMode.Target || Mode == PlayerMode.Move) Refresh();
            }
        }

        /// <summary>
        /// The tile under a screen point. A unit counts as the tile it stands on, except in move
        /// mode, where an unreachable unit tile falls back to the ground behind it (as in the prototype).
        /// </summary>
        private GridPos? PickTile(Vector2 screenPos)
        {
            var ray = _camera.Camera.ScreenPointToRay(screenPos);
            var hits = Physics.RaycastAll(ray, 500f);
            if (hits.Length == 0) return null;
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            GridPos? unitTile = null, groundTile = null;
            foreach (var h in hits)
            {
                if (unitTile == null)
                {
                    var uv = h.collider.GetComponentInParent<UnitView>();
                    if (uv != null && !uv.Unit.IsFaded) unitTile = uv.Unit.Position;
                }
                if (groundTile == null)
                {
                    var tv = h.collider.GetComponent<TileView>();
                    if (tv != null) groundTile = tv.Position;
                }
                if (unitTile != null && groundTile != null) break;
            }
            if (Mode == PlayerMode.Move && unitTile.HasValue && (Reach == null || !Reach.ContainsKey(unitTile.Value)))
                return groundTile ?? unitTile;
            return unitTile ?? groundTile;
        }

        // ---------- view sync ----------

        private void SyncAll()
        {
            foreach (var v in _views.Values) v.Sync();
        }

        /// <summary>Repaints tile highlights for the current mode.</summary>
        private void Refresh()
        {
            if (_board == null) return;
            _board.ClearHighlights();
            if (Active != null && Active.IsAlive) _board.Highlight(Active.Position, Palette.ActiveHighlight, 0.45f);
            switch (Mode)
            {
                case PlayerMode.Move when Reach != null:
                    foreach (var p in Reach.Keys)
                        _board.Highlight(p, Palette.MoveHighlight, p == Hover ? 0.85f : 0.55f);
                    break;
                case PlayerMode.Target:
                    // Whole range in pale blue, blocked tiles in dark purple, valid targets in orange.
                    foreach (var p in _rangeTiles) _board.Highlight(p, Palette.RangeHighlight, 0.4f);
                    foreach (var p in _blockedTiles) _board.Highlight(p, Palette.BlockedHighlight, 0.55f);
                    foreach (var p in _validTargets) _board.Highlight(p, Palette.TargetHighlight, 0.7f);
                    var focus = PreviewTile;
                    if (focus.HasValue)
                        foreach (var p in Battle.AreaOf(Active, Battle.Ability(SelectedAbility), focus.Value))
                            _board.Highlight(p, Palette.AreaHighlight, 0.75f);
                    break;
                case PlayerMode.Facing:
                    foreach (var f in FacingExtensions.All)
                        _board.Highlight(Active.Position.Step(f), Palette.FacingHighlight, f == Active.Facing ? 0.8f : 0.4f);
                    break;
            }
        }

        /// <summary>The tile the attack preview describes: the selected target, else a valid hovered tile.</summary>
        public GridPos? PreviewTile =>
            SelectedTarget ?? (Hover.HasValue && _validTargets.Contains(Hover.Value) ? Hover : null);

        /// <summary>
        /// Why the hovered tile can't be targeted in <see cref="PlayerMode.Target"/>, or null when
        /// it can (or nothing is hovered).
        /// </summary>
        public string HoverBlockReason()
        {
            if (Mode != PlayerMode.Target || !Hover.HasValue || _validTargets.Contains(Hover.Value)) return null;
            var ab = Battle.Ability(SelectedAbility);
            switch (Battle.CheckRange(Active, ab, Hover.Value))
            {
                case RangeCheck.OutOfReach: return "Out of range.";
                case RangeCheck.TooSteep: return "Too far up or down for a melee attack (more than 2 levels).";
                case RangeCheck.Rock: return "Rocks, walls, fences and trees can't be targeted.";
                case RangeCheck.NoLineOfSight: return "In range, but rocks or high ground block the line of sight.";
            }
            switch (ab.Target)
            {
                case TargetKind.Foe: return "In range, but there is no enemy there.";
                case TargetKind.Ally: return "In range, but there is no ally there.";
                case TargetKind.Ember: return "In range, but there is no ember there.";
                default: return "Not a valid target.";
            }
        }

        private void AddLog(string line)
        {
            _log.Insert(0, line);
            if (_log.Count > MaxLogLines) _log.RemoveAt(_log.Count - 1);
        }
    }
}
