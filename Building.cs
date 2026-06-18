using Godot;

// One method, TryInsert, is the entire interconnect: backpressure and routing
// fall out of it returning false when the receiver is full.
public abstract class Building
{
	public Vector2I Cell;
	public abstract void Tick(FactoryContainer f);
	public virtual bool TryInsert(ResourceType type) => false;
	public abstract void Draw(FactoryContainer f);
}
