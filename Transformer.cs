using Godot;
using System.Collections.Generic;
using System.Linq;

public class Transformer : Building
{
	readonly Recipe _recipe;
	readonly Dir _facing;
	readonly Dictionary<ResourceType, int> _input = new();
	int _craftCounter = -1;     // -1 = idle
	bool _hasOutput;

	public Transformer(Recipe recipe, Dir facing) { _recipe = recipe; _facing = facing; }

	public override bool TryInsert(ResourceType type)
	{
		if (!_recipe.In.ContainsKey(type)) return false;
		int have = _input.GetValueOrDefault(type);
		if (have >= _recipe.In[type] * 2) return false; // small input buffer cap
		_input[type] = have + 1;
		return true;
	}

	public override void Tick(FactoryContainer f)
	{
		// Eject finished output downstream before doing anything else.
		if (_hasOutput)
		{
			var next = f.At(Cell + FactoryContainer.DirCell(_facing));
			if (next != null && next.TryInsert(_recipe.Out)) _hasOutput = false;
			else return; // output port blocked -> stall
		}

		if (_craftCounter < 0 && CanCraft())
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

	bool CanCraft() => _recipe.In.All(kv => _input.GetValueOrDefault(kv.Key) >= kv.Value);

	public override void Draw(FactoryContainer f)
	{
		var c = _craftCounter > 0 ? Colors.Orange : Colors.SaddleBrown;
		f.DrawCell(Cell, c);
		f.DrawFacing(Cell, _facing, Colors.White, hasInput: true);
	}
}
