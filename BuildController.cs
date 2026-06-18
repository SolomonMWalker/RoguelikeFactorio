using Godot;

// Placement state machine: E opens a build menu, picking an option enters place
// mode (ghost follows the cursor, R rotates, left-click places, right-click exits).
public partial class BuildController : Node
{
	FactoryContainer _container;
	CanvasLayer _menu;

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
		var box = new VBoxContainer();
		foreach (BuildType type in System.Enum.GetValues<BuildType>())
		{
			var btn = new Button { Text = type.ToString(), CustomMinimumSize = new Vector2(160, 40) };
			btn.Pressed += () => Select(type);
			box.AddChild(btn);
		}
		center.AddChild(box);
		_menu.AddChild(center);
		_menu.Hide();
		AddChild(_menu);
	}

	void Select(BuildType type)
	{
		_selected = type;
		_menu.Hide();
	}

	void Cancel()
	{
		_selected = null;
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
				var cell = _container.CellAt(_container.GetGlobalMousePosition());
				if (_container.At(cell) == null)
					_container.Place(FactoryContainer.Create(type, _dir), cell);
			}
			else if (mb.ButtonIndex == MouseButton.Right)
				Cancel();
		}
	}

	public override void _Process(double delta)
	{
		if (_selected is not BuildType type) return;
		var cell = _container.CellAt(_container.GetGlobalMousePosition());
		_container.SetGhost(type, cell, _dir, _container.At(cell) == null);
	}
}
