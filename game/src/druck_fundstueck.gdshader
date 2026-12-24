shader_type canvas_item;
// Derselbe Druck für das freigestellte Fundstück unter der Lupe. Außen läuft eine dunkle Linie um.
#include "res://src/druck.gdshaderinc"

vec4 over(vec4 c) {
	return vec4(mix(ink, c.rgb, c.a), c.a);
}

void fragment() {
	float unit = max(1.0, 1.0 / TEXTURE_PIXEL_SIZE.y / 720.0);
	vec2 r = 1.3 * unit * TEXTURE_PIXEL_SIZE;
	vec4 c = over(texture(TEXTURE, UV));
	vec4 a = over(texture(TEXTURE, UV - r));
	vec4 b = over(texture(TEXTURE, UV + vec2(r.x, -r.y)));
	vec4 d = over(texture(TEXTURE, UV + vec2(-r.x, r.y)));
	vec4 e = over(texture(TEXTURE, UV + r));
	COLOR = vec4(print_color(c.rgb, lum(a.rgb), lum(b.rgb), lum(d.rgb), lum(e.rgb), UV / TEXTURE_PIXEL_SIZE / unit), max(c.a, max(max(a.a, b.a), max(d.a, e.a))));
}
