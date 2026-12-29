using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Capture;
using Terraria.ModLoader;
using static ArknightsMod.Content.NPCs.Enemy.Crazelyseon.Crazelyseon;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// A miniature, depth-tested scene composited behind the arena. Its camera
// looks towards -Z. One unit at z=0 is half the height of the viewport.
internal sealed partial class CrazelyseonOrrery : IDisposable
{
    private readonly Mod mod;
    private int serial;
    private float opacity, stage, time, charge, burst, recoil, wind, turn, travel;
    private float passage, finale, collapse, release, rebirth;
    // One optical axis for the visible moon, the lens and the perspective
    // camera. Positive Y points up, in units of half the viewport height.
    private const float Zenith = .52f;
    private const float MoonRadius = .092f;
    private static readonly Vector2 Origin = new(0, Zenith);
    private static readonly Vector2 MoonCenter = new(.5f, (1 - Zenith) * .5f);
    private Vector2 breakPoint;
    private float formation;
    private bool moonInView;
    private Texture2D halo;
    private Vector4 cutPlane, prism;
    private int skippedPhase;
    private float shear;
    private bool crossCut;
    public float Visibility => ready ? opacity : 0;
    public float MirrorOpacity => ready ? prism.X : 0;
    internal bool MoonVisible => moonInView;
    internal Vector3 MoonMask => new(MoonCenter, moonInView ? Math.Max(MoonRadius, Horizon) * .5f : 0);
    private Vector2 observerPosition;
    private bool ready, failed;

    public CrazelyseonOrrery(Mod mod)
    {
        this.mod = mod;
        Main.OnPreDraw += Render;
        On_Main.DrawSunAndMoon += PositionMoon;
        On_Main.DoDraw_WallsTilesNPCs += DrawSky;
    }

    public void Reset()
    {
        moonInView = false;
        ResetScene();
    }

    private void ResetScene()
    {
        ready = false;
        serial = 0;
        opacity = stage = time = charge = burst = recoil = wind = turn = travel = 0;
        passage = finale = collapse = release = rebirth = 0;
        breakPoint = Origin;
        formation = 0;
        shear = 0;
        prism = Vector4.Zero;
        skippedPhase = 0;
    }

    public void Dispose()
    {
        Main.OnPreDraw -= Render;
        On_Main.DrawSunAndMoon -= PositionMoon;
        On_Main.DoDraw_WallsTilesNPCs -= DrawSky;
        Main.QueueMainThreadAction(() =>
        {
            ReleaseTargets();
            material?.Dispose();
        });
    }

    private static float Ramp(float t, float start, float duration) => Smooth((t - start) / duration);

