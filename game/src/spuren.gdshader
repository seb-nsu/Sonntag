shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
// Was einem Fundstück passiert ist, liegt als zweite Schicht darüber: Nässe, Mehl, Farbe, Öl. Gerechnet am Ort im Modell, ohne Abwicklung.
uniform float wet = 0.0;
uniform float algae = 0.0;
uniform float paint = 0.0;
uniform float flour = 0.0;
uniform float dust = 0.0;
uniform float grease = 0.0;
uniform float ring = 0.0;
uniform float confetti = 0.0;
uniform float shavings = 0.0;
uniform float hairs = 0.0;
uniform float seed = 0.0;
uniform vec3 middle = vec3(0.0);
uniform float reach = 0.06;     // halbe kürzere Seite in Metern

varying vec3 at;
varying float up;

float hash(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973) + seed * 0.137);
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float noise(vec3 p) {
	vec3 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

float cloud(vec3 p) {
	return noise(p) * 0.6 + noise(p * 2.7) * 0.28 + noise(p * 6.1) * 0.12;
}

// Abstand zum kurzen Strich in der Zelle, in Metern. id unterscheidet die Striche.
float stroke(vec2 p, float cell, float length_, out float id) {
	vec2 c = floor(p / cell);
	id = hash(vec3(c, 7.0));
	float a = id * 6.283;
	vec2 d = vec2(cos(a), sin(a));
	vec2 q = (fract(p / cell) - 0.5) * cell;
	float along = clamp(dot(q, d), -length_, length_);
	q.x += 0.12 * cell * sin(along / length_ * 2.0) * d.y;
	return length(q - along * d);
}

void vertex() {
	at = VERTEX;
	up = abs(NORMAL.y);     // bei Stoffen zeigen die Normalen teils nach innen
}

void lay(inout vec3 color, inout float cover, vec3 c, float a) {
	color = mix(color, c, a / max(a + cover * (1.0 - a), 0.0001));
	cover = a + cover * (1.0 - a);
}

void fragment() {
	vec3 color = vec3(0.0);
	float cover = 0.0;
	float gloss = 0.9;
	vec2 flat_at = at.xz - middle.xz;
	float id;

	// Nass: dunkler, mit ausgefranstem Rand und Tropfen
	float soaked = smoothstep(0.34, 0.46, cloud(at * 26.0)) * wet;
	lay(color, cover, vec3(0.03, 0.05, 0.07), soaked * 0.42);
	gloss = mix(gloss, 0.12, soaked);

	float weed = smoothstep(0.055, 0.02, abs(cloud(at * 34.0) - 0.5)) * smoothstep(0.42, 0.56, noise(at * 17.0 + 4.0));
	lay(color, cover, mix(vec3(0.05, 0.16, 0.03), vec3(0.16, 0.30, 0.05), noise(at * 90.0)), weed * algae * 0.95);

	// Ein Streifen frische Farbe quer darüber
	float streak = abs(flat_at.x * 0.5 + flat_at.y * 0.87 - reach * 0.35 + 0.004 * sin(flat_at.x * 160.0));
	float brush = smoothstep(0.0095, 0.0075, streak + 0.006 * noise(vec3(flat_at.x * 40.0, flat_at.y * 400.0, 1.0)));
	lay(color, cover, vec3(0.06, 0.34, 0.10), brush * paint * 0.95);
	gloss = mix(gloss, 0.25, brush * paint);

	float top = smoothstep(-0.2, 0.7, up);
	float powder = smoothstep(0.74, 0.98, cloud(at * 24.0) + (0.10 + 0.30 * noise(at * 650.0)) * top);
	lay(color, cover, vec3(0.95, 0.93, 0.88), powder * flour * 0.9);
	lay(color, cover, vec3(0.86, 0.70, 0.38), smoothstep(0.50, 0.75, cloud(at * 34.0 + 9.0) + 0.2 * noise(at * 500.0)) * dust * 0.7);

	// Fett, Öl und Teer: wenige satte Flecken
	float blot = smoothstep(0.70, 0.73, noise(at * 62.0 + 2.0) * 0.86 + noise(at * 190.0) * 0.14);
	lay(color, cover, vec3(0.025, 0.02, 0.02), blot * grease * 0.97);
	gloss = mix(gloss, 0.2, blot * grease);

	float r = length(flat_at - vec2(reach * 0.35, -reach * 0.25)) + 0.0012 * noise(vec3(flat_at * 160.0, 3.0));
	float edge = smoothstep(0.0020, 0.0006, abs(r - 0.0265)) + 0.25 * smoothstep(0.0265, 0.0255, r);
	lay(color, cover, vec3(0.24, 0.11, 0.04), clamp(edge, 0.0, 1.0) * top * ring * 0.8);

	vec2 cell = floor(flat_at / 0.017);
	vec2 off = (vec2(hash(vec3(cell, 1.0)), hash(vec3(cell, 2.0))) - 0.5) * 0.010;
	float dot_ = smoothstep(0.0034, 0.0028, length((fract(flat_at / 0.017) - 0.5) * 0.017 - off)) * step(0.45, hash(vec3(cell, 3.0)));
	float which = hash(vec3(cell, 5.0));
	vec3 bright = which < 0.33 ? vec3(0.80, 0.10, 0.08) : which < 0.66 ? vec3(0.95, 0.68, 0.08) : vec3(0.08, 0.35, 0.62);
	lay(color, cover, bright, dot_ * top * confetti);

	float chip = smoothstep(0.0016, 0.0011, stroke(flat_at, 0.014, 0.0035, id)) * step(0.4, id);
	lay(color, cover, mix(vec3(0.85, 0.62, 0.30), vec3(0.95, 0.80, 0.52), id), chip * top * shavings);

	float hair = smoothstep(0.0008, 0.0004, stroke(flat_at + 0.011, 0.024, 0.0095, id)) * step(0.35, id);
	lay(color, cover, vec3(0.50, 0.17, 0.05), hair * hairs);

	ALBEDO = color;
	ALPHA = cover;
	ROUGHNESS = gloss;
}
