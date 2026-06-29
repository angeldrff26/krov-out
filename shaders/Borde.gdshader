shader_type canvas_item;

uniform vec4 line_color : source_color = vec4(0.72, 0.62, 0.38, 1.0); // Dorado por defecto
uniform float line_thickness : hint_range(0.0, 10.0) = 1.0;

void fragment() {
	vec2 size = TEXTURE_PIXEL_SIZE * line_thickness;
	
	// Muestrear los 4 lados vecinos pixelados
	float alpha = texture(TEXTURE, UV).a;
	alpha += texture(TEXTURE, UV + vec2(0.0, -size.y)).a;
	alpha += texture(TEXTURE, UV + vec2(0.0, size.y)).a;
	alpha += texture(TEXTURE, UV + vec2(-size.x, 0.0)).a;
	alpha += texture(TEXTURE, UV + vec2(size.x, 0.0)).a;
	
	vec4 final_color = texture(TEXTURE, UV);
	if (final_color.a == 0.0 && alpha > 0.0) {
		COLOR = line_color;
	} else {
		COLOR = final_color;
	}
}