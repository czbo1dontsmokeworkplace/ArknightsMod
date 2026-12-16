using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Common.VisualEffects;

// Local renderer used only by the 2026-12 rework of Ch'en the Holungday, SilverAsh, Bagpipe and Blaze.
// Client-side particles + soft primitive ribbons drawn right after vanilla projectiles.
internal enum RfxKind : byte { Bloom, Ring, Tear, Star, Shard, Smoke, Line, Flake }

internal struct RfxParticle
{
    public RfxKind Kind;
    public Vector2 Position, Velocity, Size;
    public float Rotation, Spin, Drag, Grow, Gravity;
    public Color Color;
    public int Life, MaxLife, Delay;
    public bool FadeIn;
}

internal struct RfxStrip
{
    public Vector2[] Points;
    public float[] Widths;
    public Color[] Colors;
    public bool Additive;
}

internal struct RfxCrescent
{
    public Vector2 Center;
    public float Radius, Start, Sweep, Width;
    public Color Outer, Inner;
    public int Life, MaxLife;
    public int FollowPlayer;
}

public sealed class OperatorReworkVfx : ModSystem
{
    private const string Shpc = "ArknightsMod/Content/Textures/ShpcEnergy/";
    private static readonly List<RfxParticle> particles = new(768);
    private static readonly List<RfxStrip> strips = new(64);
    private static readonly List<RfxCrescent> crescents = new(16);
    private static BasicEffect effect;
    private static float flash, flashDecay;
    private static Color flashColor = Color.White;

