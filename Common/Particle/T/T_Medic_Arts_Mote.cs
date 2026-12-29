using System;
using ArknightsMod.Content.Projectiles.Medic.Arts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArknightsMod.Common.Particle.T;

// One source sprite per particle. Atlas frames are selected at draw time.
public sealed class T_Medic_Arts_Mote : global::ArknightsMod.Common.Particle.Particle
{
    public override string TexturePath => MedicArtsVfx.Root + "star_02";
    public override SamplerState DrawSamplerState => SamplerState.LinearClamp;
    private readonly string sprite;
    private readonly Color end;
    private readonly Vector2 extent;
    private readonly float growth, spin;
    private readonly int delay;

    internal T_Medic_Arts_Mote(string sprite, Vector2 at, Vector2 velocity, Vector2 extent,
        Color start, Color end, int life, float opacity, float angle, float growth, float spin, int delay)
    {
        this.sprite = sprite;
        Position = at;
        Velocity = velocity;
        this.extent = extent;
        Color = start;
        this.end = end;
        Lifetime = life + delay;
        Opacity = opacity;
        Rotation = angle;
        this.growth = growth;
        this.spin = spin;
        this.delay = delay;
        if (delay > 0) Position -= velocity * delay;
    }

    public override void Update()
    {
        if (Time <= delay) return;
        Velocity *= .94f;
        Rotation += spin;
    }

    public override void Draw()
    {
        if (Time < delay) return;
        float t = (Time - delay) / (float)(Lifetime - delay);
        float fade = Math.Min(1f, (Time - delay + 1) / 3f) * (1 - t * t);
        MedicArtsVfx.Sprite(sprite, Position, extent * (1 + growth * t),
            Color.Lerp(Color, end, t), Opacity * fade, Rotation, Time - delay);
    }
}
