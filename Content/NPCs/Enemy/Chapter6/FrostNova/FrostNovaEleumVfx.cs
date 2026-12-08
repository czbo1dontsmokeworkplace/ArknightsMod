using System;
using System.Collections.Generic;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;

internal enum EleumCue : byte { BurstShard, GroundSplash, Accessory }

// RR SHPC's EssenceofSnowEffect impact fans icy squishy lights and vanilla ice dust,
// then EssenceofSnow_N2 opens the expanding MediumMist/HeavySmoke envelope. These
// are presentation-only adaptations: no visual emitter is a damage projectile.
public sealed class FrostNovaEleumVfx : ModSystem
{
    private sealed class Plume
    {
        internal Vector2 Center, Momentum, Axis;
        internal EleumCue Cue;
        internal int Age;
    }

    private static readonly List<Plume> Live = new(4);
    internal static int ActiveCount => Live.Count;
    private static readonly Color Cyan = new(120, 220, 255), Ice = new(221, 248, 255);
    private const int MaxParticles = 1250;
    private static bool Room => ParticleManager.activeParticles.Count < MaxParticles;
    private static int Duration(EleumCue cue) => cue == EleumCue.Accessory ? 19 : 37;

    internal static bool Begin(Vector2 at, Vector2 forward, EleumCue cue)
    {
        if (Main.dedServ || !FrostNovaVisuals.Visible(at, 600) || !Room || Live.Count >= 4)
            return false;

        int overlapRadius = cue == EleumCue.Accessory ? 75 : 96;
        foreach (Plume p in Live)
            if (Vector2.DistanceSquared(at, p.Center) < overlapRadius * overlapRadius)
                return false;
        if (cue == EleumCue.Accessory && Live.FindAll(p => p.Cue == EleumCue.Accessory).Count >= 2)
            return false;

        Vector2 axis = forward.SafeNormalize(-Vector2.UnitY);
        var plume = new Plume { Center = at, Axis = axis, Momentum = axis * 2.7f, Cue = cue };
        Live.Add(plume);
        Scatter(plume);
        ColdWake(plume);
        return true;
    }

    private static void Scatter(Plume plume)
    {
        int count = plume.Cue == EleumCue.Accessory ? 9 : plume.Cue == EleumCue.GroundSplash ? 25 : 23;
        int dustCount = plume.Cue == EleumCue.Accessory ? 5 : 13;
        bool low = plume.Cue == EleumCue.Accessory;
        Vector2 axis = plume.Axis, normal = axis.RotatedBy(MathHelper.PiOver2);
        float span = plume.Cue == EleumCue.GroundSplash ? 1.21f : .61f;
        for (int i = 0; i < count && Room; i++)
        {
            float index = i / (float)(count - 1);
            Vector2 pos = plume.Center + normal * Main.rand.NextFloat(-9f, 9f)
                + axis * Main.rand.NextFloat(-3f, 5f);
            Vector2 direction = axis.RotatedBy(MathHelper.Lerp(-span, span, index)
                + MathF.Sin(index * MathHelper.Pi) * .2f);
            Vector2 velocity = direction * Main.rand.NextFloat(4f, low ? 7f : 12.5f);
            new FrostNovaEleumStreak(pos, velocity, Color.Lerp(Cyan, Ice, Main.rand.NextFloat()),
                Main.rand.NextFloat(low ? .62f : .91f, low ? .88f : 1.39f), Main.rand.Next(low ? 20 : 26, low ? 28 : 42)).Spawn();
        }
        for (int i = 0; i < dustCount; i++)
        {
            Vector2 velocity = axis.RotatedByRandom(span) * Main.rand.NextFloat(1.2f, low ? 4f : 6f);
            Dust p = Dust.NewDustPerfect(plume.Center + Main.rand.NextVector2Circular(8f, 6f),
                Main.rand.NextBool() ? DustID.IceTorch : DustID.GemDiamond, velocity,
                0, Color.Lerp(Cyan, Ice, Main.rand.NextFloat()), Main.rand.NextFloat(.75f, low ? 1.1f : 1.5f));
            p.noGravity = true;
        }
    }

