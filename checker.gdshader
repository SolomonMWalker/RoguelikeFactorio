shader_type canvas_item;

// Grid-aligned checkerboard keyed to world position at Factory.CellSize (64px).
uniform vec4 color_a : source_color = vec4(0.16, 0.16, 0.19, 1.0);
uniform vec4 color_b : source_color = vec4(0.21, 0.21, 0.25, 1.0);
uniform float cell = 64.0;

varying vec2 world_pos;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	COLOR = mix(color_a, color_b, mod(floor(world_pos.x / cell) + floor(world_pos.y / cell), 2.0));
}
