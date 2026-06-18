using Godot;

public class Source : Building
{
	readonly ResourceType _output;
	readonly Dir _facing;
	readonly int _ticksPerItem;
	int _counter;

	public Source(ResourceType output, Dir facing, int ticksPerItem)
	{
		_output = output; _facing = facing; _ticksPerItem = ticksPerItem;
	}

	public override void Tick(FactoryContainer f)
	{
		if (++_counter < _ticksPerItem) return;
		var next = f.At(Cell + FactoryContainer.DirCell(_facing));
		if (next != null && next.TryInsert(_output)) _counter = 0; // else stay full, retry
	}

	public override void Draw(FactoryContainer f)
	{
		f.DrawCell(Cell, Colors.DarkGreen);
		f.DrawFacing(Cell, _facing, Colors.White, hasInput: false);
	}
}
