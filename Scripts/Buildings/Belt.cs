using Godot;
using System.Collections.Generic;
using System.Linq;

public class Belt : Building
{
	const float Speed = 0.34f;    // fraction of a cell per tick
	const float Spacing = 0.34f;  // min gap between items -> ~3 per belt

	readonly Dir _facing;
	// pos 0 (entry) -> 1 (exit, in facing direction).
	readonly List<(ResourceType type, float pos)> _items = new();

	public Belt(Dir facing) => _facing = facing;

	public override bool TryInsert(ResourceType type, Vector2I cell)
	{
		if (_items.Any(i => i.pos < Spacing)) return false; // entry blocked
		_items.Add((type, 0f));
		return true;
	}

	public override void Tick(FactoryContainer f)
	{
		// Front (highest pos) first; each item limited by the one ahead.
		_items.Sort((a, b) => b.pos.CompareTo(a.pos));
		for (int i = 0; i < _items.Count; i++)
		{
			float max = (i == 0) ? 1f : _items[i - 1].pos - Spacing;
			_items[i] = (_items[i].type, Mathf.Min(_items[i].pos + Speed, max));
		}

		if (_items.Count > 0 && _items[0].pos >= 1f)
		{
			var target = Cell + FactoryContainer.DirCell(_facing);
			var next = f.At(target);
			if (next != null && next.TryInsert(_items[0].type, target))
				_items.RemoveAt(0);
		}
	}

	public override void Draw(FactoryContainer f)
	{
		f.DrawCell(Cell, new Color(0.85f, 0.78f, 0.45f));
		f.DrawFacing(Cell, _facing, new Color(0.2f, 0.2f, 0.2f), hasInput: true);
		foreach (var it in _items)
			f.DrawItem(Cell, _facing, it.pos, it.type);
	}
}
