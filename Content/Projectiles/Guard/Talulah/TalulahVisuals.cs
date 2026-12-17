using System;
using System.Runtime.InteropServices;
using ArknightsMod.Content.Items.Weapons.Guard.Talulah;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Talulah;

public sealed class TalulahVisuals : ModSystem
{
    internal const string BladeTexture = "ArknightsMod/Content/Items/Weapons/Guard/Talulah/TalulahSword";
    private static readonly Mesh Cuts = new();
    private static readonly Mesh CinderBodies = new();
    private static readonly Mesh CinderWakes = new();
    private static readonly Mesh CinderBlasts = new();
    private static readonly Mesh Eruptions = new();
    private static readonly Mesh Bursts = new();
    private static readonly Mesh Auras = new();
    private static Asset<Texture2D> blade;
    private static Asset<Texture2D> edge;
    private Effect material;

    private static void ClearMeshes()
    {
        Cuts.Clear();
        CinderBodies.Clear();
        CinderWakes.Clear();
        CinderBlasts.Clear();
        Eruptions.Clear();
        Bursts.Clear();
        Auras.Clear();
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Vertex(Vector2 position, Color tint, Vector2 uv, Vector2 data) : IVertexType
    {
        private readonly Vector2 Position = position;
        private readonly Color Tint = tint;
        private readonly Vector2 UV = uv;
        private readonly Vector2 Data = data;
        private static readonly VertexDeclaration Layout = new(
            new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
            new VertexElement(8, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(12, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(20, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));
        public VertexDeclaration VertexDeclaration => Layout;
    }

    private sealed class Mesh
    {
        private Vertex[] vertices = new Vertex[1024];
        internal int Count { get; private set; }

        internal void Clear() => Count = 0;

        internal void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint,
            Vector2 data, float u0 = 0f, float u1 = 1f)
        {
            if (Count + 6 > vertices.Length)
                Array.Resize(ref vertices, vertices.Length * 2);

            Vertex v0 = new(a, tint, new Vector2(u0, 0), data);
            Vertex v1 = new(b, tint, new Vector2(u1, 0), data);
            Vertex v2 = new(c, tint, new Vector2(u0, 1), data);
            Vertex v3 = new(d, tint, new Vector2(u1, 1), data);
            vertices[Count++] = v0;
            vertices[Count++] = v1;
            vertices[Count++] = v2;
            vertices[Count++] = v2;
            vertices[Count++] = v1;
            vertices[Count++] = v3;
        }

        internal void Draw(GraphicsDevice device, Effect effect, string technique)
        {
            if (Count == 0)
                return;
            effect.CurrentTechnique = effect.Techniques[technique];
            effect.CurrentTechnique.Passes[0].Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, Count / 3);
        }
    }

    public override void PostDrawTiles()
    {
        if (Main.gameMenu || Main.dedServ)
            return;

        ClearMeshes();
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (!Visible(p.Center, 160f))
                continue;
            switch (p.ModProjectile)
            {
                case TalulahSwing swing: swing.DrawArc(); break;
                case TalulahCinder cinder: cinder.DrawFlame(); break;
                case TalulahImpact impact: impact.DrawFlame(); break;
                case TalulahChannel channel: channel.DrawAura(); break;
            }
        }
        if (Cuts.Count + CinderBodies.Count + CinderWakes.Count + CinderBlasts.Count + Eruptions.Count + Bursts.Count + Auras.Count == 0)
            return;

        material ??= ModContent.Request<Effect>("ArknightsMod/Assets/Effects/TalulahFire", AssetRequestMode.ImmediateLoad).Value;
        var device = Main.instance.GraphicsDevice;
        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        RasterizerState raster = device.RasterizerState;
        try
        {
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            device.RasterizerState = RasterizerState.CullNone;
            material.Parameters["WorldToClip"].SetValue(Main.GameViewMatrix.TransformationMatrix
                * Matrix.CreateOrthographicOffCenter(0, device.Viewport.Width, device.Viewport.Height, 0, -1, 1));
            material.Parameters["Time"].SetValue(Main.GlobalTimeWrappedHourly);
            Auras.Draw(device, material, "Aura");
            Cuts.Draw(device, material, "Cut");
            CinderWakes.Draw(device, material, "MeteorWake");
            CinderBodies.Draw(device, material, "MeteorBody");
            Bursts.Draw(device, material, "Burst");
            CinderBlasts.Draw(device, material, "MeteorBlast");
            Eruptions.Draw(device, material, "Eruption");
        }
        finally
        {
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            device.BlendState = blend;
            device.DepthStencilState = depth;
            device.RasterizerState = raster;
        }
    }

