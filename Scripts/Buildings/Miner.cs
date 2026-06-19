using Godot;

// Extracts a resource node's output every N ticks into the cell it faces.
// ponytail: identical mechanics to the old Source; the node-vs-freespawn
// difference lives entirely in placement (BuildController), not here.
public class Miner : Building
{
	readonly ResourceType _output;
	readonly Dir _facing;
	readonly int _ticksPerItem;
	int _counter;

	public Miner(ResourceType output, Dir facing, int ticksPerItem)
	{
		_output = output; _facing = facing; _ticksPerItem = ticksPerItem;
	}

	public override void Tick(FactoryContainer f)
	{
		if (++_counter < _ticksPerItem) return;
		var target = Cell + FactoryContainer.DirCell(_facing);
		var next = f.At(target);
		if (next != null && next.TryInsert(_output, target)) _counter = 0; // else stay full, retry
	}

	public override void Draw(FactoryContainer f)
	{
		f.DrawCell(Cell, Colors.DimGray);
		f.DrawFacing(Cell, _facing, Colors.White, hasInput: false);
	}
}
