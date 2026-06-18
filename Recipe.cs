using System.Collections.Generic;

public class Recipe
{
	public Dictionary<ResourceType, int> In;
	public ResourceType Out;
	public int Ticks;

	public static readonly Recipe IronPlate = new()
	{
		In = new() { { ResourceType.IronOre, 2 } },
		Out = ResourceType.IronPlate,
		Ticks = 8,
	};
}
