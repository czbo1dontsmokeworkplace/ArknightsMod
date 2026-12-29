sampler2D scene : register(s0);
float2 echoViewport, echoCenter, echoPlayer;
float echoRadius, echoForce, echoPulse, echoClock, echoZoom;
float3 echoMoon; // screen-space zenith and protected radius in viewport heights
float3 echoDraw; // pre-impact focus (screen pixels), contraction
float4 echoShock; // epicenter (screen pixels), radius (world pixels), impulse
float4 echoShape; // recoil unit vector, transverse stretch, normalized age

// Bend the world only. The local player and the fighting layer retain their
// positions, even when the singularity crosses directly over the observer.
float4 PixelShaderFunction(float2 uv : TEXCOORD0) : COLOR0
{
    float2 px = uv * echoViewport;
    float2 p = px - echoCenter;
    float d = length(p);
    float r = d / max(echoRadius, 1);
    float shield = smoothstep(48, 148, length(px - echoPlayer) / max(echoZoom, .1));
    float moonDistance = length((uv - echoMoon.xy)*echoViewport)/echoViewport.y;
    shield *= lerp(1, smoothstep(echoMoon.z, echoMoon.z+.096, moonDistance), step(.001,echoMoon.z));
    float envelope = (1 - smoothstep(.37, 1, r)) * shield * echoForce;
    float2 n = p / max(d, 1);
    float2 tangent = float2(-n.y, n.x);
    float2 twice = float2(n.x*n.x - n.y*n.y, 2*n.x*n.y);
    float torsion = dot(twice, float2(cos(echoClock * 1.6), sin(echoClock * 1.6)));
    float spiral = sin(r * 25 - echoClock * 4 + torsion * 2.1);
    float front = r - (.49 - echoPulse * .32) + .023 * torsion;
    float wave = exp(-abs(front) * 23);
    float core = 1 - smoothstep(.04, .44, r);
    float gain = envelope * smoothstep(.0, .12, r);
    float pull = core * 44 + wave * (15 + echoPulse * 40) + spiral * 6;
    float turn = core * 42 + torsion * 10 + spiral * 7 - wave * 27;
    float2 source = uv + (n * pull + tangent * turn) * gain * echoZoom / echoViewport;

    // Contract before contact. Leave the aiming area free of parallax.
    float2 toward = px - echoDraw.xy;
    float pre = echoDraw.z * shield * (1 - smoothstep(120, 790, length(toward) / max(echoZoom, .1)));
    source += toward * (.11 * pre) / echoViewport;
    float2 smear = 0;
    float crush = 0;

    // One outgoing compression front per impact. The advancing edge moves
    // the scenery out, then the trailing low-pressure band pulls it back.
    // These distances use world pixels so zoom won't change the wave speed.
    if (echoShock.w > .001)
    {
        float2 q = (px - echoShock.xy) / max(echoZoom, .1);
        float2 axis = echoShape.xy;
        float2 normal = float2(-axis.y, axis.x);
        float transverse = dot(q, normal) / max(1, echoShape.z);
        float2 warped = axis * dot(q, axis) + normal * transverse;
        float range = length(warped);
        float2 ray = warped / max(range, 1);
        float width = 37 + 49 * echoShape.w;
        float delta = (range - echoShock.z) / width;
        float compression = exp(-delta*delta*1.3);
        float trough = exp(-abs(delta + 1.46)*1.5);
        float force = echoShock.w * shield;
        float blast = exp(-echoShape.w * 9) * (1 - smoothstep(220, 880, range));
        crush = force * (.44 * blast + .32 * trough);
        float push = (compression - .72 * trough) * 59 + blast * 30;
        source -= ray * push * force * echoZoom / echoViewport;
        smear = ray * (blast * 19 + compression * 8) * force * echoZoom / echoViewport;
    }

    // A split edge only at the moving caustic. Leave the distant sky untouched.
    float2 offset = n * gain * (core + wave) * 3.8 * echoZoom / echoViewport;
    float2 border = .5 / echoViewport;
    float4 color = tex2D(scene, clamp(source, border, 1-border));
    float3 secondary = tex2D(scene, clamp(source + offset, border, 1-border)).rgb;
    color.rgb = lerp(color.rgb, secondary, float3(.18,.53,.86));
    if (echoShock.w > .001)
    {
        float3 trail = tex2D(scene, clamp(source + smear, border, 1-border)).rgb;
        float3 tail = tex2D(scene, clamp(source + smear * 2.3, border, 1-border)).rgb;
        color.rgb = color.rgb * .62 + trail * .25 + tail * .13;
    }
    color.rgb *= 1 - saturate(crush + .52 * pre);
    color.rgb *= 1 - saturate(envelope * (.10 + .75 * core + .62 * wave));
    float edge = exp(-abs(front - .018) * 360);
    float ghost = exp(-abs(front - .061) * 168);
    float3 fringe = float3(.15,.43,1) * (.57 * edge + .06 * wave)
                  + float3(.51,.095,1) * (.28 * ghost + .055 * wave);
    color.rgb += fringe * gain * (.63 + .37*spiral);
    return color;
}

technique DarkPlasmaKamuiVortex
{
    pass Pass1
    {
        PixelShader = compile ps_3_0 PixelShaderFunction();
    }
}
