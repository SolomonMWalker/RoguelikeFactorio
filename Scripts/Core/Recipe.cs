using System.Collections.Generic;

public class Recipe
{
	public Dictionary<ResourceType, int> In;
	public ResourceType Out;
	public int Ticks;

	public static readonly Recipe IronBar = new()
	{
		In = new() { { ResourceType.IronOre, 1 }, { ResourceType.Coal, 1 } },
		Out = ResourceType.IronBar,
		Ticks = 8,
	};
}
