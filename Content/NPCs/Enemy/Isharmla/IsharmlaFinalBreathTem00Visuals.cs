using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// TEM00 left-click final discharge, separated from both holdouts' gameplay.
// When Calamity is loaded, use its registered Artemis material and original
// particle sprites directly. Standalone uses only existing Arknights materials.
internal sealed class IsharmlaFinalBreathTem00Visuals : ModSystem
{
    private const int TrailPoints = 64;
    // CTS BaseLaserbeamProjectile derives scale from the declared 1,800,000-update lifetime.
    // Its active discharge never runs long enough to reach the 0.7 cap.
    private static float HalfWidth(int age) =>
        IsharmlaFinalBreathRay.VisualMultiplier * (180f + 30f * Math.Min(.7f, MathF.Sin((age + 1) / 1800000f * MathHelper.Pi) * 4f * .7f));
    private enum Kind { Squishy, Spark, Orb, Square }

    private struct Mote
    {
        public Kind Type;
        public Vector2 Position, Velocity;
        public Color Color;
        public float Scale, Squish, Opacity;
        public int Age, Life;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct BeamVertex : IVertexType
    {
        private static readonly VertexDeclaration Layout = new(
            new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
            new VertexElement(8, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 0));
        public readonly Vector2 Position;
        public readonly Color Color;
        public readonly Vector3 Tex;
        VertexDeclaration IVertexType.VertexDeclaration => Layout;
        public BeamVertex(Vector2 position, Color color, Vector3 tex) =>
            (Position, Color, Tex) = (position, color, tex);
    }

    private static readonly BeamVertex[] BeamVertices = new BeamVertex[TrailPoints * 2];
    private static readonly Color[] Blues = { new(80, 200, 255), new(120, 220, 255), Color.Cyan, new(180, 220, 255), Color.WhiteSmoke };
    private static readonly List<Mote> motes = new(2048);
    private static readonly UnifiedRandom vfxRandom = new(424133);
    private static ulong lastEmitTick = ulong.MaxValue;
    private static int lastIdentity = -1;
    private const string Assets = ShpcEnergyVisuals.Assets;

    public override void OnWorldUnload()
    {
        motes.Clear();
        lastEmitTick = ulong.MaxValue;
        lastIdentity = -1;
    }

    public override void Unload() => motes.Clear();

    private static void Add(Kind kind, Vector2 p, Vector2 v, int life, float scale, Color color, float squish = 1f)
        => motes.Add(new Mote { Type = kind, Position = p, Velocity = v, Life = life, Scale = scale, Color = color, Squish = squish, Opacity = 1f });

    internal static void Emit(Vector2 muzzle, Vector2 head, Vector2 facing, float reach, int identity, int age)
    {
        if (Main.dedServ || IsharmlaVisuals.ClockOverride.HasValue || (Main.GameUpdateCount == lastEmitTick && identity == lastIdentity))
            return;
        lastEmitTick = Main.GameUpdateCount;
        lastIdentity = identity;
        Vector2 axis = facing.SafeNormalize(Vector2.UnitY);
        Vector2 normal = axis.RotatedBy(MathHelper.PiOver2);
        Lighting.AddLight(muzzle, .10f, .28f, .55f);
        EmitBackwash(head, axis, normal, age);

        float width = HalfWidth(age);
        int samples = Math.Clamp((int)(reach / 56f), 3, 24);
        for (int i = 1; i <= samples; i++)
        {
            if (!vfxRandom.NextBool(5)) continue;
            Vector2 p = muzzle + axis * (reach * i / (samples + 1f));
            Vector2 left = p - normal * (width * .5f * vfxRandom.NextFloat(.88f, 1.08f));
            Vector2 right = p + normal * (width * .5f * vfxRandom.NextFloat(.88f, 1.08f));
            Vector2 leftV = axis * vfxRandom.NextFloat(.4f, 1f) + normal * vfxRandom.NextFloat(-.3f, .3f);
            Vector2 rightV = axis * vfxRandom.NextFloat(.4f, 1f) + normal * vfxRandom.NextFloat(-.3f, .3f);
            Color tint = new Color(90, 200, 255) * 1.35f;
            Add(Kind.Square, left, leftV, 24 + vfxRandom.Next(8), 1.6f + vfxRandom.NextFloat(.7f), tint);
            if (vfxRandom.NextBool())
                Add(Kind.Square, right, rightV, 24 + vfxRandom.Next(8), 1.6f + vfxRandom.NextFloat(.7f), tint);
        }
        if (vfxRandom.NextBool(3))
            Add(Kind.Orb, muzzle + axis * (reach * vfxRandom.NextFloat(.08f, .92f)), Vector2.Zero, 5, .95f + vfxRandom.NextFloat(.25f), new Color(170, 235, 255));
        if (vfxRandom.NextBool(4))
            Add(Kind.Orb, muzzle + axis * reach, -axis * vfxRandom.NextFloat(.25f, .6f), 7, 1.15f + vfxRandom.NextFloat(.25f), new Color(120, 210, 255));
    }

