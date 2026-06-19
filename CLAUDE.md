# RoguelikeFactorio — project context

Onboarding doc for agents picking this project back up. Godot **4.6**, **C#**,
top-down 2D. All visuals are `_Draw`-based shapes (rectangles/circles/triangles) —
**there are no art assets** (only `Assets/icon.svg`). Keep new visuals drawn in code
unless asked otherwise.

## What the game is (so far)
A Satisfactory/Factorio-style factory builder in early scaffolding. You walk a player
around a grid world, place miners on **resource nodes** to extract raw resources, and
route them through belts into machines that transform them. Items flow
machine-to-machine via backpressure: a building pushes into its neighbor, and the
neighbor returns `false` when full. No goal/economy yet — it's a sandbox.

## Run
Main scene is `Scenes/Level.tscn` (`project.godot` → `run/main_scene`, by `uid://`).
Build with `dotnet build`, then Play in the Godot editor.

## Folder structure
```
Assets/    icon.svg (+ .import)         — only art asset
Scenes/    Level.tscn, factory.tscn, player.tscn
Scripts/
  Buildings/  Building, Belt, Miner, Transformer, Smelter
  World/      FactoryContainer, ExampleFactory
  Player/     Player
  UI/         BuildController (+ BuildSlot, same file)
  Core/       Enums, Recipe, Level
Shaders/   checker.gdshader
```
The `.csproj` uses `Godot.NET.Sdk` (auto-globs `**/*.cs`) and the code uses **no
namespaces**, so `.cs` files can move between folders freely with no code changes.
`.tscn` files reference scripts/scenes by `res://` **path** (and `uid://`), so those
must be kept in sync when moving scene-referenced files.

## Controls
- **WASD** — move the player; the player rotates to face its **movement direction**
  (keeps last facing when idle).
- **Mouse wheel** — smooth zoom (0.5x–2.5x).
- **E** — toggle the build menu (a grid of icon slots; see `BuildController`).
- **Mouse hover** (in menu) — tooltip shows the building's name (instant; see gotchas).
- **Mouse click** (in menu) — pick a building → enters place mode; the slot highlights.
- **Mouse move** — ghost (footprint, centered on cursor) snaps to the grid; green =
  placeable, red = blocked/invalid.
- **R** — rotate the building being placed (N→E→S→W).
- **Left-click** — place (when green). Placement is continuous.
- **Right-click** — exit place mode.
- **Escape** — quit the game.

## Architecture

