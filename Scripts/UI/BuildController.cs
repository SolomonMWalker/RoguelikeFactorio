using Godot;

// Placement state machine: E opens a build menu, picking an option enters place
// mode (ghost follows the cursor, R rotates, left-click places, right-click exits).
public partial class BuildController : Node
{
	const int Columns = 8;
	const int Rows = 6;

	FactoryContainer _container;
	CanvasLayer _menu;
	BuildSlot _selectedSlot;

	BuildType? _selected;   // null = idle
	Dir _dir = Dir.East;

	public override void _Ready()
	{
		_container = GetNode<FactoryContainer>("../ExampleFactory");
		BuildMenu();
	}

	void BuildMenu()
	{
		_menu = new CanvasLayer();
		var center = new CenterContainer();
		center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		var panel = new PanelContainer();
		var grid = new GridContainer { Columns = Columns };

		var types = System.Enum.GetValues<BuildType>();
		for (int i = 0; i < Columns * Rows; i++)
		{
			var slot = new BuildSlot();
			if (i < types.Length)
			{
				var type = types[i];
				slot.Type = type;
				slot.TooltipText = type.ToString(); // ponytail: built-in Control tooltip
				slot.Pressed += () => Select(type, slot);
			}
			else
			{
				slot.Disabled = true; // empty slot, inert
			}
			grid.AddChild(slot);
		}

		panel.AddChild(grid);
		center.AddChild(panel);
		_menu.AddChild(center);
		_menu.Hide();
		AddChild(_menu);
	}

	void Select(BuildType type, BuildSlot slot)
	{
		_selected = type;
		Highlight(slot);
		_menu.Hide();
	}

	void Highlight(BuildSlot slot)
	{
		if (_selectedSlot != null) { _selectedSlot.Selected = false; _selectedSlot.QueueRedraw(); }
		_selectedSlot = slot;
		if (_selectedSlot != null) { _selectedSlot.Selected = true; _selectedSlot.QueueRedraw(); }
	}

	void Cancel()
	{
		_selected = null;
		Highlight(null);
		_container.ClearGhost();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e.IsActionPressed("build_menu"))
		{
			if (_menu.Visible) _menu.Hide();
			else { Cancel(); _menu.Show(); }
			return;
		}

		if (_selected is not BuildType type) return;

		if (e.IsActionPressed("build_rotate"))
			_dir = (Dir)(((int)_dir + 1) % 4);
		else if (e is InputEventMouseButton { Pressed: true } mb)
		{
			if (mb.ButtonIndex == MouseButton.Left)
			{
				var anchor = Anchor(type);
				Building b = type == BuildType.Miner
					? (_container.NodeAt(anchor) is ResourceType rt ? new Miner(rt, _dir, 4) : null)
					: FactoryContainer.Create(type, _dir);
				if (b != null && IsValid(type, anchor))
					_container.Place(b, anchor);
			}
			else if (mb.ButtonIndex == MouseButton.Right)
				Cancel();
		}
	}

	public override void _Process(double delta)
	{
		if (_selected is not BuildType type) return;
		var anchor = Anchor(type);
		_container.SetGhost(type, anchor, _dir, IsValid(type, anchor));
	}

	// Footprint anchor (min corner) for a building centered on the cursor cell.
	Vector2I Anchor(BuildType type)
	{
		var cursor = _container.CellAt(_container.GetGlobalMousePosition());
		var (w, h) = FactoryContainer.SizeOf(type);
		return cursor - new Vector2I((w - 1) / 2, (h - 1) / 2);
	}

	bool IsValid(BuildType type, Vector2I anchor)
	{
		var (w, h) = FactoryContainer.SizeOf(type);
		for (int y = 0; y < h; y++)
			for (int x = 0; x < w; x++)
				if (_container.At(anchor + new Vector2I(x, y)) != null) return false;
		return type != BuildType.Miner || _container.NodeAt(anchor) != null;
	}
}

// One inventory cell: draws a scaled-down East-facing building icon when it holds a
// BuildType, plus a border when selected. Empty slots draw nothing (Button background).
public partial class BuildSlot : Button
{
	public BuildType? Type;
	public bool Selected;

	public BuildSlot() => CustomMinimumSize = new Vector2(48, 48);

	public override void _Draw()
	{
		var s = Size;

		if (Type is BuildType type)
		{
			// Inset colored shape.
			DrawRect(new Rect2(new Vector2(4, 4), s - new Vector2(8, 8)), FactoryContainer.IconColor(type));

			// ponytail: scaled inline copy of FactoryContainer.DrawFacing's triangle
			// — that helper draws in cell space on the container, not on a Control.
			var center = s / 2f;
			var f = Vector2.Right;            // East
			var perp = new Vector2(-f.Y, f.X);
			var arrow = Colors.White;
			var tip = center + f * (s.X * 0.30f);
			var b1 = center + f * (s.X * 0.10f) + perp * (s.X * 0.14f);
			var b2 = center + f * (s.X * 0.10f) - perp * (s.X * 0.14f);
			DrawColoredPolygon(new[] { tip, b1, b2 }, arrow);

			if (FactoryContainer.HasInput(type))
			{
				var ic = center - f * (s.X * 0.30f);
				DrawLine(ic - perp * (s.X * 0.14f), ic + perp * (s.X * 0.14f), arrow, 2f);
			}
		}

		if (Selected)
			DrawRect(new Rect2(Vector2.One, s - Vector2.One * 2), Colors.Yellow, filled: false, width: 3f);
	}
}