    public override void Load()
    {
        if (Main.dedServ) return;
        On_Main.DrawProjectiles += DrawAfterProjectiles;
    }
    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DrawProjectiles -= DrawAfterProjectiles;
        BasicEffect old = effect; effect = null;
        if (old != null) Main.QueueMainThreadAction(() => old.Dispose());
        particles.Clear(); strips.Clear(); crescents.Clear();
    }
    public override void OnWorldUnload() { particles.Clear(); strips.Clear(); crescents.Clear(); flash = 0; }

    // ---------- public API ----------
    internal static void Spawn(RfxKind kind, Vector2 position, Vector2 velocity, Vector2 size, Color color, int life,
        float rotation = 0, float drag = .9f, float grow = 1f, float spin = 0, float gravity = 0, bool fadeIn = false, int delay = 0)
    {
        if (Main.dedServ || particles.Count >= 1600 || life <= 0 || !OperatorFlightVfx.Finite(position)) return;
        particles.Add(new RfxParticle
        {
            Kind = kind, Position = position, Velocity = velocity, Size = size, Color = color, Life = 0, MaxLife = life,
            Rotation = rotation, Drag = drag, Grow = grow, Spin = spin, Gravity = gravity, FadeIn = fadeIn, Delay = delay
        });
    }
    internal static void Strip(IList<Vector2> points, Func<float, float> width, Func<float, Color> color, bool additive = true)
    {
        if (Main.dedServ || points == null || points.Count < 2 || strips.Count > 256) return;
        int n = points.Count;
        var s = new RfxStrip { Points = new Vector2[n], Widths = new float[n], Colors = new Color[n], Additive = additive };
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f);
            s.Points[i] = points[i]; s.Widths[i] = Math.Max(0, width(t)); s.Colors[i] = color(t);
        }
        strips.Add(s);
    }
    // A crescent swept over the first 45% of its life, then fading. Angles in radians, sweep may be negative.
    internal static void Crescent(Vector2 center, float radius, float start, float sweep, float width, Color outer, Color inner,
        int life, int followPlayer = -1)
    {
        if (Main.dedServ || crescents.Count > 24) return;
        crescents.Add(new RfxCrescent
        {
            Center = followPlayer >= 0 ? center - Main.player[followPlayer].MountedCenter : center,
            Radius = radius, Start = start, Sweep = sweep, Width = width, Outer = outer, Inner = inner,
            Life = 0, MaxLife = life, FollowPlayer = followPlayer
        });
    }
    internal static void ScreenFlash(float strength, int frames, Color color)
    {
        if (Main.dedServ) return;
        flash = Math.Max(flash, strength); flashDecay = strength / Math.Max(1, frames); flashColor = color;
    }
    internal static Texture2D Tex(string path) => ModContent.Request<Texture2D>(path).Value;

    // Finds the ground directly below a point (top of the first solid tile), or null.
    internal static Vector2? GroundBelow(Vector2 point, int maxTiles = 14)
    {
        int x = (int)(point.X / 16f), y = (int)(point.Y / 16f);
        for (int i = 0; i < maxTiles; i++)
        {
            int ty = y + i;
            if (!WorldGen.InWorld(x, ty, 10)) break;
            Tile tile = Main.tile[x, ty];
            if (tile.HasTile && !tile.IsActuated && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]))
                return new Vector2(point.X, ty * 16f);
        }
        return null;
    }
    internal static float SurfaceNear(float x, float baseY)
    {
        Vector2? g = GroundBelow(new Vector2(x, baseY - 40), 6);
        return g?.Y ?? baseY;
    }

    // ---------- update ----------
    public override void PostUpdateDusts()
    {
        if (Main.dedServ) return;
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            RfxParticle p = particles[i];
            if (p.Delay > 0) { p.Delay--; particles[i] = p; continue; }
            p.Life++;
            if (p.Life >= p.MaxLife) { particles.RemoveAt(i); continue; }
            p.Position += p.Velocity;
            p.Velocity *= p.Drag;
            p.Velocity.Y += p.Gravity;
            p.Rotation += p.Spin;
            p.Size *= p.Grow;
            particles[i] = p;
        }
        for (int i = crescents.Count - 1; i >= 0; i--)
        {
            RfxCrescent c = crescents[i];
            if (++c.Life >= c.MaxLife) { crescents.RemoveAt(i); continue; }
            crescents[i] = c;
        }
        flash = Math.Max(0, flash - flashDecay);
    }

    // ---------- draw ----------
    private static void DrawAfterProjectiles(On_Main.orig_DrawProjectiles orig, Main self)
    {
        orig(self);
        if (Main.dedServ || Main.gameMenu) { strips.Clear(); return; }
        try { DrawAll(); }
        catch (Exception e) { ModContent.GetInstance<global::ArknightsMod.ArknightsMod>().Logger.Warn("OperatorReworkVfx draw failed: " + e.Message); }
        strips.Clear();
    }
    private static void DrawAll()
    {
        if (particles.Count == 0 && strips.Count == 0 && crescents.Count == 0 && flash <= 0) return;
        foreach (RfxCrescent c in crescents) QueueCrescent(c);
        // Alpha-blended pass (smoke, slime bodies).
        DrawStrips(false);
        DrawParticlePass(smoke: true);
        DrawStrips(true);
        DrawParticlePass(smoke: false);
        if (flash > 0.01f)
        {
            SpriteBatch sb = Main.spriteBatch;
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.PointClamp, DepthStencilState.None,
                RasterizerState.CullNone, null, Matrix.Identity);
            try
            {
                sb.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight),
                    flashColor * Math.Min(1f, flash));
            }
            finally
            {
                sb.End();
            }
        }
    }

    private static void DrawParticlePass(bool smoke)
    {
        SpriteBatch sb = Main.spriteBatch;
        sb.Begin(SpriteSortMode.Deferred, smoke ? BlendState.AlphaBlend : BlendState.Additive, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            foreach (RfxParticle p in particles)
                if (p.Delay <= 0 && (p.Kind == RfxKind.Smoke) == smoke)
                    DrawParticle(sb, p);
        }
        finally
        {
            sb.End();
        }
    }
    private static void QueueCrescent(RfxCrescent c)
    {
        Vector2 center = c.FollowPlayer >= 0 && Main.player[c.FollowPlayer].active
            ? Main.player[c.FollowPlayer].MountedCenter + c.Center : c.Center;
        float life = c.Life / (float)c.MaxLife;
        float reveal = Math.Min(1f, life / .45f);
        float fade = life < .45f ? 1f : 1f - (life - .45f) / .55f;
        fade = Math.Max(0, fade);
        // The tail of the arc erodes as it fades so the crescent "closes" toward its tip.
        float tail = life < .45f ? 0f : (life - .45f) / .55f * .7f;
        const int n = 36;
        var pts = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float t = MathHelper.Lerp(tail, reveal, i / (n - 1f));
            pts[i] = center + (c.Start + c.Sweep * t).ToRotationVector2() * c.Radius;
        }
        float w = c.Width;
        Strip(pts, t => w * MathF.Pow(MathF.Sin(MathHelper.Pi * MathHelper.Clamp(t * .92f + .04f, 0, 1)), .7f) * (.35f + .65f * t),
            t => c.Outer * (fade * (.25f + .75f * t)));
        var inner = new Vector2[n];
        for (int i = 0; i < n; i++) inner[i] = center + (pts[i] - center) * .985f;
        Strip(inner, t => w * .32f * MathF.Sin(MathHelper.Pi * MathHelper.Clamp(t, .02f, .98f)) * (.3f + .7f * t),
            t => c.Inner * (fade * (.2f + .8f * t)));
    }
    private static void DrawParticle(SpriteBatch sb, RfxParticle p)
    {
        float t = p.Life / (float)p.MaxLife;
        float alpha = p.FadeIn ? (t < .2f ? t / .2f : (1 - t) / .8f) : 1 - t;
        alpha = MathHelper.Clamp(alpha, 0, 1);
        Color color = p.Color * alpha;
        Vector2 pos = p.Position - Main.screenPosition;
        switch (p.Kind)
        {
            case RfxKind.Bloom:
            case RfxKind.Smoke:
                Draw(sb, Tex(Shpc + "BloomCircle"), pos, p.Size, color, p.Rotation); break;
            case RfxKind.Ring:
                Draw(sb, Tex(Shpc + "BloomRing"), pos, p.Size, color, p.Rotation); break;
            case RfxKind.Tear:
                Draw(sb, Tex("Terraria/Images/Extra_98"), pos, p.Size, color, p.Rotation + MathHelper.PiOver2); break;
            case RfxKind.Star:
                Texture2D tear = Tex("Terraria/Images/Extra_98");
                Draw(sb, tear, pos, p.Size, color, p.Rotation);
                Draw(sb, tear, pos, p.Size, color, p.Rotation + MathHelper.PiOver2);
                Draw(sb, tear, pos, p.Size * .55f, color * .7f, p.Rotation + MathHelper.PiOver4);
                Draw(sb, tear, pos, p.Size * .55f, color * .7f, p.Rotation - MathHelper.PiOver4);
                Draw(sb, Tex(Shpc + "BloomCircle"), pos, new Vector2(p.Size.Y * .6f), color * .6f, 0);
                break;
            case RfxKind.Shard:
            case RfxKind.Flake:
                Draw(sb, Terraria.GameContent.TextureAssets.MagicPixel.Value, pos, p.Size, color, p.Rotation, new Rectangle(0, 0, 1, 1));
                if (p.Kind == RfxKind.Flake)
                    Draw(sb, Terraria.GameContent.TextureAssets.MagicPixel.Value, pos, p.Size, color, p.Rotation + MathHelper.PiOver4, new Rectangle(0, 0, 1, 1));
                break;
            case RfxKind.Line:
                Draw(sb, Terraria.GameContent.TextureAssets.MagicPixel.Value, pos, p.Size, color, p.Rotation, new Rectangle(0, 0, 1, 1));
                break;
        }
    }
    private static void Draw(SpriteBatch sb, Texture2D tex, Vector2 pos, Vector2 size, Color color, float rotation, Rectangle? frame = null)
    {
        Rectangle src = frame ?? tex.Bounds;
        if (src.Width <= 0 || src.Height <= 0 || !OperatorFlightVfx.Finite(pos)) return;
        Vector2 scale = new(size.X / src.Width, size.Y / src.Height);
        sb.Draw(tex, pos, src, color, rotation, src.Size() * .5f, scale, SpriteEffects.None, 0);
    }
    private static void DrawStrips(bool additive)
    {
        int count = 0;
        foreach (RfxStrip s in strips) if (s.Additive == additive) count += (s.Points.Length - 1) * 12;
        if (count == 0) return;
        var device = Main.instance.GraphicsDevice;
        effect ??= new BasicEffect(device) { VertexColorEnabled = true, TextureEnabled = false, LightingEnabled = false };
        effect.World = Matrix.Identity;
        effect.View = Main.GameViewMatrix.TransformationMatrix;
        effect.Projection = Matrix.CreateOrthographicOffCenter(0, device.Viewport.Width, device.Viewport.Height, 0, -1, 1);
        var verts = new VertexPositionColor[count];
        int k = 0;
        foreach (RfxStrip s in strips)
        {
            if (s.Additive != additive) continue;
            int n = s.Points.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = s.Points[i] - Main.screenPosition, b = s.Points[i + 1] - Main.screenPosition;
                Vector2 dirA = (i > 0 ? b - (s.Points[i - 1] - Main.screenPosition) : b - a).SafeNormalize(Vector2.UnitX);
                Vector2 dirB = (i + 2 < n ? (s.Points[i + 2] - Main.screenPosition) - a : b - a).SafeNormalize(Vector2.UnitX);
                Vector2 na = new(-dirA.Y, dirA.X), nb = new(-dirB.Y, dirB.X);
                Color ca = s.Colors[i], cb = s.Colors[i + 1];
                Color ea = Color.Transparent, eb = Color.Transparent;
                Vector3 la = new(a + na * s.Widths[i], 0), ra = new(a - na * s.Widths[i], 0), ma = new(a, 0);
                Vector3 lb = new(b + nb * s.Widths[i + 1], 0), rb = new(b - nb * s.Widths[i + 1], 0), mb = new(b, 0);
                // left half
                verts[k++] = new(la, ea); verts[k++] = new(ma, ca); verts[k++] = new(lb, eb);
                verts[k++] = new(lb, eb); verts[k++] = new(ma, ca); verts[k++] = new(mb, cb);
                // right half
                verts[k++] = new(ma, ca); verts[k++] = new(ra, ea); verts[k++] = new(mb, cb);
                verts[k++] = new(mb, cb); verts[k++] = new(ra, ea); verts[k++] = new(rb, eb);
            }
        }
        BlendState oldBlend = device.BlendState; RasterizerState oldRaster = device.RasterizerState;
        DepthStencilState oldDepth = device.DepthStencilState;
        try
        {
            device.BlendState = additive ? BlendState.Additive : BlendState.NonPremultiplied;
            device.RasterizerState = RasterizerState.CullNone;
            device.DepthStencilState = DepthStencilState.None;
            foreach (EffectPass pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                device.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, k / 3);
            }
        }
        finally
        {
            device.BlendState = oldBlend; device.RasterizerState = oldRaster; device.DepthStencilState = oldDepth;
        }
    }
}
