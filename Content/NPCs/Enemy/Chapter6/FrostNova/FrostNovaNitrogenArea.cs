using System;
using System.Collections.Generic;
using ArknightsMod.Common.Particle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Chapter6.FrostNova;

// RR SHPC EssenceofSnowEffect + EssenceofSnow_N2, restricted to presentation.
// Keep the original additive pulses, squishy lights and vanilla Item105 sound,
// then reuse the existing verbatim N2 50-frame 280→560 pixel vapor emitter.
public sealed class FrostNovaNitrogenArea : ModSystem
{
    internal const string Art = FrostNovaVisuals.Assets + "Assets/Eleum/";
    private sealed class Cloud { internal Vector2 Center, Velocity; internal int Age; }
    private static readonly List<Cloud> clouds = new(2);
    internal static int Count => clouds.Count;
    private static readonly Color Ice = new(120, 220, 255);

    internal static bool Begin(Vector2 position, Vector2 moment)
    {
        if (Main.dedServ || !FrostNovaVisuals.Visible(position, 800) || clouds.Count >= 2) return false;
        foreach (var cloud in clouds)
            if (cloud.Age < 36 && Vector2.DistanceSquared(cloud.Center, position) < 102 * 102) return false;

        clouds.Add(new Cloud { Center = position, Velocity = moment });
        PlayBurst(position, moment, 1f);
        return true;
    }

    // The sword gets the same Eleum layers at a fixed footprint; it owns its own
    // emission timer and never enters the boss's moving/expanding cloud list.
    internal static void BeginFixed(Vector2 position, Vector2 axis, float size)
    {
        if (Main.dedServ || !FrostNovaVisuals.Visible(position, 800)) return;
        PlayBurst(position, axis, size / 280f);
    }

    private static void PlayBurst(Vector2 position, Vector2 moment, float artScale)
    {
        SoundEngine.PlaySound(SoundID.Item105, position);
        for (int i = 0; i < 3 && FrostNovaColdMistSystem.Room; i++)
            new NitrogenPulse(position, i, Main.rand.NextFloat(-10f, 10f), Ice, artScale).Spawn();

        Vector2 axis = moment.SafeNormalize(Vector2.UnitX);
        Vector2 side = axis.RotatedBy(MathHelper.PiOver2);
        float time = (float)Main.GameUpdateCount * .18f;
        for (int i = 0; i < 28 && FrostNovaColdMistSystem.Room; i++)
        {
            float fraction = i / 27f;
            Vector2 at = position + (side * Main.rand.NextFloat(-6f, 6f) + axis * Main.rand.NextFloat(-12f, 12f) * .25f) * artScale;
            float angle = MathHelper.Lerp(-.6f, .6f, fraction) + MathF.Sin(time + fraction * MathHelper.Pi) * .25f;
            Vector2 moving = axis.RotatedBy(angle) * Main.rand.NextFloat(6f, 13f) * artScale;
            new NitrogenLight(at, moving, Color.Lerp(Ice, Color.White, Main.rand.NextFloat()),
                Main.rand.NextFloat(.9f, 1.5f) * artScale, Main.rand.Next(28, 45), artScale).Spawn();
        }
        for (int i = 0; i < 20; i++)
        {
            Vector2 moving = axis.RotatedByRandom(.7f) * Main.rand.NextFloat(2f, 6f) * artScale;
            var d = Dust.NewDustPerfect(position + Main.rand.NextVector2Circular(8f, 8f) * artScale,
                Main.rand.NextBool(2) ? DustID.IceTorch : DustID.GemDiamond, moving, 0,
                Color.Lerp(new Color(180, 240, 255), Color.White, Main.rand.NextFloat()), Main.rand.NextFloat(1f, 1.6f) * artScale);
            d.noGravity = true;
        }
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.gamePaused) return;
        for (int i = clouds.Count - 1; i >= 0; i--)
        {
            Cloud c = clouds[i];
            c.Age++;
            FrostNovaColdMistSystem.EmitSnowFrame(c.Center, c.Age);
            c.Velocity *= .8f;
            c.Center += c.Velocity;
            if (c.Age == 50) clouds.RemoveAt(i);
        }
    }

    public override void OnWorldUnload() => clouds.Clear();
    public override void Unload() => clouds.Clear();
}

