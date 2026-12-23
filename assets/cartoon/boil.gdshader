shader_type canvas_item;
// "Line boil": nudges a character's edges a little, a few times a second, as if the ink were redrawn each time.
// Only the edge moves. Deep inside the body (faces) the picture stays put.

uniform float texels = 8.0;  // texture pixels per game unit
uniform float amount = 0.5;  // how far the ink moves, in game units
uniform float size = 4.5;    // length of one wobble, in game units
uniform float rate = 7.0;    // redraws per second
uniform float seed = 0.0;    // so neighbours don't wobble in step

varying vec4 tint;

void vertex() {
	tint = COLOR;
}

float hash(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float wave(vec2 p, float layer) {
	vec2 c = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(vec3(c, layer)), hash(vec3(c + vec2(1.0, 0.0), layer)), f.x),
		mix(hash(vec3(c + vec2(0.0, 1.0), layer)), hash(vec3(c + vec2(1.0, 1.0), layer)), f.x), f.y) * 2.0 - 1.0;
}

void fragment() {
	// Measured from the sprite's centre, so stacked sprites (body and worn items) move together.
	vec2 p = (UV - 0.5) / TEXTURE_PIXEL_SIZE / texels / size + 50.0;
	float layer = mod(floor(TIME * rate + seed), 97.0) * 2.0 + seed * 13.0;
	// How deep inside the body we are, from a blurry look at the surroundings. It has to fade gently,
	// or neighbouring pixels jump by different amounts and the ink breaks up.
	vec2 reach = TEXTURE_PIXEL_SIZE * texels * 1.4;
	float lod = log2(texels * 1.5);
	float inside = 0.25 * (textureLod(TEXTURE, UV + reach, lod).a + textureLod(TEXTURE, UV - reach, lod).a
		+ textureLod(TEXTURE, UV + vec2(reach.x, -reach.y), lod).a + textureLod(TEXTURE, UV + vec2(-reach.x, reach.y), lod).a);
	float edge = 1.0 - smoothstep(0.6, 1.0, inside);
	vec2 push = vec2(wave(p, layer), wave(p, layer + 1.0)) * amount * texels * edge;
	COLOR = texture(TEXTURE, UV + push * TEXTURE_PIXEL_SIZE) * tint;
}