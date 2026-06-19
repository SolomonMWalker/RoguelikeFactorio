using Godot;
using System.Collections.Generic;
using System.Linq;

// Factory simulation host: owns the grid of buildings, runs the fixed tick,
// and renders via _Draw. It *contains* buildings (aggregation) — it is not a
// building itself. Buildings live in their own files (Building/Source/Belt/...).
// ponytail: one host node, _Draw visuals. Split into scenes + TileMapLayer
// when you want in-game placement instead of code-driven Place() calls.
public partial class FactoryContainer : Node2D
{
	public const int CellSize = 64;

	// Fixed simulation tick — deterministic, one loop over all buildings.
	const double TickRate = 1.0 / 8.0;
	double _acc;

	readonly Dictionary<Vector2I, Building> _grid = new();

	// Resource nodes (infinite deposits). Not buildings — they don't occupy the grid,
	// they just mark cells where a Miner can extract a given resource.
	readonly Dictionary<Vector2I, ResourceType> _nodes = new();

	// Placement ghost (set by BuildController; rendered on top in _Draw).
	BuildType? _ghostType;
	Vector2I _ghostCell;
	Dir _ghostDir;
	bool _ghostValid;

	public override void _Ready()
	{
		// Spawn buildings here, e.g.:
		// Place(new Source(ResourceType.IronOre, Dir.East, ticksPerItem: 4), new Vector2I(0, 2));
		// Place(new Belt(Dir.East), new Vector2I(1, 2));
	}

	public void Place(Building b, Vector2I anchor)
	{
		b.Cell = anchor;
		foreach (var c in b.Footprint())
			_grid[c] = b; // register in every footprint cell so At()/collision work from any cell
	}

	public Building At(Vector2I cell) => _grid.TryGetValue(cell, out var b) ? b : null;

	public void PlaceNode(ResourceType type, Vector2I cell) => _nodes[cell] = type;

	public ResourceType? NodeAt(Vector2I cell) => _nodes.TryGetValue(cell, out var t) ? t : null;

	// World point -> grid cell under it.
	public Vector2I CellAt(Vector2 world)
	{
		var local = world - GlobalPosition;
		return new Vector2I(Mathf.FloorToInt(local.X / CellSize), Mathf.FloorToInt(local.Y / CellSize));
	}

	public void SetGhost(BuildType type, Vector2I cell, Dir dir, bool valid)
	{
		_ghostType = type; _ghostCell = cell; _ghostDir = dir; _ghostValid = valid;
		QueueRedraw();
	}

	public void ClearGhost()
	{
		_ghostType = null;
		QueueRedraw();
	}

	// Build the right Building for a menu choice. Defaults for the simple version.
	// Miners are not built here — they need the resource node under them, so
	// BuildController constructs them at placement time.
	public static Building Create(BuildType type, Dir dir) => type switch
	{
		BuildType.Belt => new Belt(dir),
		BuildType.Smelter => new Smelter(dir),
		_ => null,
	};

	public static bool HasInput(BuildType type) => type != BuildType.Miner;

	public static (int w, int h) SizeOf(BuildType type) => type == BuildType.Smelter ? (3, 3) : (1, 1);

