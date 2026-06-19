using Godot;
using System.Collections.Generic;
using System.Linq;

// Abstract crafter: consumes recipe inputs into a shared buffer, crafts over N ticks,
// ejects the output downstream from its output cell. Children define footprint,
// which cells accept input, which cell emits output, and how to draw.
public abstract class Transformer : Building
{
	protected readonly Recipe _recipe;
	protected readonly Dir _facing;
	readonly Dictionary<ResourceType, int> _input = new();
	int _craftCounter = -1;     // -1 = idle
	bool _hasOutput;

	protected Transformer(Recipe recipe, Dir facing) { _recipe = recipe; _facing = facing; }

	protected abstract IEnumerable<Vector2I> InputCells();
	protected abstract Vector2I OutputCell();
	protected bool Crafting => _craftCounter > 0;   // for Draw color

	public override bool TryInsert(ResourceType type, Vector2I cell)
	{
		if (!InputCells().Contains(cell) || !_recipe.In.ContainsKey(type)) return false;
		if (_input.GetValueOrDefault(type) >= _recipe.In[type] * 2) return false; // small buffer cap
		_input[type] = _input.GetValueOrDefault(type) + 1;
		return true;
	}

	public override void Tick(FactoryContainer f)
	{
		// Eject finished output downstream before doing anything else.
		if (_hasOutput)
		{
			var dst = OutputCell() + FactoryContainer.DirCell(_facing);
			var next = f.At(dst);
			if (next != null && next.TryInsert(_recipe.Out, dst)) _hasOutput = false;
			else return; // output port blocked -> stall
		}

		if (_craftCounter < 0 && _recipe.In.All(kv => _input.GetValueOrDefault(kv.Key) >= kv.Value))
		{
			foreach (var kv in _recipe.In) _input[kv.Key] -= kv.Value;
			_craftCounter = _recipe.Ticks;
		}

		if (_craftCounter > 0 && --_craftCounter == 0)
		{
			_craftCounter = -1;
			_hasOutput = true;
		}
	}
}
