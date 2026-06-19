using Godot;

// Sandbox world: a few iron and coal deposits for the player to build on
// (miners -> belts -> smelter). Edit or delete freely.
public partial class ExampleFactory : FactoryContainer
{
	public override void _Ready()
	{
		PlaceNode(ResourceType.IronOre, new Vector2I(2, 2));
		PlaceNode(ResourceType.IronOre, new Vector2I(2, 6));
		PlaceNode(ResourceType.Coal, new Vector2I(5, 2));
		PlaceNode(ResourceType.Coal, new Vector2I(5, 6));
	}
}
