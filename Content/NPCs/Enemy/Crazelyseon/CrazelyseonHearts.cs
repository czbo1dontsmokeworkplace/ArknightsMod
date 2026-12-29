using System;
using ArknightsMod.Content.NPCs.Enemy.Isharmla;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

// The only pixels we sample are from this small, transparent life display.
// The caption is kept in a separate strip so it cannot become part of the ash.
[Autoload(Side = ModSide.Client)]
public sealed class CrazelyseonHearts : ModResourceOverlay
{
    private const int Width = 360, Height = 104;
    internal static readonly Rectangle Caption = new(0, Height, Width, 40);
    internal Rectangle Bar { get; private set; }
    internal bool HasCaption { get; private set; }
    private bool capturing;
    private int serial;
    private bool tidal, sampled;
    private RenderTarget2D image;
    private Vector2 min, max;
    internal Vector2 Pivot { get; private set; }
    internal RenderTarget2D ImageFor(int id, bool water = false) =>
        id == serial && tidal == water && image?.IsDisposed == false ? image : null;

    // Both finales borrow the same display. Keep their encounter IDs separate
    // even if one boss vanishes and the other is spawned in the same frame.
    private static bool Taken => Crazelyseon.FinaleFor(Main.LocalPlayer) != null ||
        IsharmlaFinale.For(Main.LocalPlayer) != null;

    private static bool TryGetBeat(out int id, out bool water, out float beat)
    {
        if (Crazelyseon.FinaleFor(Main.LocalPlayer) is { } boss)
        {
            id = boss.Serial;
            water = false;
            beat = boss.HeartBeat;
            return true;
        }
        var tide = IsharmlaFinale.For(Main.LocalPlayer);
        id = tide?.Encounter ?? 0;
        water = true;
        beat = tide == null ? 0 : IsharmlaHearts.PullBeat(IsharmlaFinale.Elapsed(tide));
        return tide != null;
    }

    public override void Load()
    {
        Main.OnPreDraw += Take;
        On_HorizontalBarsPlayerResourcesDisplaySet.DrawLifeBarText += DrawLifeText;
        On_FancyClassicPlayerResourcesDisplaySet.DrawLifeBarText += DrawHeartText;
        On_CommonResourceBarMethods.DrawLifeMouseOver += LifeHover;
    }

    public override void Unload()
    {
        Main.OnPreDraw -= Take;
        On_HorizontalBarsPlayerResourcesDisplaySet.DrawLifeBarText -= DrawLifeText;
        On_FancyClassicPlayerResourcesDisplaySet.DrawLifeBarText -= DrawHeartText;
        On_CommonResourceBarMethods.DrawLifeMouseOver -= LifeHover;
        var old = image;
        image = null;
        Main.QueueMainThreadAction(() => old?.Dispose());
    }

    // Horizontal bars draw the caption *before* the resource overlay callbacks.
    private void DrawLifeText(On_HorizontalBarsPlayerResourcesDisplaySet.orig_DrawLifeBarText orig,
        SpriteBatch batch, Vector2 anchor)
    {
        if (capturing) orig(batch, anchor + new Vector2(0, Height));
        else if (!Taken) orig(batch, anchor);
    }

    private void DrawHeartText(On_FancyClassicPlayerResourcesDisplaySet.orig_DrawLifeBarText orig,
        SpriteBatch batch, Vector2 anchor)
    {
        if (capturing) orig(batch, anchor + new Vector2(0, Height));
        else orig(batch, anchor);
    }

    // A horizontal bar keeps its previous hover flag when drawing is skipped.
    private static void LifeHover(On_CommonResourceBarMethods.orig_DrawLifeMouseOver orig)
    {
        if (!Taken) orig();
    }

    public override bool PreDrawResourceDisplay(PlayerStatsSnapshot snapshot, IPlayerResourcesDisplaySet display,
        bool drawingLife, ref Color textColor, out bool drawText)
    {
        drawText = !capturing;
        if (capturing) return drawingLife;
        if (!drawingLife || !TryGetBeat(out _, out _, out float beat)) return true;
        // Classic has an independent text pass. Fade it in its native slot.
        drawText = display is ClassicPlayerResourcesDisplaySet && beat < 12;
        if (drawText) textColor *= CaptionFade(beat);
        return false;
    }

