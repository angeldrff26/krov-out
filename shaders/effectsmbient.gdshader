shader_type canvas_item;

// Controles desde el Inspector
uniform sampler2D SCREEN_TEXTURE : hint_screen_texture, filter_linear_mipmap;
uniform sampler2D noise_texture : repeat_enable, filter_linear;

uniform vec4 toxic_color : source_color = vec4(0.3, 0.7, 0.1, 1.0); // Verde radiactivo
uniform float color_intensity : hint_range(0.0, 1.0) = 0.4;
uniform float noise_intensity : hint_range(0.0, 1.0) = 0.25;
uniform vec2 noise_speed = vec2(0.03, 0.01);
uniform float vignette_intensity : hint_range(0.0, 2.0) = 0.8;

void fragment() {
    // 1. Obtener la imagen base del juego
    vec4 screen_color = texture(SCREEN_TEXTURE, SCREEN_UV);
    
    // 2. Crear movimiento para el gas/humo usando el ruido
    vec2 moving_uv1 = UV + noise_speed * TIME;
    vec2 moving_uv2 = UV - noise_speed * TIME * 0.7; // Capa secundaria cruzada
    
    float noise1 = texture(noise_texture, moving_uv1).r;
    float noise2 = texture(noise_texture, moving_uv2).r;
    float combined_noise = (noise1 + noise2) * 0.5;
    
    // 3. Aplicar el tinte contaminado basado en el ruido
    vec3 tinted_scene = mix(screen_color.rgb, toxic_color.rgb, color_intensity * combined_noise);
    
    // 4. Efecto de Viñeta (oscurecer/contaminar las esquinas)
    vec2 uv_centered = UV * (1.0 - UV.yx);
    float vignette = uv_centered.x * uv_centered.y * 15.0;
    vignette = clamp(pow(vignette, vignette_intensity), 0.0, 1.0);
    
    // Mezclar la viñeta (puedes hacer que las esquinas sean oscuras o del color tóxico)
    vec3 final_color = mix(tinted_scene * vignette, tinted_scene, 0.3);

    // Añadir un extra de neblina brillante sutil
    final_color += toxic_color.rgb * combined_noise * noise_intensity;
    
    COLOR = vec4(final_color, screen_color.a);
}