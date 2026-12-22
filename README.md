# The Ember Covenant

A story-driven tactical grid RPG for PC, iOS and Android, built in Unity with C#. Death has stopped working, and the fallen can be rekindled for a price.

- **Design:** [docs/game-design-document.md](docs/game-design-document.md)
- **Combat prototype (browser):** [docs/combat-prototype.md](docs/combat-prototype.md), source in [prototype/browser/](prototype/browser/)
- **Current milestone:** M0 combat prototype in Unity (grid, height, turn timeline, facing, line of sight, 3 to 4 classes, one greybox map)

## Repository layout

```
docs/                         Design documents (start with docs/README.md)
prototype/browser/            The playable HTML combat prototype the Unity port follows
Assets/_Project/              Everything we make lives under here
  Scripts/Combat/             Pure C# combat rules: no UnityEngine references (asmdef enforces it)
    Content/                  Placeholder classes, abilities and the three battlefields as C# data
    Crafting/                 Town rules: materials, crafters, recipes, gear, battle supplies
    Progression/              XP, levels, talent trees and the save format (pure C# too)
  Scripts/Presentation/       Unity side: the town, the battle board, units, camera, UI, turn loop
    Editor/                   "Ember Covenant" menu items (open, play or rebuild the battle scene)
  Scenes/SaltmarshFord.unity  The playable battle scene
  Tests/EditMode/             NUnit tests for the combat rules (Unity Test Runner, Edit Mode)
  Art/ Audio/ Materials/ Prefabs/ Scenes/ ScriptableObjects/
Assets/ThirdParty/            (create when needed) bought asset packs, kept apart from our own files
tools/CombatTests/            .NET project that runs the same tests without Unity
.github/workflows/            CI: runs the combat tests on every pull request
```

The combat rules are plain C# classes with no Unity dependencies (`Battle`, `Turn`, `BattleMap`, `CombatMath`, `EnemyAi`, and `Progression/` for XP, levels and talents). The presentation layer in `Scripts/Presentation` reads their state and calls `Turn.Move`, `Turn.Act` and `Turn.End`; it never changes rules itself. That keeps the rules testable, and later makes replays and PvP validation possible.

## Play in Unity

1. Open the project in Unity 6.7 and let it finish importing.
2. Open **`Assets/_Project/Scenes/SaltmarshFord.unity`** (Project window), or use the menu **Ember Covenant > Open Battle Scene**.
3. Press **Play**. You start in **Lanternfall**: click a building to visit a crafter, or the Barracks to equip gear and spend talents ([docs/town-prototype.md](docs/town-prototype.md)).
4. Click **March to battle**, pick a battlefield (Saltmarsh Ford, Hollis Farm or Veilfall; see [docs/maps.md](docs/maps.md)), then **Start battle**.
5. After the battle, the results screen shows the materials you found and each hero's XP, level-ups and talent points. Click **Spend talent points**, pick a hero tab and click a green talent, then **Done** and **Fight again** or **Return to Lanternfall**. Progress is saved, so leveled heroes stay leveled next time you press Play. Details: [docs/progression-prototype.md](docs/progression-prototype.md).

Testing shortcuts (Editor and development builds only): **Test: Auto win** (bottom right, during a battle) makes every enemy crumble and goes straight to the results screen; the talent screen has **Dev: +100 XP to every hero**; the town has **Test: +5 materials**.

Controls: click your unit (or **Move**) to see blue move tiles, click one to move. Pick an ability, click an orange target to preview hit chance and damage, then **Confirm** (or click the target again). After moving and acting, click a gold tile or press an arrow key to choose a facing and end the turn. **Q / E** rotate the camera, the mouse wheel zooms, **Esc** goes back.

The scene holds a single `Battle` object with `BattleBootstrap`; everything else (camera, light, board, units, UI) is built from code at runtime, so there are no prefabs to wire up. If the scene ever breaks, **Ember Covenant > Rebuild Battle Scene** recreates it.

| Script | Job |
| --- | --- |
| `BattleBootstrap` | Creates the camera, light, HUD and controller when the scene starts |
| `BattleController` | The timeline loop, the player's turn (menu, move, target, facing), enemy turns, animations |
| `BoardView` | Builds the 12x12 height-mapped tiles from `BattleMap` and tints them for highlights |
| `UnitView` | A placeholder body per unit (shape per class, nose shows facing, ember when down) |
| `BattleCamera` | Orthographic isometric camera, 90 degree rotation, zoom |
| `BattleHud` | Turn-order bar, unit card, actions, attack preview, inspect panel, log and intro panel (IMGUI placeholder UI) |
| `TownView`, `TownBuilding` | Lanternfall as a small diorama with clickable buildings |
| `TownScreens` | The town's stores bar, workshops and Barracks |
| `ProgressionScreens` | The post-battle results screen and the talent tree screen |
| `ProgressStore` | Loads and saves the party's and the town's progress file |

## First-time setup (on your computer)

The repo already holds the Unity project settings (`Packages/`, `ProjectSettings/`, `Assets/Settings/`). Do this once:

1. **Install** [Unity Hub](https://unity.com/download) and **Unity 6.7 LTS** (the latest 6000.7.x patch). Add the modules you'll build for: Windows/Mac build support, Android Build Support (with OpenJDK and SDK/NDK), and iOS Build Support (Mac only).
2. **Install Git LFS** (`git lfs install`) before cloning, so art and audio files download correctly.
3. **Clone** the repo: `git clone https://github.com/mackmick77/di-ember-covenant.git`
4. **Open the repo folder** in Unity Hub (Add > Add project from disk) and let it import.
5. **Run the tests:** Window > General > Test Runner > EditMode > Run All. All combat tests should pass.
6. **Commit** any `.meta` files Unity creates for new assets. Never commit `Library/`, `Temp/` or `Logs/` (already in `.gitignore`).

Recommended editor settings: Edit > Project Settings > Editor > Version Control **Visible Meta Files**, Asset Serialization **Force Text** (both are the defaults in Unity 6).

## Running the combat tests without Unity

With the [.NET 8 SDK](https://dotnet.microsoft.com/download) installed:

```
dotnet test tools/CombatTests
```

This compiles the files under `Assets/_Project/Scripts/Combat` and `Assets/_Project/Tests/EditMode` directly, so it checks exactly the code Unity uses. CI runs the same command. Code in `Scripts/Combat` must stay C# 9 compatible (no records, file-scoped namespaces or global usings), which the test project enforces.

## Git LFS

`.gitattributes` routes models, textures, audio, video, fonts and other binaries through Git LFS. GitHub's free LFS quota is small (about 1 GB of storage and bandwidth), so keep bought asset packs trimmed to what the game uses, and watch usage under the repo's Settings > Billing.
