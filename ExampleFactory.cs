using Godot;

// Example layout built on the Factory host + building classes:
// source -> 4 belts -> assembler -> 2 output belts (which back up = backpressure).
// This is a starting point to learn from — edit or delete it freely.
public partial class ExampleFactory : FactoryContainer
{
	public override void _Ready()
	{
		Place(new Source(ResourceType.IronOre, Dir.East, ticksPerItem: 4), new Vector2I(0, 2));
		for (int x = 1; x <= 4; x++)
			Place(new Belt(Dir.East), new Vector2I(x, 2));
		Place(new Transformer(Recipe.IronPlate, Dir.East), new Vector2I(5, 2));
		Place(new Belt(Dir.East), new Vector2I(6, 2));
		Place(new Belt(Dir.East), new Vector2I(7, 2));
	}
}
