using ArknightsMod.Common.Particle.T;
using System;
using System.Collections.Generic;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

// CLCBLightingBoltsSystem reference: flower paths, geometric bursts and constellation
// stars. Local implementation; PrettySparkle, Dust and Arknights particles have
// separate registration paths. No CLCB/Calamity runtime calls or assets.
internal static class MostimaGrandClockVfx
{
    internal const int DecorationCount = 18;
    private static readonly ParticlePool<T_Lighting_Bolts_Particle> Pool = new(256, () => new());
    private static ulong budgetFrame;
    private static int lights, dusts;
    internal static Vector2 CrownPoint(int spoke, int point, float phase)
    {
        float t = point / 3f;
        float a = spoke * MathHelper.TwoPi / DecorationCount + phase + MathF.Sin(t * MathHelper.Pi) * .11f;
        return a.ToRotationVector2() * MathHelper.Lerp(232f, 345f, t);
    }
    // The real visual frame is independent of the skill-scaled hand/attack clock.
    // Sunset's radial/tangential layering and Revelation's counter-spirals are
    // rebuilt locally, with a steady birth rate rather than complete ring bursts.
    internal static void Tick(Projectile clock, int frame, float scale, float gold)
{ return; }

    internal static void Draw(Vector2 center, float time, float opacity = 1f, float scale = 1f, float gold = 0f)
{ return; }

    internal static void Hit(Vector2 center, float size, float gold = 0f)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, gold > .5f ? Color.Gold : Color.LightBlue, 5); }
}

// Only owns the Dust instances emitted above. Token checks prevent touching a
// recycled vanilla dust slot. Dust updates remain in Terraria's dust system.
internal sealed class MostimaClockDustSystem : ModSystem
{
    private sealed class Entry { internal Dust Dust; internal Vector2 Center; internal int Age; internal Projectile Clock; internal int Identity, Mode; internal float Angle, Hand, Scale; }
    private static readonly List<Entry> Active = new();
    internal static int Count => Active.Count;
    internal static void Track(Dust dust, Vector2 center)
    {
        Entry entry = new() { Dust = dust, Center = center };
        dust.customData = entry; Active.Add(entry);
    }
    internal static void TrackFlow(Dust dust, Projectile clock, int mode, float angle, float hand, float scale)
    {
        Entry entry = new() { Dust = dust, Center = clock.Center, Clock = clock, Identity = clock.identity,
            Mode = mode, Angle = angle, Hand = hand, Scale = scale };
        dust.customData = entry; Active.Add(entry);
    }
    public override void PostUpdateDusts()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            Entry e = Active[i];
            if (!e.Dust.active || !ReferenceEquals(e.Dust.customData, e)) { Active.RemoveAt(i); continue; }
            e.Age++;
            if (e.Clock != null)
            {
                float visibility = e.Clock.active && e.Clock.identity == e.Identity
                    ? MathHelper.Clamp(1f - e.Clock.ai[1] / MostimaClockwork.FadeTicks, 0f, 1f) : 0f;
                if (e.Age >= 24 || visibility <= 0f)
                { e.Dust.active = false; Active.RemoveAt(i); continue; }
                float t = e.Age / 24f;
                e.Dust.position = e.Center + MostimaTemporalFlow.Point(e.Mode, e.Angle, e.Hand, t, e.Scale);
                e.Dust.velocity = Vector2.Zero;
                // Keep physical Dust scale above vanilla's early-death threshold;
                // opacity supplies the birth/death envelope instead.
                e.Dust.scale = .65f + .2f * MathF.Sin(MathHelper.Pi * t);
                e.Dust.alpha = 255 - (int)(165f * MathF.Sin(MathHelper.Pi * t) * visibility);
                continue;
            }
            if (e.Age >= 24 || Vector2.DistanceSquared(e.Dust.position, e.Center) > 390f * 390f)
            { e.Dust.active = false; Active.RemoveAt(i); }
            else if (e.Age > 14) { e.Dust.alpha = Math.Min(255, e.Dust.alpha + 18); e.Dust.scale *= .9f; }
        }
    }
    public override void OnWorldUnload() => Active.Clear();
    public override void Unload() => Active.Clear();
}

// A projected flight path crossing the portal: distant small point -> stretched
// foreground streak. Immutable world origin; movement never follows the caster.