// Equivalent to the three CustomPulse calls made on NewLegendSHPB.OnKill
// for Eleum (factor 1.35); no additional shock rings or combat content.
public sealed class NitrogenPulse : Particle
{
    private readonly int layer;
    private readonly float artScale;
    private readonly Color tint;
    private static readonly string[] Sprites = { "BloomCircle", "BloomRing", "PlasmaExplosion" };
    public override string TexturePath => FrostNovaNitrogenArea.Art + "BloomCircle";
    public override BlendState DrawBlendState => BlendState.Additive;
    public NitrogenPulse(Vector2 position, int layer, float rotation, Color tint, float artScale = 1f)
    { Position=position; Rotation=rotation; Lifetime=30; Scale=.07f*1.35f*artScale; this.layer=layer; this.tint=tint; this.artScale=artScale; Opacity=0f; }
    public override void Update()
    {
        float remaining = 1 - MathHelper.Clamp(LifetimeRatio,0,1);
        float curve = 1 - remaining*remaining*remaining*remaining;
        float fade = MathF.Cos(LifetimeRatio * MathHelper.PiOver2) * (layer == 0 ? .65f : layer == 1 ? .8f : .75f);
        Scale = MathHelper.Lerp(.07f*1.35f, .33f*1.35f, curve) * artScale;
        Color = tint * fade;
        Opacity = fade;
        Lighting.AddLight(Position, Color.ToVector3());
    }
    public override void Draw()
    {
        Texture2D art = ModContent.Request<Texture2D>(FrostNovaNitrogenArea.Art + Sprites[layer], ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        Main.spriteBatch.Draw(art, Position - Main.screenPosition, null, Color * Opacity,
            Rotation, art.Size()*.5f, Scale*.33f, SpriteEffects.None,0f);
    }
}

public sealed class NitrogenLight : Particle
{
    public override string TexturePath => FrostNovaNitrogenArea.Art + "Light";
    public override BlendState DrawBlendState => BlendState.Additive;
    private readonly float artScale;
    public NitrogenLight(Vector2 at, Vector2 v, Color color, float scale, int age, float artScale = 1f)
    { Position=at; Velocity=v; Color=color; Scale=scale; Lifetime=age; Direction=1; Opacity=0; this.artScale=artScale; }
    public override void Update()
    {
        Vector2 previous=Velocity;
        float t=LifetimeRatio, wave=MathF.Sin(t*MathHelper.Pi);
        Velocity *= t >= .34f ? .93f : 1.02f;
        Position += previous - Velocity; // source particle manager moves before update
        Opacity=t>.5f ? wave*.2f+.8f : wave;
        Scale *= .95f;
    }
    public override void Draw()
    {
        var bloom=ModContent.Request<Texture2D>(FrostNovaNitrogenArea.Art+"BloomCircle", ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        float squish=Math.Clamp(Velocity.Length()/(10f*artScale),1f,3f);
        Vector2 scale=new(Scale-Scale*squish*.3f,Scale*squish);
        float angle=Velocity.ToRotation()+MathHelper.PiOver2;
        Vector2 at=Position-Main.screenPosition;
        Main.spriteBatch.Draw(bloom,at,null,Color*(Opacity*.8f),angle,bloom.Size()*.5f,scale*2f*(Texture.Height/(float)bloom.Height),SpriteEffects.None,0f);
        Main.spriteBatch.Draw(Texture,at,null,Color*(Opacity*.8f),angle,Texture.Size()*.5f,scale*1.1f,SpriteEffects.None,0f);
        Main.spriteBatch.Draw(Texture,at,null,Microsoft.Xna.Framework.Color.White*(Opacity*.9f),angle,Texture.Size()*.5f,scale,SpriteEffects.None,0f);
    }
}
