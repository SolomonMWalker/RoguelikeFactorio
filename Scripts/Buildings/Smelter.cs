using Godot;
using System.Collections.Generic;

// 3x3 transformer: two inputs on the back edge, one output on the facing edge.
// Smelts 1 IronOre + 1 Coal -> 1 IronBar.
public class Smelter : Transformer
{
	public override int Width => 3;
	public override int Height => 3;

	public Smelter(Dir facing) : base(Recipe.IronBar, facing) { }

	protected override Vector2I OutputCell() => FactoryContainer.EdgeCenter(Cell, 3, 3, _facing);

	protected override IEnumerable<Vector2I> InputCells()
	{
		var (a, b) = FactoryContainer.BackInputs(Cell, 3, 3, _facing);
		yield return a;
		yield return b;
	}

	public override void Draw(FactoryContainer f)
	{
		var c = Crafting ? Colors.Orange : Colors.SaddleBrown;
		foreach (var cell in Footprint()) f.DrawCell(cell, c);
		f.DrawFacingArrow(OutputCell(), _facing, Colors.White);
		foreach (var cell in InputCells()) f.DrawInputNotch(cell, _facing, Colors.White);
	}
}
