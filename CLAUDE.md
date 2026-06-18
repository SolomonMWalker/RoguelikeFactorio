# RoguelikeFactorio — project context

Onboarding doc for agents picking this project back up. Godot **4.6**, **C#**,
top-down 2D. All visuals are `_Draw`-based shapes (rectangles/circles/triangles) —
**there are no art assets** (only `icon.svg`). Keep new visuals drawn in code unless
asked otherwise.

## What the game is (so far)
A Factorio-style factory builder in early scaffolding. You walk a player around a
grid world and place machines that move and transform resources. Items flow
machine-to-machine via backpressure: a building pushes into its neighbor, and the
neighbor returns `false` when full. No goal/economy yet — it's a sandbox.

## Run
Main scene is `Level.tscn` (`project.godot` → `run/main_scene`). Build with
`dotnet build`, then Play in the Godot editor.

## Controls
- **WASD** — move the player (player also rotates to face the mouse).
- **Mouse wheel** — smooth zoom (0.5x–2.5x).
- **E** — toggle the build menu (centered panel: Source / Belt / Transformer).
- **Mouse click** (in menu) — pick a building → enters place mode.
- **Mouse move** — ghost snaps to the grid cell under the cursor (green = placeable,
  red = occupied).
- **R** — rotate the building being placed (N→E→S→W).
- **Left-click** — place (when green). Placement is continuous.
- **Right-click** — exit place mode.
- **Escape** — quit the game.

## Architecture

### Simulation (the factory)
- **`FactoryContainer.cs`** (`Node2D`) — the world host. Owns a
  `Dictionary<Vector2I, Building>` grid, runs a fixed 8 Hz tick
  (`_PhysicsProcess` accumulator), and renders all buildings in `_Draw`. It
  *contains* buildings (aggregation) — it is **not** a building. Key members:
  - `Place(Building, Vector2I)`, `At(cell)`, `CellAt(worldPos)` (snap).
  - Draw helpers in cell space: `DrawCell`, `DrawItem`, `DrawFacing`
    (output arrow + optional input notch).
  - Placement ghost: `SetGhost(...)` / `ClearGhost()`, rendered on top in `_Draw`.
  - Static factories: `Create(BuildType, Dir)` (defaults for placement),
    `DirVec`/`DirCell` (direction → vector/cell).
  - `CellSize = 64` — world px per grid cell; the checkerboard aligns to this.
- **`Building.cs`** — abstract base. Three methods: `Tick(f)`, `Draw(f)`,
  `TryInsert(type)`. `TryInsert` returning `false` **is** the entire interconnect
  (backpressure + routing). Each building stores a `readonly Dir _facing` set at
  construction (rotation = construct with a different `Dir`).
- **`Source.cs`** — emits a `ResourceType` every N ticks into the cell it faces.
- **`Belt.cs`** — moves items along (`pos` 0→1), caps ~3 items via spacing, hands
  off to the next cell. Soft-yellow.
- **`Transformer.cs`** — consumes recipe inputs, crafts over N ticks, ejects output
  downstream. (Renamed from `Assembler`.)
- **`Recipe.cs`** — recipe data + `Recipe.IronPlate` (2 IronOre → 1 IronPlate).
- **`Enums.cs`** — `ResourceType`, `Dir`, `BuildType`.
- **`ExampleFactory.cs`** — a `FactoryContainer` subclass whose `_Ready` places a
  demo line (Source → 4 Belts → Transformer → 2 Belts). This is the container the
  player builds into; delete/edit freely.

### Scene / player / UI
- **`Level.tscn`** — main scene. Children: `Background` (checker `Polygon2D`),
  `ExampleFactory`, `Player`, `BuildController`. Has `Level.cs`.
- **`Level.cs`** — Escape → `GetTree().Quit()`.
- **`Player.cs` / `player.tscn`** — `CharacterBody2D` with movement, mouse-facing
  rotation, and mouse-wheel zoom driving a child `Camera2D` (drag margins 0.4, so
  the camera only pans when the player nears the screen edge).
- **`BuildController.cs`** (`Node` under Level) — the placement state machine:
  builds the menu UI in code (a `CanvasLayer` → full-screen `CenterContainer` →
  `VBoxContainer` of buttons), handles E/R/clicks, and drives the container's ghost
  + `Place`. Finds the target via `GetNode<FactoryContainer>("../ExampleFactory")`.
- **`checker.gdshader`** — world-space checkerboard at 64px, aligned to the grid.
- **`factory.tscn`** — standalone empty `FactoryContainer` host scene (not used by
  the Level; handy for testing in isolation).

## Input map (`project.godot`)
`up/down/left/right` (WASD), `zoom_in`/`zoom_out` (wheel), `build_menu` (E),
`build_rotate` (R). Escape uses the built-in `ui_cancel`.

## Conventions & gotchas
- **No art** — everything is `_Draw`. The "ghost" is a translucent rect + arrow.
- Buildings are plain C# classes (not Godot nodes); only the host
  (`FactoryContainer`) and controllers are nodes.
- Tick order is reverse-X (downstream first) so items can't skip a cell in one tick.
- After adding/renaming a `.cs`, Godot regenerates its `.cs.uid` on next import.
  Hand-written `.tscn` ext_resources reference scripts by `res://` path.

## Natural next steps (not done yet)
- Placement currently always builds into `ExampleFactory`; a real game would have a
  dedicated/empty container and a building-removal (mining) action.
- Source output / Transformer recipe are hardcoded defaults — no per-building config.
- No save/load, no resource economy, no goals.
