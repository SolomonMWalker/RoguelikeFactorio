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

	public void Place(Building b, Vector2I cell)
	{
		b.Cell = cell;
		_grid[cell] = b;
	}

	public Building At(Vector2I cell) => _grid.TryGetValue(cell, out var b) ? b : null;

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
	public static Building Create(BuildType type, Dir dir) => type switch
	{
		BuildType.Source => new Source(ResourceType.IronOre, dir, ticksPerItem: 4),
		BuildType.Belt => new Belt(dir),
		BuildType.Transformer => new Transformer(Recipe.IronPlate, dir),
		_ => null,
	};

	static bool HasInput(BuildType type) => type != BuildType.Source;

	public override void _PhysicsProcess(double delta)
	{
		_acc += delta;
		while (_acc >= TickRate)
		{
			_acc -= TickRate;
			// Reverse-X order so downstream moves first and items can't skip a cell.
			foreach (var b in _grid.Values.OrderByDescending(b => b.Cell.X))
				b.Tick(this);
			QueueRedraw();
		}
	}

	public override void _Draw()
	{
		foreach (var b in _grid.Values)
			b.Draw(this);

		if (_ghostType is BuildType g)
		{
			DrawCell(_ghostCell, _ghostValid ? new Color(0, 1, 0, 0.45f) : new Color(1, 0, 0, 0.45f));
			DrawFacing(_ghostCell, _ghostDir, new Color(1, 1, 1, 0.8f), HasInput(g));
		}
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
		var center = new Vector2(cell.X * CellSize, cell.Y * CellSize) + Vector2.One * (CellSize / 2f);
		var f = DirVec(facing);
		var perp = new Vector2(-f.Y, f.X);

		var tip = center + f * (CellSize * 0.42f);
		var b1 = center + f * (CellSize * 0.22f) + perp * (CellSize * 0.16f);
		var b2 = center + f * (CellSize * 0.22f) - perp * (CellSize * 0.16f);
		DrawColoredPolygon(new[] { tip, b1, b2 }, color);

		if (hasInput)
		{
			var ic = center - f * (CellSize * 0.40f);
			DrawLine(ic - perp * (CellSize * 0.18f), ic + perp * (CellSize * 0.18f), color, 3f);
		}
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
		ResourceType.IronPlate => Colors.LightSkyBlue,
		_ => Colors.White,
	};
}
