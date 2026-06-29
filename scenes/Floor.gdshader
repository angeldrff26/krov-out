shader_type canvas_item;

// Genera grano digital sobre tus colores planos
float rand(vec2 co) {
    return fract(sin(dot(co.xy, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
    vec4 tex_color = texture(TEXTURE, UV);
    // Cambia el 0.08 para tener más o menos suciedad industrial
    float noise = (rand(UV + TIME * 0.0) - 0.5) * 0.08; 
    COLOR = vec4(tex_color.rgb + noise, tex_color.a);
}