	public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) % 4);

	// Center cell of the building's edge facing `dir` (lower-middle for even sizes).
	public static Vector2I EdgeCenter(Vector2I anchor, int w, int h, Dir dir)
	{
		int cx = anchor.X + (w - 1) / 2;
		int cy = anchor.Y + (h - 1) / 2;
		return dir switch
		{
			Dir.East => new Vector2I(anchor.X + w - 1, cy),
			Dir.West => new Vector2I(anchor.X, cy),
			Dir.North => new Vector2I(cx, anchor.Y),
			Dir.South => new Vector2I(cx, anchor.Y + h - 1),
			_ => anchor,
		};
	}

	// The two cells flanking the center of the back (input) edge.
	public static (Vector2I a, Vector2I b) BackInputs(Vector2I anchor, int w, int h, Dir facing)
	{
		var back = EdgeCenter(anchor, w, h, Opposite(facing));
		var f = DirCell(facing);
		var perp = new Vector2I(-f.Y, f.X);
		return (back + perp, back - perp);
	}

	// Base fill color for a building's icon / cell.
	// ponytail: small duplication of the per-building Draw() colors; centralize
	// into the buildings only if they ever diverge.
	public static Color IconColor(BuildType type) => type switch
	{
		BuildType.Miner => Colors.DimGray,
		BuildType.Belt => new Color(0.85f, 0.78f, 0.45f),
		BuildType.Smelter => Colors.SaddleBrown,
		_ => Colors.Gray,
	};

	public override void _PhysicsProcess(double delta)
	{
		_acc += delta;
		while (_acc >= TickRate)
		{
			_acc -= TickRate;
			// Reverse-X order so downstream moves first and items can't skip a cell.
			// Distinct() because a multi-tile building is registered in several cells.
			foreach (var b in _grid.Values.Distinct().OrderByDescending(b => b.Cell.X))
				b.Tick(this);
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		foreach (var (cell, type) in _nodes)
			DrawNode(cell, type);

		foreach (var b in _grid.Values.Distinct())
			b.Draw(this);

		if (_ghostType is BuildType g)
		{
			var (w, h) = SizeOf(g);
			var fill = _ghostValid ? new Color(0, 1, 0, 0.45f) : new Color(1, 0, 0, 0.45f);
			var mark = new Color(1, 1, 1, 0.8f);
			for (int y = 0; y < h; y++)
				for (int x = 0; x < w; x++)
					DrawCell(_ghostCell + new Vector2I(x, y), fill);

			DrawFacingArrow(EdgeCenter(_ghostCell, w, h, _ghostDir), _ghostDir, mark);
			if (HasInput(g))
			{
				if (w > 1 || h > 1)
				{
					var (a, b) = BackInputs(_ghostCell, w, h, _ghostDir);
					DrawInputNotch(a, _ghostDir, mark);
					DrawInputNotch(b, _ghostDir, mark);
				}
				else DrawInputNotch(_ghostCell, _ghostDir, mark);
			}
		}
	}

	// Resource deposit: a filled disc + darker ring, drawn under any building.
	public void DrawNode(Vector2I cell, ResourceType type)
	{
		var center = new Vector2(cell.X * CellSize, cell.Y * CellSize) + Vector2.One * (CellSize / 2f);
		DrawCircle(center, CellSize * 0.40f, ColorOf(type));
		DrawArc(center, CellSize * 0.40f, 0, Mathf.Tau, 24, ColorOf(type).Darkened(0.5f), 2f);
	}

	// Draw helpers in cell space.
	public void DrawCell(Vector2I cell, Color c)
	{
		var p = new Vector2(cell.X * CellSize, cell.Y * CellSize);
		DrawRect(new Rect2(p + new Vector2(2, 2), new Vector2(CellSize - 4, CellSize - 4)), c);
	}

	// Output arrow (triangle) on the facing edge; optional input notch opposite.
	public void DrawFacing(Vector2I cell, Dir facing, Color color, bool hasInput)
	{
		DrawFacingArrow(cell, facing, color);
		if (hasInput) DrawInputNotch(cell, facing, color);
	}

	// Output arrow (triangle) on the cell's facing edge.
	public void DrawFacingArrow(Vector2I cell, Dir facing, Color color)
	{
		var center = new Vector2(cell.X * CellSize, cell.Y * CellSize) + Vector2.One * (CellSize / 2f);
		var f = DirVec(facing);
		var perp = new Vector2(-f.Y, f.X);

		var tip = center + f * (CellSize * 0.42f);
		var b1 = center + f * (CellSize * 0.22f) + perp * (CellSize * 0.16f);
		var b2 = center + f * (CellSize * 0.22f) - perp * (CellSize * 0.16f);
		DrawColoredPolygon(new[] { tip, b1, b2 }, color);
	}

	// Input notch (line) on the cell's back edge (opposite `facing`).
	public void DrawInputNotch(Vector2I cell, Dir facing, Color color)
	{
		var center = new Vector2(cell.X * CellSize, cell.Y * CellSize) + Vector2.One * (CellSize / 2f);
		var f = DirVec(facing);
		var perp = new Vector2(-f.Y, f.X);
		var ic = center - f * (CellSize * 0.40f);
		DrawLine(ic - perp * (CellSize * 0.18f), ic + perp * (CellSize * 0.18f), color, 3f);
	}

	public void DrawItem(Vector2I cell, Dir facing, float progress, ResourceType type)
	{
		var origin = new Vector2(cell.X * CellSize, cell.Y * CellSize) + Vector2.One * (CellSize / 2f);
		var along = (DirVec(facing) * (progress - 0.5f) * CellSize);
		DrawCircle(origin + along, 8, ColorOf(type));
	}

	public static Vector2 DirVec(Dir d) => d switch
	{
		Dir.East => Vector2.Right,
		Dir.West => Vector2.Left,
		Dir.North => Vector2.Up,
		Dir.South => Vector2.Down,
		_ => Vector2.Zero,
	};

	public static Vector2I DirCell(Dir d) => (Vector2I)DirVec(d);

	static Color ColorOf(ResourceType t) => t switch
	{
		ResourceType.IronOre => Colors.SlateGray,
		ResourceType.Coal => new Color(0.12f, 0.12f, 0.14f),
		ResourceType.IronBar => Colors.LightSteelBlue,
		_ => Colors.White,
	};
}