    public override void Unload()
    {
        blade = edge = null;
        material = null;
        ClearMeshes();
    }

    internal static bool Visible(Vector2 center, float padding)
    {
        Vector2 screen = center - Main.screenPosition - new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        Vector2 zoom = Main.GameViewMatrix.Zoom;
        return MathF.Abs(screen.X * zoom.X) < Main.screenWidth * .5f + padding
            && MathF.Abs(screen.Y * zoom.Y) < Main.screenHeight * .5f + padding;
    }

    internal static void Blade(Vector2 grip, float angle, float reach, bool left, float heat, Color light)
    {
        MakeBlade(grip - Main.screenPosition, angle, reach, left, heat, light, out DrawData body, out DrawData glow);
        Main.EntitySpriteDraw(body);
        Main.EntitySpriteDraw(glow);
    }

    internal static void MakeBlade(Vector2 position, float angle, float reach, bool left, float heat, Color light,
        out DrawData baseBlade, out DrawData emissive)
    {
        blade ??= ModContent.Request<Texture2D>(BladeTexture, AssetRequestMode.ImmediateLoad);
        edge ??= ModContent.Request<Texture2D>(BladeTexture + "Edge", AssetRequestMode.ImmediateLoad);
        Vector2 origin = left ? new(53, 52) : new(11, 52);
        Vector2 textureAxis = left ? new(-51, -51) : new(51, -51);
        float rotation = angle - textureAxis.ToRotation();
        float scale = reach / textureAxis.Length();
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        baseBlade = new DrawData(blade.Value, position, null, Color.Lerp(light, new Color(255, 216, 196), .19f),
            rotation, origin, scale, flip);
        Color tint = Color.Lerp(new Color(167, 32, 9), new Color(255, 242, 204), heat);
        float glow = .19f + heat * .78f;
        emissive = new DrawData(edge.Value, position, null, new Color(tint.R, tint.G, tint.B, (byte)0) * glow,
            rotation, origin, scale, flip);
    }

    internal static void Arc(Vector2 grip, float angle, Func<float, float> motion, float progress,
        float windup, float end, float reach, bool heavy, bool whiteNight)
    {
        if (progress <= windup || progress >= end + .21f)
            return;

        float head = Math.Min(progress, end);
        float tail = Math.Max(windup, head - (heavy ? .29f : .205f));
        float intensity = MathHelper.Clamp((progress - windup) * 20f, 0, 1)
            * MathHelper.Clamp(1f - (progress - end) / .21f, 0f, 1f);
        Color tint = Color.White * (intensity * (heavy || whiteNight ? .93f : .65f));
        Vector2 center = grip - Main.screenPosition;
        Vector2 data = new(angle * 3f, heavy ? 1f : whiteNight ? .55f : 0f);

        const int slices = 24;
        for (int i = 0; i < slices; i++)
        {
            float a = i / (float)slices, b = (i + 1) / (float)slices;
            Vector2 first = motion(MathHelper.Lerp(head, tail, a)).ToRotationVector2();
            Vector2 next = motion(MathHelper.Lerp(head, tail, b)).ToRotationVector2();
            float insideA = MathHelper.Lerp(heavy ? .26f : .44f, .90f, a);
            float insideB = MathHelper.Lerp(heavy ? .26f : .44f, .90f, b);
            Cuts.Quad(center + first * (reach + 4f), center + next * (reach + 4f),
                center + first * reach * insideA, center + next * reach * insideB, tint, data, a, b);
        }
    }

    internal static void Cinder(Vector2 center, Vector2 forward, int identity, bool overload, float opacity)
        => Cinder(center, forward, identity, overload, opacity, 1f);

    internal static void Cinder(Vector2 center, Vector2 forward, int identity, bool overload, float opacity, float size)
    {
        if (opacity <= 0f)
            return;

        Vector2 point = center - Main.screenPosition;
        forward *= size;
        Vector2 normal = new(-forward.Y, forward.X);
        Color tint = Color.White * opacity;
        Vector2 style = new((identity % 17) * .59f, overload ? .68f : .28f);
        Vector2 glow = normal * 45f;
        Vector2 tip = point + forward * 8f;
        Vector2 rear = point - forward * (overload ? 174f : 138f);
        CinderWakes.Quad(tip - glow, rear - glow, tip + glow, rear + glow, tint, style);

        Vector2 back = point - forward * 80f;
        Vector2 front = point + forward * 80f;
        Vector2 side = normal * 48f;
        CinderBodies.Quad(back - side, front - side, back + side, front + side, tint, style);
    }