### Simulation (the factory)
- **`FactoryContainer.cs`** (`Node2D`) — the world host. Owns a
  `Dictionary<Vector2I, Building>` grid plus a `Dictionary<Vector2I, ResourceType>`
  of resource nodes, runs a fixed 8 Hz tick (`_PhysicsProcess` accumulator), and
  renders nodes + buildings in `_Draw`. It *contains* buildings (aggregation) — it is
  **not** a building. Key members:
  - `Place(Building, anchor)` — registers the building in **every** footprint cell so
    `At(cell)` and collision work from any occupied cell. `At(cell)`, `CellAt(worldPos)`.
  - `PlaceNode(type, cell)` / `NodeAt(cell)` — resource deposits (infinite; not
    buildings, don't occupy the building grid).
  - Tick/Draw iterate `_grid.Values.Distinct()` (a multi-tile building is registered in
    several cells). Tick order is reverse-X (downstream first).
  - Draw helpers in cell space: `DrawCell`, `DrawItem`, `DrawNode`, `DrawFacingArrow`,
    `DrawInputNotch` (and `DrawFacing` = arrow + notch).
  - Placement ghost: `SetGhost(type, anchor, dir, valid)` / `ClearGhost()` — draws the
    full footprint + output arrow + input notch(es), rendered on top in `_Draw`.
  - Statics: `Create(BuildType, Dir)` (Belt/Smelter; Miner is built in BuildController
    because it needs the node type), `SizeOf(BuildType)`, `IconColor`, `HasInput`,
    `DirVec`/`DirCell`, `Opposite`, `EdgeCenter(anchor,w,h,dir)` (center cell of an
    edge), `BackInputs(anchor,w,h,facing)` (the two flanking cells of the back edge).
  - `CellSize = 64` — world px per grid cell; the checkerboard aligns to this.
- **`Building.cs`** — abstract base. Has `Cell` (anchor/min corner), `Width`/`Height`
  (default 1×1), `Footprint()` (all occupied cells), and three methods: `Tick(f)`,
  `Draw(f)`, `TryInsert(type, cell)`. `TryInsert` returning `false` **is** the entire
  interconnect (backpressure + routing); `cell` is the target cell, which matters for
  multi-tile positional I/O. Each building stores a `readonly Dir _facing` set at
  construction (rotation = construct with a different `Dir`).
- **`Miner.cs`** — extracts a resource node's type every N ticks into the cell it
  faces. Placed **only** on a resource node (enforced in BuildController). Steel-gray.
- **`Belt.cs`** — moves items along (`pos` 0→1), caps ~3 items via spacing, hands off
  to the next cell. Soft-yellow. 1×1.
- **`Transformer.cs`** — **abstract** base crafter: shared input buffer, crafts a
  `Recipe` over N ticks, ejects output from `OutputCell()` downstream. Children define
  `Width`/`Height`, `InputCells()`, `OutputCell()`, and `Draw`.
- **`Smelter.cs`** — concrete `Transformer`, **3×3**: two inputs on the back edge
  (`BackInputs`), one output on the facing edge (`EdgeCenter`). Recipe: 1 IronOre +
  1 Coal → 1 IronBar (8 ticks). Many recipes will use it later; just this one for now.
- **`Recipe.cs`** — recipe data + `Recipe.IronBar` (1 IronOre + 1 Coal → 1 IronBar).
- **`Enums.cs`** — `ResourceType { IronOre, Coal, IronBar }`, `Dir`,
  `BuildType { Miner, Belt, Smelter }`.
- **`ExampleFactory.cs`** — a `FactoryContainer` subclass whose `_Ready` just seeds a
  few iron/coal nodes for the player to build on. This is the container the player
  builds into; delete/edit freely.

### Scene / player / UI
- **`Level.tscn`** — main scene. Children: `Background` (checker `Polygon2D`),
  `ExampleFactory`, `Player`, `BuildController`. Has `Level.cs`.
- **`Level.cs`** — Escape → `GetTree().Quit()`.
- **`Player.cs` / `player.tscn`** — `CharacterBody2D` with movement, rotate-to-movement
  facing, and mouse-wheel zoom driving a child `Camera2D` (drag margins 0.4, so the
  camera only pans when the player nears the screen edge).
- **`BuildController.cs`** (`Node` under Level) — the placement state machine. Builds
  the menu UI in code: a `CanvasLayer` → full-rect `CenterContainer` → `PanelContainer`
  → `GridContainer` (8×6) of **`BuildSlot`** buttons. Filled slots draw a scaled icon
  (`IconColor` + facing arrow/notch), set `TooltipText`, and highlight when selected;
  empty slots are inert. Handles E/R/clicks, centers the building footprint on the
  cursor (`Anchor`), validates all footprint cells + miner-needs-node (`IsValid`), and
  drives the container's ghost + `Place`. Finds the target via
  `GetNode<FactoryContainer>("../ExampleFactory")`.
- **`BuildSlot`** — defined in `BuildController.cs`; a `Button` that `_Draw`s one icon.
- **`checker.gdshader`** — world-space checkerboard at 64px, aligned to the grid.
- **`factory.tscn`** — standalone empty `FactoryContainer` host scene (not used by the
  Level; handy for testing in isolation).

## Input map (`project.godot`)
`up/down/left/right` (WASD), `zoom_in`/`zoom_out` (wheel), `build_menu` (E),
`build_rotate` (R). Escape uses the built-in `ui_cancel`.
`gui/timers/tooltip_delay_sec=0.0` makes inventory tooltips appear instantly.

## Conventions & gotchas
- **No art** — everything is `_Draw`. The "ghost" is translucent footprint cells +
  arrow/notch marks.
- Buildings are plain C# classes (not Godot nodes); only the host
  (`FactoryContainer`) and controllers are nodes.
- **Multi-tile model**: a building is registered in every `Footprint()` cell of the
  grid but ticked/drawn once (`Distinct()`). I/O is positional — `TryInsert(type, cell)`
  tells a machine which of its cells an item arrives at. Footprints are currently only
  square (Smelter 3×3), so rotation doesn't change the footprint, only the I/O cells;
  add footprint-rotation when a non-square multi-tile building appears.
- Tick order is reverse-X (downstream first) so items can't skip a cell in one tick.
- After adding/renaming a `.cs`, Godot regenerates its `.cs.uid` on next import.
  `.tscn` ext_resources reference scripts by `res://` path **and** `uid://`.

## Natural next steps (not done yet)
- No building **removal/mining** action yet; placement only adds.
- Recipes/rates are hardcoded defaults — no per-building config; only one smelter recipe.
- No save/load, no resource economy, no goals.
- Inventory is a static grid of buildable types — not yet a real player inventory.