    internal static float CaptionFade(float beat) => 1 - Crazelyseon.Smooth(beat / 12);

    public override bool DisplayHoverText(PlayerStatsSnapshot snapshot, IPlayerResourcesDisplaySet display, bool drawingLife)
        => !capturing && (!drawingLife || !Taken);

    public override bool PreDrawResource(ResourceOverlayDrawContext context)
    {
        if (!capturing) return true;
        Vector2 origin = context.position + new Vector2(Width - Main.screenWidth, 0) - context.origin * context.scale;
        Vector2 size = context.source?.Size() ?? context.texture.Value.Size();
        min = Vector2.Min(min, origin);
        max = Vector2.Max(max, origin + size * context.scale);
        return true;
    }

    private void Take(GameTime _)
    {
        if (Main.gameMenu || Main.LocalPlayer is not { active: true }) { serial = 0; return; }
        if (!TryGetBeat(out int id, out bool water, out float beat)) { serial = 0; return; }
        if ((id == serial && tidal == water) || beat >= Crazelyseon.HeartBreak || Main.mapFullscreen || Main.hideUI) return;
        var display = Main.ResourceSetsManager.ActiveSet;
        if (display == null) return;
        GraphicsDevice g = Main.instance.GraphicsDevice;
        if (g.GetRenderTargets().Length != 0) return;
        var viewport = g.Viewport;
        var scissor = g.ScissorRectangle;
        var blend = g.BlendState;
        var depth = g.DepthStencilState;
        var raster = g.RasterizerState;
        var texture = g.Textures[0];
        var sampler = g.SamplerStates[0];
        var vertices = g.GetVertexBuffers();
        var indices = g.Indices;
        try
        {
            // With full horizontal labels the mana caption begins at y=65.
            Bar = new Rectangle(0, 0, Width, display is HorizontalBarsPlayerResourcesDisplaySet ? 60 : Height);
            HasCaption = display.ConfigKey is "NewWithText" or "HorizontalBarsWithText" or "HorizontalBarsWithFullText";
            int h = Caption.Bottom;
            if (image == null || image.IsDisposed || image.Height != h || image.GraphicsDevice != g)
            {
                image?.Dispose();
                image = new RenderTarget2D(g, Width, h);
            }
            g.Textures[0] = null;
            g.SetRenderTarget(image);
            g.Clear(Color.Transparent);
            min = new Vector2(Width, h);
            max = Vector2.Zero;
            var batch = Main.spriteBatch;
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
                RasterizerState.CullNone, null, Matrix.CreateTranslation(Width - Main.screenWidth, 0, 0));
            capturing = true;
            try { display.Draw(); }
            finally { capturing = false; batch.End(); }
            Pivot = max.X > min.X ? (min + max) * .5f : new Vector2(Width - 170f, Bar.Height * .46f);
            serial = id;
            tidal = water;
            sampled = false;
            ashCount = 0;
        }
        finally
        {
            g.SetRenderTarget(null);
            g.Viewport = viewport;
            g.ScissorRectangle = scissor;
            g.BlendState = blend;
            g.DepthStencilState = depth;
            g.RasterizerState = raster;
            g.Textures[0] = texture;
            g.SamplerStates[0] = sampler;
            g.SetVertexBuffers(vertices);
            g.Indices = indices;
        }
    }

    private readonly record struct Flake(Vector2 Origin, Vector2 Drift, Vector2 Ejection, Color Tint, float Phase, float Delay, float Life, float Size);
    private Color[] pixels;
    private Flake[] flakes;
    private int ashCount;
    internal int FirstColumn { get; private set; }
    internal int EndColumn { get; private set; }

    internal ReadOnlySpan<Color> ReadLifePixels()
    {
        int total = Bar.Width * Bar.Height;
        pixels ??= new Color[Width * Height];
        if (!sampled)
        {
            image.GetData(0, Bar, pixels, 0, total);
            FirstColumn = Width;
            EndColumn = 0;
            for (int i = 0; i < total; i++)
            {
                if (pixels[i].A < 12) continue;
                FirstColumn = Math.Min(FirstColumn, i % Width);
                EndColumn = Math.Max(EndColumn, i % Width + 1);
            }
            sampled = true;
        }
        return pixels.AsSpan(0, total);
    }

    // One sample per original HUD texel. A shared gust carries the whole
    // silhouette, while local eddies loosen the edges at different speeds.
    private void Sample()
    {
        var sourcePixels = ReadLifePixels();
        flakes ??= new Flake[8192];
        Random random = new(serial);
        float wind = Math.Clamp(Main.windSpeedCurrent, -1f, 1f);
        float side = wind < 0 ? -1 : 1;
        for (int i = 0; i < sourcePixels.Length; i++)
        {
            Color source = sourcePixels[i];
            if (source.A < 18) continue;
            Vector2 point = new Vector2(i % Width + .5f, i / Width + .5f) - Pivot;
            float brightness = (source.R + source.G + source.B) / 765f;
            float value = MathF.Min(.93f, .035f + brightness * .84f);
            float seed = random.NextSingle(), phase = point.X * .032f + point.Y * .077f;
            float delay = Math.Abs(point.X) * .025f + 2.5f * random.NextSingle();
            float life = 40 + seed * 27 + Math.Min(.8f, brightness) * 10;
            float gust = (64 + 155 * MathF.Abs(wind) + 76 * seed) * side;
            Vector2 drift = new(gust + point.X * .23f + 94 * (random.NextSingle() - .5f),
                -21 - seed * 133 + 47 * MathF.Sin(phase) + 90 * (random.NextSingle() - .5f));
            Color tint = new(value * .97f, value, value * 1.04f, 1f);
            if (ashCount == flakes.Length) Array.Resize(ref flakes, flakes.Length * 2);
            Vector2 ejection = new(point.X * .46f + drift.X * .12f,
                point.Y * 1.6f + 20 * MathF.Sin(phase + seed * 2));
            flakes[ashCount++] = new(point, drift, ejection, tint * (source.A / 255f), phase + 4.7f * random.NextSingle(),
                delay, life, .64f + random.NextSingle() * .85f);
        }
    }

    internal void DrawAsh(SpriteBatch batch, Texture2D pixel, Vector2 center, float age, float scale)
    {
        // Sampling occurs after the target was unbound many frames ago.
        if (ashCount == 0) Sample();
        for (int i = 0; i < ashCount; i++)
        {
            ref readonly Flake flake = ref flakes[i];
            float t = (age - flake.Delay) / flake.Life;
            if (t >= 1) continue;
            t = Math.Max(0, t);
            float carried = t * (.15f + .85f * t);
            float eddy = MathF.Sin(t * 7f + flake.Phase);
            // The wave ejects pieces outward before the wind takes over.
            float impulse = Math.Clamp((age - flake.Delay) / 14f, 0, 1);
            float kick = 1 - (1 - impulse) * (1 - impulse) * (1 - impulse);
            Vector2 point = flake.Origin + kick * flake.Ejection + carried * flake.Drift +
                new Vector2(eddy * 16, MathF.Cos(flake.Phase - 8 * t) * 10) * t;
            float fade = 1 - Crazelyseon.Smooth((t - .59f) / .41f);
            float size = MathHelper.Lerp(1.07f, flake.Size * (1 - .76f * t), Crazelyseon.Smooth(t * 4));
            float glow = MathF.Max(0, 1 - MathF.Abs(age - flake.Delay) / 6f);
            Color tint = Color.Lerp(flake.Tint, new Color(255, 221, 197), .87f * glow);
            batch.Draw(pixel, center + point * scale, null, tint * fade, t * eddy * 2, Vector2.One,
                scale * size * .5f, SpriteEffects.None, 0);
        }
    }
}