    internal static void CounterEruption(Vector2 feet, int age, int identity, int gravity)
    {
        if (age <= 0 || age >= 28)
            return;
        float time = age / 28f;
        Vector2 root = feet - Main.screenPosition + Vector2.UnitY * (12f * gravity);
        Vector2 top = root - Vector2.UnitY * ((42f + 174f * MathF.Sqrt(time)) * gravity);
        Vector2 side = Vector2.UnitX * (56f + 51f * time);
        Eruptions.Quad(root - side, root + side, top - side, top + side,
            Color.White * MathF.Pow(1f - time, .84f), new Vector2(time, identity % 11));
    }

    internal static void Impact(Vector2 center, int age, int seed, TalulahImpactKind kind)
    {
        if (kind == TalulahImpactKind.Cinder)
        {
            const int blastDuration = 16;
            if (age >= blastDuration)
                return;

            float blastAge = age / (float)blastDuration;
            Vector2 origin = center - Main.screenPosition;
            Vector2 extent = new(96f);
            Vector2 topLeft = origin - extent;
            Vector2 bottomRight = origin + extent;
            CinderBlasts.Quad(topLeft, new Vector2(bottomRight.X, topLeft.Y),
                new Vector2(topLeft.X, bottomRight.Y), bottomRight,
                Color.White, new Vector2(blastAge, seed % 17));
            return;
        }

        if (age <= 0 || age >= 26)
            return;

        float t = age / 26f;
        float alpha = MathF.Pow(1f - t, 1.6f);
        float growth = MathF.Sqrt(t);
        Vector2 size = kind switch
        {
            TalulahImpactKind.WhiteNight => new(38 + growth * 62f, 34 + growth * 40f),
            TalulahImpactKind.Counter => new(25 + growth * 42f, 74 + growth * 34f),
            _ => new(43 + growth * 64f, 33 + growth * 69f)
        };
        Vector2 p = center - Main.screenPosition;
        if (kind == TalulahImpactKind.Counter)
            p.Y -= size.Y * .46f;
        Vector2 data = new(t, (int)kind + (seed % 17) * .036f);
        Bursts.Quad(p - size, p + new Vector2(size.X, -size.Y), p + new Vector2(-size.X, size.Y), p + size,
            Color.White * alpha, data);
    }

    internal static void Channel(Vector2 point, int age, int direction, bool overload)
    {
        Vector2 center = point - Main.screenPosition - new Vector2(0, 6);
        float width = overload ? 113f : 77f;
        float height = overload ? 23f : 17f;
        var x = new Vector2(width * direction, 0);
        var y = new Vector2(0, height);
        Auras.Quad(center - x - y, center + x - y, center - x + y, center + x + y,
            Color.White * MathHelper.Clamp(age / 18f, 0f, 1f), new Vector2(age / 60f, overload ? 1f : 0f));
    }

    internal static void Sparks(Vector2 point, Vector2 axis, int count, float strength)
    {
        if (Main.dedServ || !Visible(point, 170f))
            return;
        axis = axis.SafeNormalize(-Vector2.UnitY);
        for (int i = 0; i < count; i++)
        {
            Vector2 speed = axis.RotatedBy(Main.rand.NextFloat(-.9f, .9f))
                * Main.rand.NextFloat(1.3f, 5.7f) * strength;
            int dust = Dust.NewDust(point - new Vector2(2), 4, 4, i % 4 == 0 ? DustID.Torch : DustID.OrangeTorch,
                0, 0, 0, default, Main.rand.NextFloat(.75f, 1.30f) * strength);
            Main.dust[dust].velocity = speed;
            Main.dust[dust].noGravity = i % 3 != 0;
        }
    }

}

public sealed class TalulahIdleBladeLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) =>
        drawInfo.shadow == 0f && TalulahSword.IdleBlade(drawInfo.drawPlayer)
        && !drawInfo.drawPlayer.GetModPlayer<TalulahCombatPlayer>().CoronaChanneling;

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        float angle = TalulahSword.IdleAngle(player);
        Vector2 grip = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, angle - MathHelper.PiOver2);
        Vector2 drawPosition = grip - player.position + drawInfo.Position - Main.screenPosition;
        TalulahVisuals.MakeBlade(drawPosition, angle, TalulahSword.IdleReach, player.direction < 0, .26f, drawInfo.colorArmorBody,
            out DrawData body, out DrawData glow);
        drawInfo.DrawDataCache.Add(body);
        drawInfo.DrawDataCache.Add(glow);
    }
}
