using System;
using System.Collections.Generic;
using ContourMask = ArknightsMod.Content.NPCs.Enemy.Isharmla.IsharmlaDragonRim;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

[Autoload(Side = ModSide.Client)]
public sealed partial class CrazelyseonVisuals : ModSystem
{
    private const string Root = "Assets/Effects/Crazelyseon/";
    private const string FilterKey = "ArknightsMod:CrazelyseonVortex";
    private static readonly Color Lilac = new(176, 111, 236);
    private static readonly Color Ice = new(98, 191, 238);
    private static readonly Color Rose = new(243, 122, 207);
    private static readonly Color Ion = new(35, 17, 54);
    private static readonly Color BlueRim = new(54, 113, 236);
    private static readonly Color HotGold = new(255, 188, 72);
    private static readonly Color PaleGold = new(255, 232, 141);
    // Pass order in EchoMatter.fx.
    private enum Material { Core, Ring, Knot, Shard, Crescent, Orb, Echo, Warning, Rift, Fracture, Mandorla, Orbit, SpiralMap }
    private static Effect disk, matter;
    private static Texture2D noise, blank, bloom;
    private static Filter lens;
    private static readonly List<CrazelyseonHazard> hazards = new(192);
    private float lensPower;
    public override void Load()
    {
        if (Main.dedServ) return;
        var effect = ModContent.Request<Effect>("ArknightsMod/" + Root + "DarkPlasmaVortex", AssetRequestMode.ImmediateLoad);
        lens = new Filter(new ScreenShaderData(effect, "Pass1"), EffectPriority.Medium);
        Filters.Scene[FilterKey] = lens;
        lens.Load();
        On_TimeLogger.DetailedDrawTime += DrawAfterLens;
    }
    public override void OnWorldUnload()
    {
        ResetLens();
        motes.Clear();
        hazards.Clear();
    }
    public override void Unload()
    {
        On_TimeLogger.DetailedDrawTime -= DrawAfterLens;
        OnWorldUnload();
        lens = null;
        Effect d = disk, m = matter;
        Texture2D solid = blank;
        disk = matter = null;
        noise = blank = bloom = null;
        Main.QueueMainThreadAction(() => { d?.Dispose(); m?.Dispose(); solid?.Dispose(); });
    }
    private void ResetLens()
    {
        lensPower = 0;
        if (lens != null && lens.IsActive())
        {
            lens.GetShader().Shader.Parameters["uStrength"].SetValue(0f);
            lens.GetShader().Shader.Parameters["uOpacity"].SetValue(0f);
            lens.Deactivate();
        }
    }
    public override void PostUpdateEverything()
    {
        UpdateMotes();
        if (Main.gameMenu || !Main.LocalPlayer.active || Main.LocalPlayer.dead || lens == null)
        { ResetLens(); return; }
        CrazelyseonHazard knot = null;
        float nearestSkyfall = float.MaxValue;
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is not CrazelyseonHazard { Parent: not null } h)
                continue;
            if (h.Kind == HazardKind.Knot)
            { knot = h; break; }
            if (h.Kind == HazardKind.Spiral && h.Live)
            {
                knot = h; // The central refuge is fixed through both sweeps.
                break;
            }
            if (h.Kind != HazardKind.SkyfallKnot || h.Age < Crazelyseon.SkyfallWarning)
                continue;
            float distance = Vector2.DistanceSquared(h.DisplayCenter, Main.LocalPlayer.Center);
            if (distance < nearestSkyfall)
            {
                nearestSkyfall = distance;
                knot = h;
            }
        }
        int bossIndex = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        Crazelyseon finale = bossIndex >= 0 && Main.npc[bossIndex].ModNPC is Crazelyseon
            { Ready: true, Attack: Crazelyseon.Move.Death } active ? active : null;
        var body = bossIndex < 0 ? null : Main.npc[bossIndex].ModNPC as Crazelyseon;
        bool field = finale == null && knot == null;
        if (field && body is not { PermitsHazards: true }) { ResetLens(); return; }
        Vector2 focus = field ? body.NPC.Center : finale != null ? finale.NPC.Center : knot.Projectile.Center;
        if (Vector2.DistanceSquared(focus, Main.LocalPlayer.Center) > 1300f * 1300f)
        { ResetLens(); return; }
        bool spiral = knot?.Kind == HazardKind.Spiral && finale == null;
        float strength = field ? .09f + .028f * body.Phase + .47f * body.FoldPulse
            + .36f * body.Curtain + .18f * body.DashGlow : finale != null ? finale.Curtain * .93f : spiral ?
            .55f * Crazelyseon.Smooth(knot.FlightAge / 12f) *
            Crazelyseon.Smooth((CrazelyseonHazard.SpiralTravel - knot.FlightAge) / 12f) : knot.Fade * .76f;
        lensPower = MathHelper.Lerp(lensPower, strength, .10f);
        Vector2 resolution = new(Main.screenWidth, Main.screenHeight);
        Vector2 screen = Vector2.Transform(focus - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix);
        if (!lens.IsActive()) Filters.Scene.Activate(FilterKey, focus);
        Effect fx = lens.GetShader().Shader;
        fx.Parameters["uScreenResolution"].SetValue(resolution);
        fx.Parameters["uScreenPosition"].SetValue(Vector2.Zero);
        fx.Parameters["uTargetPosition"].SetValue(screen);
        fx.Parameters["uRadius"].SetValue((field ? 374f + 260f * body.FoldPulse : finale != null ? 290f : spiral ? 345f : 178f) * Main.GameViewMatrix.Zoom.X);
        fx.Parameters["uStrength"].SetValue(.32f * lensPower);
        fx.Parameters["uOpacity"].SetValue(.58f * lensPower);
        fx.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
    }
    private void Prepare(GraphicsDevice device)
    {
        if (blank != null) return;
        noise = ModContent.Request<Texture2D>("ArknightsMod/" + Root + "AccretionNoise", AssetRequestMode.ImmediateLoad).Value;
        bloom = ModContent.Request<Texture2D>("ArknightsMod/Common/Particle/DefaultParticle", AssetRequestMode.ImmediateLoad).Value;
        disk = new Effect(device, Mod.GetFileBytes(Root + "FranSingularityBody.fxc"));
        matter = new Effect(device, Mod.GetFileBytes(Root + "EchoMatter.fxc"));
        blank = new Texture2D(device, 2, 2);
        blank.SetData(new[] { Color.White, Color.White, Color.White, Color.White });
    }
    private void DrawAfterLens(On_TimeLogger.orig_DetailedDrawTime orig, int drawType)
    {
        // Fran's original post-world pass: keep the entire combat layer in true world
        // coordinates. The RR lens can bend trees and scenery, never a hitbox guide.
        if (drawType == 36) DrawEncounter();
        orig(drawType);
    }
    private void DrawEncounter()
    {
        if (Main.dedServ || Main.gameMenu) return;
        int bossId = NPC.FindFirstNPC(ModContent.NPCType<Crazelyseon>());
        if (bossId < 0 || Main.npc[bossId].ModNPC is not Crazelyseon { Ready: true } boss) return;

        hazards.Clear();
        CrazelyseonHazard rimA = null, rimB = null, exitA = null, exitB = null;
        foreach (Projectile projectile in Main.ActiveProjectiles)
        {
            if (projectile.ModProjectile is not CrazelyseonHazard hazard || hazard.Parent != boss) continue;
            if (hazard.Kind == HazardKind.ShadeContact) continue;
            if (hazard.Kind == HazardKind.Breach)
            {
                if (exitA == null) exitA = hazard;
                else exitB = hazard;
                continue;
            }
            if (hazard.Kind == HazardKind.Perimeter)
            {
                if (rimA == null) rimA = hazard;
                else rimB = hazard;
                continue;
            }
            float margin = hazard.Kind switch
            {
                _ when hazard.IsRitualHazard => 785f,
                HazardKind.Thorn => hazard.Turn + 60,
                HazardKind.Cage => hazard.Radius + 86f,
                HazardKind.ConvergenceKnot => Crazelyseon.ConvergenceStartDistance + 110f,
                HazardKind.SkyfallKnot when !hazard.Live => Crazelyseon.SkyfallDistance + 110f,
                HazardKind.FinaleInfall when hazard.FlightAge < 0 => Crazelyseon.FinaleOuterRadius,
                HazardKind.Echo => hazard.FlightAge < 0 ? 740f : 132f,
                _ when hazard.Moving && hazard.FlightAge < 0 => 280f,
                _ => 144f
            };
            if (InView(hazard.DisplayCenter, margin))
                hazards.Add(hazard);
        }

        GraphicsDevice device = Main.instance.GraphicsDevice;
        Prepare(device);
        var batch = Main.spriteBatch;
        if (rimA != null || exitA != null)
        {
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
                RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            try
            {
                if (rimA != null) DrawRim(batch, rimA);
                if (rimB != null) DrawRim(batch, rimB);
                if (exitA != null) DrawBreach(batch, exitA);
                if (exitB != null) DrawBreach(batch, exitB);
            }
            finally { batch.End(); }
        }
        Texture previous = device.Textures[1];
        SamplerState sampler = device.SamplerStates[1];
        float time = Main.GlobalTimeWrappedHourly;
        batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            device.Textures[1] = noise;
            device.SamplerStates[1] = SamplerState.LinearWrap;
            DrawField(batch, boss, time);
            DrawSpiralMap(batch, hazards, time);
            DrawPhaseCrown(batch, boss, time);
            foreach (CrazelyseonHazard hazard in hazards)
                if (!hazard.Moving) DrawHazard(batch, hazard, time);

            if (boss.ShadeOpacity > .001f) DrawCompanion(batch, boss, time);
            DrawBoss(batch, boss, time);

            foreach (CrazelyseonHazard hazard in hazards)
                if (hazard.Moving) DrawHazard(batch, hazard, time);
        }
        finally
        {
            batch.End();
            device.Textures[1] = previous;
            device.SamplerStates[1] = sampler;
        }

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            Texture2D sprite = TextureAssets.Npc[boss.Type].Value;
            foreach (CrazelyseonHazard h in hazards)
                if (h.Kind == HazardKind.MirrorShade && !boss.ShadePresent)
                    DrawMirrorSprite(batch, h, sprite);
            if (boss.ShadeOpacity > .001f) DrawShadeBody(batch, boss.ShadeCenter, sprite, boss.ShadeOpacity);
            DrawBossSprite(batch, boss, sprite);
        }
        finally { batch.End(); }

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None,
            RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            if (boss.ShadeOpacity > .001f) DrawShadeWake(batch, boss);
            DrawCoreEye(batch, boss, time);
            float wakeOpacity = hazards.Count > 64 ? .72f : 1f;
            foreach (CrazelyseonHazard hazard in hazards)
                DrawWake(batch, hazard, wakeOpacity);
            DrawMotes(batch);
            DrawDeviceLabels(batch, boss);
        }
        finally { batch.End(); }
    }

    private static void DrawBoss(SpriteBatch batch, Crazelyseon boss, float time)
    {
        Vector2 center = boss.NPC.Center;
        if (boss.Curtain > .001f)
        {
            bool collapse = boss.Attack != Crazelyseon.Move.Arrival;
            float progress = boss.Tick / (boss.Attack == Crazelyseon.Move.Death ? Crazelyseon.FinaleLength : 116f);
            float ring = collapse ? MathHelper.Lerp(.90f, .14f, Crazelyseon.Smooth(progress)) :
                MathHelper.Lerp(.17f, .81f, Crazelyseon.Smooth(progress));
            float opacity = boss.Curtain * .36f;
            Layer(batch, center, new Vector2(930), 0, Material.Ring, time, Lilac, opacity, ring, progress * .9f, .09f, .65f);
            Layer(batch, center, new Vector2(850), 0, Material.Ring, time, Ice, opacity * .37f, ring * .74f, -progress * 1.8f, .24f, .35f);
        }

        if (boss.Attack == Crazelyseon.Move.Death)
        {
            for (int i = 0; i < 3; i++)
            {
                float collapse = ((boss.Tick + i * 27) % 92) / 92f;
                float radius = MathHelper.Lerp(.91f, .14f, Crazelyseon.Smooth(collapse));
                float pulse = MathF.Sin(MathHelper.Pi * collapse) * boss.Curtain;
                Layer(batch, center, new Vector2(1040f), 0f, Material.Ring, time,
                    i == 1 ? Ice : HotGold, pulse * .51f, radius, time * .3f + i, .09f, .50f);
            }
        }
        float body = boss.Disk * boss.FoldVisibility;
        if (body > 0)
        {
            if (boss.Phase >= 3 && boss.Attack != Crazelyseon.Move.Death)
                Layer(batch, center, new Vector2(300 + boss.Phase * 10), 0, Material.Ring, time, Lilac,
                    body * (.18f + .15f * boss.ChargeGlow + .12f * boss.DashGlow),
                    .62f + MathF.Sin(time * 2f) * .021f, time * .52f, .36f, .55f);
            disk.Parameters["globalTime"].SetValue(time * .13f);
            disk.Parameters["tilt"].SetValue(boss.NPC.rotation * .80f + .10f * MathF.Sin(time * .85f));
            disk.CurrentTechnique.Passes[0].Apply();
            DrawQuad(batch, center, new Vector2(((boss.Attack == Crazelyseon.Move.Death ? 338 : 184) + boss.ChargeGlow * 14) * Crazelyseon.Smooth(body) + 48),
                boss.NPC.rotation * .35f, Color.White * (body * (boss.Phase >= 2 ? .67f : .46f)));
        }

        if (boss.SightOpacity > 0f && boss.Sight.LengthSquared() > .5f)
            DrawDashLock(batch, boss, time);
    }

    private static float BossOpacity(Crazelyseon boss) => boss.Attack switch
    {
        Crazelyseon.Move.Arrival => Crazelyseon.Smooth(boss.Tick / 52f),
        Crazelyseon.Move.Death => Crazelyseon.Smooth((Crazelyseon.FinaleLength - boss.Tick) / 62f),
        _ => boss.FoldVisibility
    };

    private static float AttackPulse(Crazelyseon boss)
    {
        float energy = Math.Max(boss.ChargeGlow, Math.Max(boss.DashGlow, boss.SightOpacity * .72f));
        return MathHelper.Clamp(energy, 0f, 1f) * (.76f + .24f * MathF.Cos(boss.Tick * .34f));
    }

    private static void DrawBossSprite(SpriteBatch batch, Crazelyseon boss, Texture2D sprite)
    {
        float opacity = BossOpacity(boss);
        if (opacity <= .002f) return;
        // The bright eye is the pivot so the contact hitbox remains centered on it.
        Vector2 eye = sprite.Size() * new Vector2(104f / 204f, 138f / 218f);
        Vector2 at = boss.NPC.Center - Main.screenPosition;
        float scale = boss.NPC.width * 1.46f / sprite.Width;
        float attack = AttackPulse(boss);
        Texture2D outline = ContourMask.Mask(sprite);
        Color rim = Color.Lerp(BlueRim, Ice, attack * .74f);
        batch.Draw(outline, at, null, rim * (opacity * (.52f + attack * .44f)), boss.NPC.rotation,
            eye + new Vector2(ContourMask.Pad), scale, SpriteEffects.None, 0f);
        batch.Draw(sprite, at, null, Color.White * opacity, boss.NPC.rotation,
            eye, scale, SpriteEffects.None, 0f);
    }

    private static void DrawCoreEye(SpriteBatch batch, Crazelyseon boss, float time)
    {
        Vector2 eye = boss.NPC.Center;
        if (!InView(eye, 275f)) return; // Within the screen-edge flare reach, even if the body is offscreen.
        float opacity = BossOpacity(boss);
        if (opacity <= .002f) return;
        float energy = AttackPulse(boss);
        Color red = new(255, 42, 75, 0);
        Color amber = new(255, 134, 100, 0);
        // Two staggered expanding glows and a slowly rotating thin diffraction pair.
        float phase = time * (1.55f + .65f * energy);
        for (int i = 0; i < 2; i++)
        {
            float wave = (phase + i * .5f) % 1f;
            DrawBloom(batch, eye, new Vector2(34f + wave * (104f + 35f * energy)), 0f,
                red * (opacity * (1f - wave) * (.16f + .21f * energy)));
        }
        float rotation = time * .75f + boss.NPC.rotation;
        DrawBloom(batch, eye, new Vector2(166f + energy * 94f, 8f), rotation,
            red * (opacity * (.34f + .43f * energy)));
        DrawBloom(batch, eye, new Vector2(100f + energy * 50f, 6f), rotation + MathHelper.PiOver2,
            amber * (opacity * (.21f + .32f * energy)));
        DrawBloom(batch, eye, new Vector2(36f + energy * 8f), 0f, amber * (opacity * .77f));
    }

    private static void DrawHazard(SpriteBatch batch, CrazelyseonHazard h, float time)
    {
        if (h.Kind is HazardKind.Nursery or HazardKind.Thorn)
        {
            DrawGarden(batch, h, time);
            return;
        }
        if (h.IsRitualHazard)
        {
            DrawRitualHazard(batch, h, time);
            return;
        }
        Vector2 pos = h.DisplayCenter;
        Vector2 velocity = h.Projectile.velocity;
        Color tint = Hue(h.Kind);
        switch (h.Kind)
        {
            case HazardKind.Cage:
                float radius = h.Radius;
                Layer(batch, pos, new Vector2(2f * (radius + 69f)), 0, Material.Ring, time, tint, h.Fade,
                    radius / (radius + 69f), h.Gate, h.GateHalf, h.Live ? 1 : 0);
                return;
            case HazardKind.SkyfallKnot:
                if (h.Parent is { } skyfall && h.Age < Crazelyseon.SkyfallWarning)
                {
                    Vector2 route = h.SkyfallRouteStart(skyfall);
                    Guide(batch, route, Vector2.UnitY, Crazelyseon.SkyfallDistance,
                        (CrazelyseonHazard.KnotRadius + 15f) * 2f, time, HotGold,
                        (.52f + .38f * Crazelyseon.Smooth(h.Age / (float)Crazelyseon.SkyfallWarning)));
                }
                goto case HazardKind.Knot;
            case HazardKind.ConvergenceKnot:
                if (h.Parent is { } conductor && h.Age < Crazelyseon.ConvergenceWarning)
                {
                    Vector2 route = h.ConvergenceRouteStart(conductor);
                    Vector2 direction = h.ConvergenceAxis * -h.ConvergenceSide;
                    Guide(batch, route, direction, Crazelyseon.ConvergenceStartDistance - Crazelyseon.ConvergenceStopDistance,
                        CrazelyseonHazard.KnotRadius * 2f, time, HotGold, h.Fade * .74f);
                }
                goto case HazardKind.Knot;
            case HazardKind.Knot:
                // Keep the center dark. Two luminous bands sit outside the existing hit radius.
                float liveKnot = h.Live ? 1f : .25f;
                Layer(batch, pos, new Vector2(224f, 164f), time * .28f, Material.Ring, time, HotGold,
                    h.Fade * (.36f + .38f * liveKnot), .63f, time * .65f, .12f, liveKnot);
                Layer(batch, pos, new Vector2(CrazelyseonHazard.KnotRadius * 4.65f), 0, Material.Knot, time, tint, h.Fade, live: h.Live ? 1 : 0);
                Layer(batch, pos, new Vector2(148f, 121f), -time * .23f, Material.Ring, time, PaleGold,
                    h.Fade * (.24f + .44f * liveKnot), .69f, -time * 1.1f, .30f, liveKnot);
                return;
            case HazardKind.Mine:
                float opacity = h.FlightAge < 0 ? Crazelyseon.Smooth(h.Age / 20f) * .78f : Crazelyseon.Smooth((32 - h.FlightAge) / 25f);
                const float halfWidth = CrazelyseonHazard.MineRadius + 21f;
                Layer(batch, pos, new Vector2(2 * halfWidth), 0, Material.Ring, time, tint, opacity,
                    CrazelyseonHazard.MineRadius / halfWidth, live: h.Live ? 1 : .12f);
                if (h.FlightAge >= 0)
                    Layer(batch, pos, new Vector2(150f), time * .4f, Material.Orb, time, tint, opacity * .57f);
                return;
            case HazardKind.Rift:
                float charge = Crazelyseon.Smooth((h.FlightAge + 17f) / 17f) * Crazelyseon.Smooth((20f - h.FlightAge) / 9f);
                Layer(batch, pos, new Vector2(67f + charge * 18f, 119f), velocity.ToRotation(), Material.Rift,
                    time, tint, h.Fade * .91f, live: charge);
                if (h.FlightAge < 0)
                    Guide(batch, pos, velocity.SafeNormalize(Vector2.UnitX), 115f, 28f, time, tint, h.Fade * (.27f + charge * .30f));
                return;
        }

        bool waiting = h.FlightAge < 0;
        Vector2 axis = velocity.SafeNormalize(Vector2.UnitX);
        if (h.Kind == HazardKind.FinaleInfall && waiting)
        {
            float tell = Crazelyseon.Smooth(h.Age / 11f);
            Guide(batch, pos, axis, Crazelyseon.FinaleOuterRadius - Crazelyseon.FinaleInnerRadius, 27f,
                time, HotGold, tell * .88f);
        }
        if (h.Kind == HazardKind.Echo && waiting)
        {
            float fade = Crazelyseon.Smooth(h.Age / 13f);
            Guide(batch, pos, axis, velocity.Length() * CrazelyseonHazard.EchoTravel, 43f, time, tint, fade * .87f);
        }

        (Vector2 size, Material material) = ShotShape(h.Kind);
        float brightness = waiting ? h.Fade * .78f : h.Live ? .92f : h.Fade * .62f;
        if (h.Kind == HazardKind.Echo && !waiting)
            brightness *= Crazelyseon.Smooth((h.Lifetime - h.Age) / 9f);
        if (waiting)
            size *= .62f + .22f * Crazelyseon.Smooth((h.FlightAge + 14f) / 14f);
        else if (h.Kind == HazardKind.Echo)
            pos -= axis * 17f;
        // Stay dark in the center: increase the existing luminous shader edge first,
        // then add a narrow, faint glow near the head in the shared linear pass.
        Color luminousTint = h.Live ? Color.Lerp(tint, Color.White, Main.dayTime ? .12f : .28f) : tint;
        Layer(batch, pos, size, axis.ToRotation(), material, time, luminousTint, brightness,
            angle: (h.Projectile.identity % 23) * .09f, live: h.Live ? 1 : 0);
    }

    private static (Vector2 Size, Material Material) ShotShape(HazardKind kind) => kind switch
    {
        HazardKind.FinaleInfall => (new Vector2(54f, 34f), Material.Shard),
        HazardKind.Wavelet => (new Vector2(50f, 43f), Material.Crescent),
        HazardKind.Crescent => (new Vector2(53f, 54f), Material.Crescent),
        HazardKind.Boomerang => (new Vector2(61f, 39f), Material.Crescent),
        HazardKind.Satellite => (new Vector2(50f, 50f), Material.Orb),
        HazardKind.Seed => (new Vector2(43f, 43f), Material.Orb),
        HazardKind.Echo => (new Vector2(122f, 66f), Material.Echo),
        _ => (new Vector2(56f, 36f), Material.Shard)
    };

    private static Color Hue(HazardKind kind) => kind switch
    {
        HazardKind.Wavelet or HazardKind.Crescent => Ice,
        HazardKind.FinaleInfall => HotGold,
        HazardKind.Seed or HazardKind.Boomerang or HazardKind.Mine => Rose,
        HazardKind.Rift or HazardKind.Echo => new Color(142, 156, 251),
        _ => Lilac
    };

    private static void Guide(SpriteBatch batch, Vector2 start, Vector2 axis, float reach, float width, float time, Color color, float opacity)
    {
        if (reach < 1) return;
        Layer(batch, start + axis * (reach * .5f), new Vector2(reach, width), axis.ToRotation(), Material.Warning, time, color, opacity);
    }

    private static void Layer(SpriteBatch batch, Vector2 center, Vector2 size, float rotation, Material material, float time,
        Color color, float opacity, float radius = 0f, float angle = 0f, float gap = 0f, float live = 1f)
    {
        if (opacity <= .002f) return;
        var p = matter.Parameters;
        p["uTime"].SetValue(time);
        p["uColor"].SetValue(color.ToVector3());
        p["uOpacity"].SetValue(opacity);
        p["uRadius"].SetValue(radius);
        p["uAngle"].SetValue(angle);
        p["uGap"].SetValue(gap);
        p["uLive"].SetValue(live);
        matter.CurrentTechnique.Passes[(int)material].Apply();
        DrawQuad(batch, center, size, rotation, Color.White);
    }

    private static void DrawQuad(SpriteBatch batch, Vector2 world, Vector2 size, float rotation, Color color) =>
        batch.Draw(blank, world - Main.screenPosition, null, color, rotation, Vector2.One, size / 2f, SpriteEffects.None, 0);

    private static bool InView(Vector2 world, float margin)
    {
        Vector2 screen = world - Main.screenPosition;
        return screen.X >= -margin && screen.X <= Main.screenWidth + margin &&
            screen.Y >= -margin && screen.Y <= Main.screenHeight + margin;
    }

    private static void DrawWake(SpriteBatch batch, CrazelyseonHazard h, float opacity)
    {
        if (h.IsRitualHazard)
        {
            DrawRitualWake(batch, h);
            return;
        }
        if (!h.Moving) return;
        Projectile p = h.Projectile;
        Color tint = Hue(h.Kind);
        if (h.FlightAge < 0)
        {
            if (h.Kind != HazardKind.Echo) DrawLaunchTell(batch, h, p, tint, opacity);
            return;
        }
        if (h.Live)
        {
            Vector2 axis = p.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 tip = h.DisplayCenter + axis * (h.Kind == HazardKind.Echo ? 9f : 3f);
            float light = Main.dayTime ? .25f : .45f;
            DrawBloom(batch, tip, new Vector2(27f, 10f), axis.ToRotation(),
                (Color.Lerp(tint, Color.White, .56f) with { A = 0 }) * (light * opacity));
        }
        if (h.FlightAge < 2) return;
        int stride = h.Kind == HazardKind.Echo ? 1 : 2;
        float fade = h.Live ? 1f : h.Fade * .5f;
        for (int i = 5; i >= 1; i--)
        {
            float offset = i * stride / Crazelyseon.Tempo;
            int index = (int)offset;
            if (h.FlightAge < i * stride || p.oldPos[index + 1] == Vector2.Zero) continue;
            Vector2 center = Vector2.Lerp(p.oldPos[index], p.oldPos[index + 1], offset - index) + p.Size * .5f;
            float retention = 1 - i * .15f;
            float size = 17f + 17f * retention;
            float brightness = opacity * fade * retention;
            Vector2 motion = p.oldPos[index - 1] - p.oldPos[index];
            DrawBloom(batch, center, new Vector2(size * 1.37f, size), motion.ToRotation(), Ion * (brightness * .55f));
            DrawBloom(batch, center, new Vector2(size * 1.25f, size * .52f), motion.ToRotation(),
                (tint with { A = 0 }) * (brightness * .29f));
        }
    }

    private static void DrawLaunchTell(SpriteBatch batch, CrazelyseonHazard h, Projectile p, Color tint, float opacity)
    {
        float charge = Crazelyseon.Smooth((h.FlightAge + 21f) / 19f);
        float brightness = h.Fade * opacity * (.25f + charge * .52f);
        float rotation = p.velocity.ToRotation();
        float drift = (h.Age % 16) / 16f;
        for (int i = 0; i < 3; i++)
        {
            float progress = (i + drift) / 3f;
            Vector2 point = p.Center + p.velocity * (4f + 18f * progress);
            float pulse = MathF.Sin(MathHelper.Pi * progress) * brightness;
            DrawBloom(batch, point, new Vector2(18f, 9f), rotation, Ion * (pulse * .64f));
            DrawBloom(batch, point, new Vector2(15f, 5f), rotation, (tint with { A = 0 }) * (pulse * .74f));
        }
    }

    private struct Mote
    {
        internal Vector2 Center, Velocity;
        internal Vector2? Sink;
        internal Color Hue;
        internal float Size;
        internal int Age, Lifetime;
        internal bool Dark;
    }

    private const int MoteCapacity = 384;
    private static readonly List<Mote> motes = new(MoteCapacity);
    private static ulong moteTick;
    private static int emittedThisTick;

    internal static void EmitMotes(CrazelyseonHazard h)
    {
        Vector2 center = h.DisplayCenter;
        if (Main.gameMenu || !InView(center, h.Kind == HazardKind.Cage ? h.Radius + 86f : 128f)) return;
        int run = h.FlightAge;
        Color tone = Hue(h.Kind);
        if (h.Kind == HazardKind.Nursery)
        {
            if (run >= 88 || (run != 0 && h.Age % 3 != 0)) return;
            for (int i = 0; i < (run == 0 ? 10 : 1); i++)
            {
                Vector2 petal = (h.Age * 1.31f * h.Turn + i * .62832f).ToRotationVector2();
                Vector2 spin = new(-petal.Y, petal.X);
                AddMote(center + petal * (run < 0 ? 79 : 45),
                    spin * h.Turn * 1.7f + petal * (run < 0 ? -2.5f : run == 0 ? 4 : 1),
                    run == 0 ? 16 : 9, 19, run < 0 ? Lilac : PaleGold, i % 3 == 1);
            }
        }
        else if (run == 0 && h.Kind is HazardKind.Mine or HazardKind.Rift)
        {
            Vector2 axis = h.Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < 10; i++)
            {
                Vector2 v = Main.rand.NextVector2Unit() * Main.rand.NextFloat(2f, 5.6f);
                if (h.Kind == HazardKind.Rift) v += axis * 2.4f;
                AddMote(center, v, i % 3 == 0 ? 19f : 6f, 19 + i % 5, tone, i % 3 == 0);
            }
        }
        else if (h.Kind is HazardKind.Cage or HazardKind.Knot or HazardKind.ConvergenceKnot or HazardKind.SkyfallKnot)
        {
            if (!h.Live || h.Age % 3 != 0) return;
            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            if (h.Kind == HazardKind.Cage && h.SafeAngle(angle)) return;
            float radius = h.Kind == HazardKind.Cage ? h.Radius : CrazelyseonHazard.KnotRadius;
            Vector2 radial = angle.ToRotationVector2();
            Vector2 tangent = radial.RotatedBy(MathHelper.PiOver2);
            Vector2 edge = center + radial * radius;
            AddMote(edge, tangent * 2.4f + radial * .38f, 16f, 23, tone, true);
            AddMote(edge, tangent * 3.8f, 6f, 15, tone, false);
            if (h.Kind is HazardKind.Knot or HazardKind.ConvergenceKnot or HazardKind.SkyfallKnot)
            {
                // Reuse the shared per-tick and global particle budget.
                AddMote(center + radial * (radius * 1.55f), tangent * 4.3f - radial * 1.7f,
                    8.5f, 24, HotGold, false);
                if (h.Age % 6 == 0)
                    AddMote(center + radial * (radius * 2.02f), tangent * 2.8f - radial * 2.1f,
                        5.5f, 19, PaleGold, false);
            }
        }
        else if (h.Moving && (h.Live || (h.Kind == HazardKind.Satellite && run < 0)))
        {
            int cue = h.Age + h.Projectile.identity;
            if (cue % 7 != 0) return;
            Vector2 v = h.Projectile.velocity;
            Vector2 jitter = Main.rand.NextVector2Circular(6f, 6f);
            bool dark = cue % 2 == 0;
            AddMote(center + jitter, -v * (dark ? .12f : .045f) + jitter * .20f,
                dark ? 14f : 5.5f, dark ? 17 : 13, tone, dark);
        }
    }

    internal static void EmitFinaleInfall(Vector2 center, int tick, float effect)
    {
        if (effect < .05f || tick % 2 != 0 || !InView(center, 600f)) return;
        for (int i = 0; i < 7; i++)
        {
            Vector2 radial = Main.rand.NextVector2Unit();
            float radius = Main.rand.NextFloat(180f, 455f);
            Vector2 tangent = radial.RotatedBy(MathHelper.PiOver2);
            Vector2 velocity = -radial * Main.rand.NextFloat(7f, 12f) + tangent * Main.rand.NextFloat(1f, 3.8f);
            AddMote(center + radial * radius, velocity, i % 3 == 0 ? 14f : 7f, 25 + i % 5,
                i % 3 == 0 ? Ice : HotGold, false, sink: center);
        }
    }

    private static void AddMote(Vector2 center, Vector2 velocity, float size, int life, Color hue, bool dark, Vector2? sink = null)
    {
        if (moteTick != Main.GameUpdateCount)
        {
            moteTick = Main.GameUpdateCount;
            emittedThisTick = 0;
        }
        if (emittedThisTick >= 28 || motes.Count >= MoteCapacity) return;
        emittedThisTick++;
        motes.Add(new Mote { Center = center, Velocity = velocity, Size = size, Lifetime = life, Hue = hue, Dark = dark, Sink = sink });
    }

    private static void UpdateMotes()
    {
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            Mote mote = motes[i];
            if (++mote.Age >= mote.Lifetime || mote.Sink is { } sink && Vector2.DistanceSquared(mote.Center, sink) < 22f * 22f)
            {
                motes[i] = motes[^1];
                motes.RemoveAt(motes.Count - 1);
                continue;
            }
            mote.Center += mote.Velocity;
            if (mote.Sink is { } focus)
            {
                Vector2 residual = focus - mote.Center;
                mote.Velocity = Vector2.Lerp(mote.Velocity, residual.SafeNormalize(Vector2.Zero) *
                    Math.Min(25f, 9f + mote.Age * .85f), .17f);
            }
            else mote.Velocity *= .92f;
            motes[i] = mote;
        }
    }

    private static void DrawMotes(SpriteBatch batch)
    {
        foreach (Mote mote in motes)
        {
            float fade = 1f - mote.Age / (float)mote.Lifetime;
            float rotation = mote.Velocity.ToRotation();
            if (mote.Dark)
            {
                float size = mote.Size * (1.25f - fade * .25f);
                DrawBloom(batch, mote.Center, new Vector2(size * 1.55f, size), rotation, Ion * (fade * .75f));
                DrawBloom(batch, mote.Center, new Vector2(size), rotation, (mote.Hue with { A = 0 }) * (fade * .18f));
            }
            else
            {
                Vector2 size = new Vector2(2.06f, 1f) * (mote.Size * (.55f + fade * .45f));
                DrawBloom(batch, mote.Center, size * 1.7f, rotation, (mote.Hue with { A = 0 }) * (fade * .49f));
                DrawBloom(batch, mote.Center, size * .65f, rotation, (Color.Lerp(mote.Hue, Color.White, .66f) with { A = 0 }) * (fade * .81f));
            }
        }
    }

    private static void DrawBloom(SpriteBatch batch, Vector2 position, Vector2 size, float rotation, Color color) =>
        batch.Draw(bloom, position - Main.screenPosition, null, color, rotation, bloom.Size() * .5f, size / bloom.Size(), SpriteEffects.None, 0);
}
