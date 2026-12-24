shader_type canvas_item;
// Liegt nur über dem Büro, nicht über dem Papier davor.
#include "res://src/druck.gdshaderinc"
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;

void fragment() {
	float unit = max(1.0, 1.0 / SCREEN_PIXEL_SIZE.y / 720.0);
	vec2 r = 1.1 * unit * SCREEN_PIXEL_SIZE;
	COLOR = vec4(print_color(texture(screen, SCREEN_UV).rgb, lum(texture(screen, SCREEN_UV - r).rgb), lum(texture(screen, SCREEN_UV + vec2(r.x, -r.y)).rgb),
		lum(texture(screen, SCREEN_UV + vec2(-r.x, r.y)).rgb), lum(texture(screen, SCREEN_UV + r).rgb), SCREEN_UV / SCREEN_PIXEL_SIZE / unit), 1.0);
}