    private static Vector2 ConeVelocity(Vector2 axis, float minimum, float maximum)
        => axis.RotatedBy(vfxRandom.NextFloat(-MathHelper.ToRadians(24f), MathHelper.ToRadians(24f))) * vfxRandom.NextFloat(minimum, maximum);

    private static void EmitBackwash(Vector2 head, Vector2 axis, Vector2 normal, int age)
    {
        const int count = 30;
        for (int i = 0; i < count; i++)
        {
            // Stratify over the whole perimeter of the skull. The spray travels aft
            // from each local source, without the two bright wedges at the mouth.
            float angle = (i + vfxRandom.NextFloat(.07f, .93f)) * MathHelper.TwoPi / count + age * .073f;
            Vector2 edge = axis * (MathF.Cos(angle) * 147f) + normal * (MathF.Sin(angle) * 124f);
            Vector2 p = head + edge * vfxRandom.NextFloat(.87f, 1.09f);
            Vector2 aft = (-axis + normal * (.86f * MathF.Sin(angle))).SafeNormalize(-axis);
            Color tint = Blues[vfxRandom.Next(Blues.Length)];
            if (i % 3 == 0)
                Add(Kind.Squishy, p, ConeVelocity(aft, 14, 26), vfxRandom.Next(18, 26),
                    vfxRandom.NextFloat(.28f, .42f), tint, vfxRandom.NextFloat(2.4f, 3.4f));
            else if (i % 3 == 1)
                Add(Kind.Spark, p, ConeVelocity(aft, 18, 34), vfxRandom.Next(14, 22),
                    vfxRandom.NextFloat(.7f, 1.2f), Color.Lerp(tint, Color.White, .35f));
            else
                Add(Kind.Orb, p, ConeVelocity(aft, 10, 18), vfxRandom.Next(8, 14), vfxRandom.NextFloat(.9f, 1.5f), tint);
        }
    }

    public override void PostUpdateEverything()
    {
        int kept = 0;
        for (int i = 0; i < motes.Count; i++)
        {
            Mote p = motes[i];
            if (p.Age >= p.Life) continue;
            float age = p.Age / (float)p.Life;
            if (p.Type == Kind.Squishy)
            {
                p.Velocity *= age >= .34f ? .93f : 1.02f;
                float sine = MathF.Sin(age * MathHelper.Pi);
                p.Opacity = age > .5f ? sine * .2f + .8f : sine;
                p.Scale *= .95f;
            }
            else
            {
                p.Velocity *= .95f;
                p.Scale *= p.Type == Kind.Orb ? .93f : .95f;
            }
            p.Position += p.Velocity;
            p.Age++;
            if (p.Age < p.Life)
                motes[kept++] = p;
        }
        if (kept < motes.Count) motes.RemoveRange(kept, motes.Count - kept);
    }

    private static Texture2D Sprite(string original, Texture2D fallback)
        => ModLoader.HasMod("CalamityMod") && ModContent.RequestIfExists<Texture2D>("CalamityMod/" + original, out var asset) ? asset.Value : fallback;