    public void Update(Crazelyseon boss, CrazelyseonHazard blade)
    {
        Player observer = Main.LocalPlayer;
        moonInView = boss is { Ready: true } && !observer.ghost && !Main.dayTime &&
            observer.DistanceSQ(boss.NPC.Center) <= DisengageRange * DisengageRange;
        if (moonInView)
            Lighting.AddLight(observer.Center, new Vector3(.70f, .81f, 1f));
        if (failed || serial == 0 && boss == null) return;
        var settings = ModContent.GetInstance<CrazelyseonVisualConfig>();
        if (!settings.Orrery)
        {
            if (serial != 0) ResetScene();
            return;
        }
        if (!moonInView || boss is not { PermitsHazards: true, Phase: >= 2 })
        {
            if (serial == 0) return;
            // A brief afterimage; the sky must also clear on a wipe or despawn.
            opacity = Math.Max(0, opacity - .036f);
            prism = Vector4.Zero;
            shear *= .78f;
            burst *= .74f;
            recoil *= .81f;
            if (release > 0) release = Math.Min(1, release + .038f);
            if (opacity == 0) ResetScene();
            return;
        }

        if (serial != boss.Serial)
        {
            ResetScene();
            serial = boss.Serial;
        }
        bool changing = boss.Attack == Move.Rebirth;
        bool dying = boss.Attack == Move.Death;
        float t = boss.VisualTick;
        stage = boss.Phase - (changing ? 1 - Ramp(t, 4, 85) : 0);
        formation = changing && boss.Phase == 2 ? Ramp(t, 12, 70) : 1;
        opacity = Math.Min(opacity + .026f, changing && boss.Phase == 2 ? Ramp(t, 4, 52) : 1);

        time += 1f / 60f;
        rebirth = changing ? Ramp(t, 8, 60) * (1 - Ramp(t, 81, 32)) : 0;
        finale = dying ? Ramp(t, 0, 55) : 0;
        collapse = dying ? Ramp(t, FinalBreak - 40, 40) : 0;
        release = dying ? Math.Clamp((t - FinalBreak + 1) / 24f, 0, 1) : 0;
        float infall = dying ? Ramp(t, InfallStart - 48, 81) * (1 - Ramp(t, InfallEnd - 16, 64)) : 0;
        float spiral = boss.Attack == Move.InwardSpiral ? .31f : 0;
        float eclipse = boss.Attack == Move.Eclipse ? .42f * Ramp(t, 0, 128) * (1 - Ramp(t, 350, 100)) : 0;
        float tunnel = Math.Max(Math.Max(spiral, eclipse), dying ?
            .56f * Ramp(t, FirstWheel - 58, 96) * (1 - Ramp(t, FirstWheel + 106, 92)) : 0);
        passage = MathHelper.Lerp(passage, Math.Max(tunnel, infall), .016f);

        // Keep hit flashes and shock fronts local. The whole sky builds up
        // over seconds, and warms only during a phase change or the finale.
        charge = MathHelper.Lerp(charge, .08f * (stage - 1) + .26f * rebirth, .017f);
        burst = MathHelper.Lerp(burst, .14f * rebirth + .55f * collapse, .022f);
        recoil = MathHelper.Lerp(recoil, .27f * rebirth + .19f * passage, .018f);
        wind = MathHelper.Lerp(wind, .15f * (stage - 1) + .55f * charge + rebirth + passage * 1.46f + 3f * collapse, .022f);
        turn += (.094f + .23f * wind + .32f * recoil) / 60f;
        travel += (.13f + .52f * wind + 1.25f * infall + recoil) / 60f;

        // Let the last shock erupt at the world-space break, without dragging
        // the moon after the moving player or boss.
        breakPoint = Origin;
        if (dying)
        {
            Vector2 view = new(Main.screenWidth, Main.screenHeight);
            Vector2 point = (boss.BreakCenter - Main.screenPosition - view * .5f) * Main.GameViewMatrix.Zoom;
            breakPoint = point * new Vector2(2f, -2f) / view.Y;
        }
        Vector2 half = new(Main.screenWidth * .5f, Main.screenHeight * .5f);
        observerPosition = (observer.Center - Main.screenPosition - half) * Main.GameViewMatrix.Zoom / Math.Max(1, half.Y);
        observerPosition.Y = -observerPosition.Y;
        UpdateCut(blade, observer);
        UpdateMirrors(boss, settings.Kaleidoscope);
    }

    private void UpdateMirrors(Crazelyseon boss, bool enabled)
    {
        prism = Vector4.Zero;
        // Rebirth clears the previous epoch, including shade contact. Soil
        // exposure, score layers, rim volleys and the body are inactive here.
        // Finish at beat 92 of 116: 30 real updates to reorient before the fold.
        if (!enabled || boss.Attack != Move.Rebirth || boss.Phase < 3 || skippedPhase == boss.Phase) return;
        float beat = boss.VisualTick;
        if (beat <= 8 || beat >= 92) return;

        // A late network projectile or another encounter can still be present.
        // Skip the rest of this transition instead of flashing on and off or
        // removing somebody else's projectile.
        Vector2 margin = new(320f);
        Vector2 top = Main.screenPosition - margin;
        Vector2 bottom = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) + margin;
        foreach (Projectile shot in Main.ActiveProjectiles)
        {
            if (!shot.hostile || shot.damage <= 0) continue;
            if (shot.position.X > bottom.X || shot.position.Y > bottom.Y ||
                shot.position.X + shot.width < top.X || shot.position.Y + shot.height < top.Y) continue;
            skippedPhase = boss.Phase;
            return;
        }

