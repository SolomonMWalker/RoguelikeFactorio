using Godot;

public partial class Level : Node2D
{
	public override void _UnhandledInput(InputEvent @event)
	{
		// ui_cancel is bound to Escape by default.
		if (@event.IsActionPressed("ui_cancel"))
			GetTree().Quit();
	}
}