    public override void PostDrawTiles()
    {
        if (Main.dedServ || motes.Count == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        Texture2D bloom = ModContent.Request<Texture2D>(Assets + "BloomCircle").Value;
        Texture2D squishy = Sprite("Particles/Light", bloom);
        Texture2D spark = Sprite("Projectiles/StarProj", bloom);
        Texture2D orb = Sprite("Particles/GlowOrbParticle", ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/SR25Ascendant/GlowOrbParticle").Value);
        Texture2D square = Sprite("Particles/Square", Terraria.GameContent.TextureAssets.MagicPixel.Value);
        batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            foreach (Mote p in motes)
            {
                Vector2 at = p.Position - Main.screenPosition;
                if (at.X < -96f || at.Y < -96f || at.X > Main.screenWidth + 96f || at.Y > Main.screenHeight + 96f) continue;
                float angle = p.Velocity.ToRotation() + MathHelper.PiOver2;
                float fade = MathF.Pow(Math.Clamp((p.Age - 1) / (float)p.Life, 0f, 1f), 3f);
                switch (p.Type)
                {
                    case Kind.Squishy:
                        float compression = MathHelper.Clamp(p.Velocity.Length() / 10f, 1f, p.Squish);
                        Vector2 shape = new(p.Scale * (1f - compression * .3f), p.Scale * compression);
                        Draw(bloom, shape * (144f / bloom.Height), p.Color * (p.Opacity * .8f));
                        shape *= 72f / squishy.Height;
                        Draw(squishy, shape * 1.1f, p.Color * (p.Opacity * .8f));
                        Draw(squishy, shape, Color.White * (p.Opacity * .9f));
                        break;
                    case Kind.Spark:
                        Draw(spark, new Vector2(.5f, 1.6f) * (p.Scale * 72f / spark.Height), p.Color * (1f - fade));
                        Draw(spark, new Vector2(.225f, 1.6f) * (p.Scale * 72f / spark.Height), p.Color * (1f - fade));
                        break;
                    case Kind.Orb:
                        Draw(orb, new Vector2(p.Scale * 72f / orb.Height), Color.Lerp(p.Color, p.Color * .2f, fade));
                        Draw(orb, new Vector2(p.Scale * 36f / orb.Height), Color.White * Math.Max(0f, 1f - .1f * p.Age));
                        break;
                    default:
                        Draw(square, new Vector2(p.Scale * 4f / square.Height), p.Color * (1f - fade));
                        break;
                }
                void Draw(Texture2D sprite, Vector2 size, Color tint) =>
                    batch.Draw(sprite, at, null, tint, angle, sprite.Size() * .5f, size, SpriteEffects.None, 0f);
            }
        }
        finally { batch.End(); }
    }

    internal static bool DrawArtemis(Vector2 muzzle, Vector2 axis, float reach, int age)
    {
        if (!GameShaders.Misc.TryGetValue("CalamityMod:ArtemisLaser", out MiscShaderData shader))
            return false;
        GraphicsDevice device = Main.instance.GraphicsDevice;
        var oldRaster = device.RasterizerState;
        var tex1 = device.Textures[1]; var tex2 = device.Textures[2];
        var sampler1 = device.SamplerStates[1]; var sampler2 = device.SamplerStates[2];
        int screenWidth = device.Viewport.Width, screenHeight = device.Viewport.Height;
        Vector2 zoom = Main.GameViewMatrix.Zoom;
        Matrix zoomScale = Matrix.CreateScale(zoom.X, zoom.Y, 1f);
        Matrix view = Matrix.CreateLookAt(Vector3.Zero, Vector3.UnitZ, Vector3.Up) *
            Matrix.CreateTranslation(0f, -screenHeight, 0f) * Matrix.CreateRotationZ(MathHelper.Pi);
        if (Main.LocalPlayer.gravDir == -1f)
            view *= Matrix.CreateScale(1f, -1f, 1f) * Matrix.CreateTranslation(0f, screenHeight, 0f);
        Matrix matrix = view * zoomScale *
            Matrix.CreateOrthographicOffCenter(0f, screenWidth * zoom.X, 0f, screenHeight * zoom.Y, 0f, 1f) * zoomScale;
        float width = HalfWidth(age);
        Vector2 normal = axis.RotatedBy(MathHelper.PiOver2);
        for (int i = 0; i < TrailPoints; i++)
        {
            float t = i / (float)(TrailPoints - 1);
            Vector2 p = muzzle - Main.screenPosition + axis * (reach * t);
            float wave = MathF.Sin(Main.GlobalTimeWrappedHourly * -3.2f + t * 23f) * .5f + .5f;
            Color color = Color.Lerp(new Color(170, 235, 255), new Color(70, 160, 255), wave * .75f);
            BeamVertices[i * 2] = new BeamVertex(p - normal * width, color, new Vector3(t, .5f - width * .5f, width));
            BeamVertices[i * 2 + 1] = new BeamVertex(p + normal * width, color, new Vector3(t, .5f + width * .5f, width));
        }
        try
        {
            device.RasterizerState = RasterizerState.CullNone;
            shader.Shader.Parameters["uWorldViewProjection"].SetValue(matrix);
            shader.UseColor(new Color(90, 200, 255)).UseImage1("Images/Extra_191").UseImage2("Images/Misc/Perlin").Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleStrip, BeamVertices, 0, BeamVertices.Length - 2);
        }
        finally
        {
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            device.RasterizerState = oldRaster;
            device.Textures[1] = tex1; device.Textures[2] = tex2;
            device.SamplerStates[1] = sampler1; device.SamplerStates[2] = sampler2;
        }
        return true;
    }
}