        float mix = Ramp(beat, 8, 19) * (1 - Ramp(beat, 76, 16));
        float progress = Ramp(beat, 8, 84);
        prism = new Vector4(mix, progress, boss.Phase * 2, boss.Phase == 4 ? -1 : 1);
    }

    private void UpdateCut(CrazelyseonHazard blade, Player observer)
    {
        shear = 0;
        if (blade == null) return;
        float age = blade.FlightTime - FinaleBlade.Crossing;
        if (age < 0 || age >= 18) return;
        // Use the sampled position and both real blade axes, including when
        // the player has already left the warning. Only the distant sky moves.
        float reach = Smooth((1350f - observer.Distance(blade.Projectile.Center)) / 490f);
        shear = reach * Ramp(age, -.62f, 3.6f) * (1 - Ramp(age, 4, 14));
        Vector2 half = new(Main.screenWidth * .5f, Main.screenHeight * .5f);
        Vector2 point = (blade.Projectile.Center - Main.screenPosition - half) * Main.GameViewMatrix.Zoom / half.Y;
        cutPlane = new Vector4(point.X, -point.Y, blade.Axis.X, -blade.Axis.Y);
        crossCut = FinaleBlade.Count(blade) == 2;
    }

    private float Horizon => MathHelper.Lerp(MoonRadius, .233f + .023f * stage +
        .004f * MathF.Sin(time * .36f), formation)
        * (1 - .09f * passage) * (1 - .68f * collapse);

    private const string Root = "Assets/Effects/Crazelyseon/";
    private Effect material;
    private Texture2D turbulence;
    private RenderTarget2D scene, glow, split;
    private Texture2D backdrop;
    private readonly VertexPositionTexture[] quad =
    [
        new(new(-1,  1, 0), new(0, 0)), new(new(1,  1, 0), new(1, 0)),
        new(new(-1, -1, 0), new(0, 1)), new(new(1, -1, 0), new(1, 1))
    ];

    private void ReleaseTargets()
    {
        scene?.Dispose();
        glow?.Dispose();
        split?.Dispose();
        scene = glow = split = null;
        backdrop = null;
    }

    private void Prepare(GraphicsDevice g)
    {
        material ??= new Effect(g, mod.GetFileBytes(Root + "EventHorizon.fxc"));
        turbulence ??= ModContent.Request<Texture2D>("ArknightsMod/" + Root + "AccretionNoise",
            AssetRequestMode.ImmediateLoad).Value;
        float scale = Math.Min(1, Math.Min(1920f / Main.screenWidth, 1080f / Main.screenHeight));
        int w = Math.Max(4, (int)MathF.Round(Main.screenWidth * scale));
        int h = Math.Max(4, (int)MathF.Round(Main.screenHeight * scale));
        if (scene is { IsDisposed: false } && scene.Width == w && scene.Height == h) return;
        ReleaseTargets();
        scene = new RenderTarget2D(g, w, h, false, SurfaceFormat.Color, DepthFormat.Depth24);
        glow = new RenderTarget2D(g, w / 4, h / 4, false, SurfaceFormat.Color, DepthFormat.None);
    }

    private void Render(GameTime gameTime)
    {
        ready = false;
        if (failed || Main.gameMenu || serial == 0)
        {
            // Dispose on the render thread after the last frame that uses them.
            if (scene != null) ReleaseTargets();
            return;
        }
        if (Main.mapFullscreen || opacity <= .001f || Main.screenWidth < 1 || Main.screenHeight < 1) return;
        GraphicsDevice g = Main.instance.GraphicsDevice;
        // Only change targets at the frame boundary. Never clear Terraria's
        // depth buffer, draw over a player or invalidate an in-flight scene.
        if (g.GetRenderTargets().Length != 0) return;
        var viewport = g.Viewport;
        var scissor = g.ScissorRectangle;
        var blend = g.BlendState;
        var depth = g.DepthStencilState;
        var raster = g.RasterizerState;
        var vertices = g.GetVertexBuffers();
        var indices = g.Indices;
        var previous = g.Textures[0];
        var sampler = g.SamplerStates[0];
        var previousMoon = g.Textures[1];
        var moonSampler = g.SamplerStates[1];
        try
        {
            Prepare(g);
            g.Textures[0] = null;
            g.SetRenderTarget(scene);
            g.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Black, 1, 0);
            g.RasterizerState = RasterizerState.CullNone;
            g.DepthStencilState = DepthStencilState.None;
            g.BlendState = BlendState.Opaque;
            var p = material.Parameters;
            p["View"].SetValue(new Vector4(Origin.X, Origin.Y, (float)scene.Width / scene.Height, Camera));
            p["Clock"].SetValue(new Vector4(time, turn, wind, travel));
            p["Drive"].SetValue(new Vector4(stage, charge, recoil, burst));
            p["Transit"].SetValue(new Vector4(passage, finale, collapse, release));
            p["Horizon"].SetValue(Horizon);
            p["BreakPoint"].SetValue(breakPoint);
            p["Observer"].SetValue(observerPosition);
            p["Pixel"].SetValue(new Vector2(1f / scene.Width, 1f / scene.Height));
            g.Textures[0] = turbulence;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            material.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleStrip, quad, 0, 2);
            DrawMechanism(g);

            backdrop = scene;
            // Mirrors and slashes are mutually exclusive and share this target.
            if (shear > .001f || prism.X > .001f)
            {
                split ??= new RenderTarget2D(g, scene.Width, scene.Height, false, SurfaceFormat.Color, DepthFormat.None);
                g.SetRenderTarget(split);
                g.DepthStencilState = DepthStencilState.None;
                g.Textures[0] = scene;
                g.SamplerStates[0] = SamplerState.LinearClamp;
                p["CutPlane"].SetValue(cutPlane);
                p["Cut"].SetValue(new Vector2(shear, crossCut ? 1 : 0));
                p["Prism"].SetValue(prism);
                material.CurrentTechnique.Passes[prism.X > .001f ? 4 : 3].Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleStrip, quad, 0, 2);
                backdrop = split;
            }

            // Draw into the current target after space folds or splits. The
            // lunar image has one centre even when the stars have ten.
            var moon = LunarTexture;
            p["Lunar"].SetValue(new Vector4(formation, (float)moon.Width / moon.Height,
                MoonRadius, prism.X));
            g.DepthStencilState = DepthStencilState.None;
            g.BlendState = BlendState.AlphaBlend;
            g.Textures[0] = turbulence;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            g.Textures[1] = moon;
            g.SamplerStates[1] = SamplerState.LinearClamp;
            material.CurrentTechnique.Passes[5].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleStrip, quad, 0, 2);

            g.SetRenderTarget(glow);
            g.DepthStencilState = DepthStencilState.None;
            g.BlendState = BlendState.Opaque;
            g.Textures[0] = backdrop;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            material.CurrentTechnique.Passes[2].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleStrip, quad, 0, 2);
            ready = true;
        }
        catch (Exception ex)
        {
            // Keep the ordinary encounter playable on unsupported backends.
            failed = true;
            mod.Logger.Warn("Crazelyseon sky disabled for this session.", ex);
        }
        finally
        {
            g.SetRenderTarget(null);
            g.Viewport = viewport;
            g.ScissorRectangle = scissor;
            g.BlendState = blend;
            g.DepthStencilState = depth;
            g.RasterizerState = raster;
            g.SetVertexBuffers(vertices);
            g.Indices = indices;
            g.Textures[0] = previous;
            g.SamplerStates[0] = sampler;
            g.Textures[1] = previousMoon;
            g.SamplerStates[1] = moonSampler;
        }
    }

    // Use the world's own lunar surface, including resource packs. Only the
    // disc on screen is full. Never change the world's actual moon phase.
    private static Texture2D LunarTexture =>
        TextureAssets.Moon[Math.Clamp((int)Main.moonType, 0, TextureAssets.Moon.Length - 1)].Value;

    private static bool WorldView => !Main.gameMenu && !Main.mapFullscreen && !CaptureManager.Instance.IsCapturing;

    private void PositionMoon(On_Main.orig_DrawSunAndMoon orig, Main self, Main.SceneArea area,
        Color moonColor, Color sunColor, float mushroom)
    {
        // Vanilla shifts the moon vertically with the player's altitude.
        // Give the world pass sole ownership while the encounter is visible.
        bool replace = (moonInView || ready) && !Main.dayTime && WorldView;
        orig(self, area, replace ? Color.Transparent : moonColor, sunColor, mushroom);
    }

    private void DrawMoon(Vector2 start, Vector2 extent)
    {
        Texture2D moon = LunarTexture;
        halo ??= ModContent.Request<Texture2D>("ArknightsMod/Common/Particle/DefaultParticle",
            AssetRequestMode.ImmediateLoad).Value;
        Vector2 center = start + extent * MoonCenter;
        float diameter = extent.Y * MoonRadius;
        float pulse = .9f + .1f * MathF.Cos(Main.GlobalTimeWrappedHourly * 1.8f);
        Main.spriteBatch.Draw(halo, center, null, new Color(60, 94, 255, 0) * (.46f * pulse),
            0, halo.Size() * .5f, diameter * 4.5f / halo.Width, SpriteEffects.None, 0);
        Main.spriteBatch.Draw(halo, center, null, new Color(135, 200, 255, 0) * .76f,
            0, halo.Size() * .5f, diameter * 1.88f / halo.Width, SpriteEffects.None, 0);
        Main.spriteBatch.Draw(moon, center, new Rectangle(0, 0, moon.Width, moon.Width),
            new Color(204, 224, 255), 0, new Vector2(moon.Width * .5f), diameter / moon.Width, SpriteEffects.None, 0);
    }

    private void DrawSky(On_Main.orig_DoDraw_WallsTilesNPCs orig, Main self)
    {
        if ((moonInView || ready) && WorldView)
        {
            // This batch is already in the world transform. Undo its zoom
            // once, leaving gravity inversion and the existing lens intact.
            Matrix inv = Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
            Vector2 a = Vector2.Transform(Vector2.Zero, inv);
            Vector2 b = Vector2.Transform(new Vector2(Main.screenWidth, Main.screenHeight), inv);
            Vector2 start = Vector2.Min(a, b) - Vector2.One;
            Vector2 extent = Vector2.Max(a, b) - start + Vector2.One;
            if (moonInView && !Main.dayTime && (!ready || opacity < 1)) DrawMoon(start, extent);
            if (ready)
            {
                Main.spriteBatch.Draw(backdrop, start, null, Color.White * opacity, 0, Vector2.Zero,
                    extent / backdrop.Size(), SpriteEffects.None, 0);
                Main.spriteBatch.Draw(glow, start, null, Color.White * opacity, 0, Vector2.Zero,
                    extent / glow.Size(), SpriteEffects.None, 0);
            }
        }
        orig(self);
    }
}
