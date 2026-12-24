// Druck: wenige Farben, Raster und dunkle Umrisslinien, wie ein altes Plakat.
uniform float cell = 3.0;
uniform float levels = 5.0;
uniform float line = 0.8;
uniform vec3 ink : source_color = vec3(0.075, 0.055, 0.075);

float lum(vec3 c) {
	return dot(c, vec3(0.30, 0.59, 0.11));
}

// Rasterpunkte im Winkel von 45 Grad, 0 bis 1
float dots(vec2 at) {
	vec2 p = mat2(vec2(0.7071, -0.7071), vec2(0.7071, 0.7071)) * at * PI / cell;
	return 0.5 + 0.25 * (sin(p.x) + sin(p.y));
}

// c ist der Bildpunkt, a bis e seine vier Nachbarn über Eck, at der Ort in Bildpunkten von 720 Zeilen
vec3 print_color(vec3 c, float a, float b, float d, float e, vec2 at) {
	// Umrisse, wo sich die Helligkeit sprunghaft ändert
	float around = (a + b + d + e) * 0.25;
	float edge = length(vec2(a + d - b - e, a + b - d - e)) / (0.16 + around);

	// Farbe behalten, Helligkeit in Stufen mit Raster dazwischen
	float l = pow(clamp(lum(c), 0.0, 1.0), 0.85);
	float stepped = l * (levels - 1.0);
	float low = floor(stepped);
	float t = smoothstep(-0.10, 0.10, (stepped - low) - mix(0.12, 0.88, dots(at)));
	float tone = (low + t) / (levels - 1.0);
	vec3 hue = mix(vec3(1.0), c / max(lum(c), 0.02), 1.15);
	vec3 printed = mix(ink, vec3(0.98, 0.91, 0.77) * hue, tone);
	return clamp(mix(printed, ink, smoothstep(0.45, 1.1, edge) * line), 0.0, 1.0);
}
