using Godot;
using System.Collections.Generic;

// One method, TryInsert, is the entire interconnect: backpressure and routing
// fall out of it returning false when the receiver is full.
public abstract class Building
{
	public Vector2I Cell;             // anchor (min corner)
	public virtual int Width => 1;
	public virtual int Height => 1;

	// Every grid cell this building occupies.
	public IEnumerable<Vector2I> Footprint()
	{
		for (int y = 0; y < Height; y++)
			for (int x = 0; x < Width; x++)
				yield return new Vector2I(Cell.X + x, Cell.Y + y);
	}

	public abstract void Tick(FactoryContainer f);
	// cell = the occupied cell an item is being inserted into (matters for multi-tile I/O).
	public virtual bool TryInsert(ResourceType type, Vector2I cell) => false;
	public abstract void Draw(FactoryContainer f);
}
