shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_disabled;

uniform float glow = 0.0;

void fragment() {
	ALBEDO = COLOR.rgb;
	float a = COLOR.a;
	float neon = step(0.9, a);
	float win = step(0.2, a) * (1.0 - neon);
	vec3 warm = vec3(1.0, 0.82, 0.5);
	EMISSION = (warm * win * 0.9 + COLOR.rgb * neon * 1.6) * glow;
}