    private static void ColdWake(Plume p)
    {
        bool low = p.Cue == EleumCue.Accessory;
        float t = p.Age / (float)Duration(p.Cue);
        float radius = MathHelper.Lerp(low ? 12 : 24, low ? 39 : 102, t);
        int count = low ? 3 : 5;
        Vector2 normal = p.Axis.RotatedBy(MathHelper.PiOver2);
        for (int i = 0; i < count && Room; i++)
        {
            // A filled, drifting splash/spool instead of a uniform ring or beam.
            Vector2 sample = Main.rand.NextVector2Circular(radius, radius * .58f);
            Vector2 at = p.Center + p.Axis * sample.X + normal * sample.Y;
            Vector2 drift = new(Main.rand.NextFloat(-1.2f, 1.2f), Main.rand.NextFloat(-4f, -1.65f));
            new FrostNovaMediumMist(at, drift + p.Momentum * .15f, Color.Lerp(Cyan, Ice, .56f) * .71f, Color.Transparent,
                Main.rand.NextFloat(low ? .25f : .44f, low ? .43f : .86f), Main.rand.NextFloat(111f, low ? 165f : 218f)).Spawn();
            if ((i & 1) == 0 && Room)
                new FrostNovaHeavySmoke(at, drift * .51f + p.Momentum * .17f,
                    Color.Lerp(Cyan, Color.WhiteSmoke, .66f), low ? 16 : 24,
                    Main.rand.NextFloat(low ? .27f : .61f, low ? .49f : 1.05f),
                    low ? .29f : .35f, 0f, true).Spawn();
        }
    }

    public override void PostUpdateEverything()
    {
        if(Main.dedServ || Main.gamePaused) return;
        for(int i = Live.Count - 1; i >= 0; i--)
        {
            Plume p = Live[i];
            if (++p.Age >= Duration(p.Cue)) { Live.RemoveAt(i); continue; }
            p.Center += p.Momentum;
            p.Momentum *= .8f;
            if (p.Age % (p.Cue == EleumCue.Accessory ? 5 : 4) == 0 && Room) ColdWake(p);
        }
    }
    public override void OnWorldUnload() => Live.Clear();
    public override void Unload() => Live.Clear();
}

public sealed class FrostNovaEleumStreak : Particle
{
    public override string TexturePath => "Terraria/Images/Extra_" + ExtrasID.ThePerfectGlow;
    public override BlendState DrawBlendState => BlendState.Additive;
    public FrostNovaEleumStreak(Vector2 center, Vector2 velocity, Color color, float scale, int life)
    { Position=center; Velocity=velocity; Color=color; Scale=scale; Lifetime=life; Direction=1; }
    public override void Update()
    {
        float t = LifetimeRatio;
        Velocity *= t < .34f ? 1.02f : .93f;
        Rotation = Velocity.ToRotation();
        Opacity = MathHelper.Clamp(MathF.Sin(t * MathHelper.Pi) * 1.21f + .13f, 0f, 1f);
        Scale *= .974f;
    }
    public override void Draw()
    {
        float stretch = MathHelper.Clamp(Velocity.Length() * 1.27f, 2.9f, 17f);
        Vector2 at = Position - Main.screenPosition, origin = Texture.Size() * .5f;
        Vector2 shape = new Vector2(6.2f + stretch, 4.8f) * Scale / Texture.Size();
        Main.spriteBatch.Draw(Texture, at, null, Color * (.81f * Opacity), Rotation, origin, shape * 2.24f, SpriteEffects.None, 0);
        Main.spriteBatch.Draw(Texture, at, null, Microsoft.Xna.Framework.Color.White * (.9f * Opacity), Rotation, origin, shape, SpriteEffects.None, 0);
    }
}
