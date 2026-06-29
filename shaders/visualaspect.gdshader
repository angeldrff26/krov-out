shader_type canvas_item;

uniform sampler2D SCREEN_TEXTURE : hint_screen_texture, filter_nearest;

void fragment() {
    // 1. Color base (nítido)
    vec4 color = texture(SCREEN_TEXTURE, SCREEN_UV);
    
    // 2. DESATURACIÓN "DEPRESIVA" (Sutil)
    // En lugar de gris total, solo bajamos la intensidad de los colores un 30%
    float luma = dot(color.rgb, vec3(0.299, 0.587, 0.114));
    vec3 muted_color = mix(color.rgb, vec3(luma), 0.35);
    
    // 3. TINTE "CIELO NUBLADO" (Verde-Gris muy suave)
    // Esto quita lo "limpio" del dibujo digital sin oscurecerlo
    vec3 grunge_tint = muted_color * vec3(0.95, 0.98, 1.0);
    
    // 4. TEXTURA GRUNGE ESTÁTICA (Muy fina)
    // Un grano que no se mueve para que no canse, pero que "ensucia" el píxel
    float noise = (fract(sin(dot(SCREEN_UV, vec2(12.9898, 78.233))) * 43758.5453) - 0.5) * 0.03;
    vec3 final_rgb = grunge_tint + noise;
    
    // 5. AJUSTE DE NEGROS (Destacar el negro sin perder detalle)
    // Esto hace que los bordes de tus dibujos (outlines) se vean más firmes
    final_rgb = smoothstep(-0.02, 1.02, final_rgb); 

    COLOR = vec4(final_rgb, color.a);
}
