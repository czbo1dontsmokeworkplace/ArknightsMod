using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

// Shape masks are created once on the render thread. Opaque silhouettes sit on top of
// the shared shader pass so crystal faces and weapon heads stay readable in daylight.
[Autoload(Side = ModSide.Client)]
internal sealed class OperatorArt : ModSystem
{
    private static Texture2D disk, wedge;
    internal static readonly Color Snow = new(250, 255, 248), Charcoal = new(16, 18, 25);
    internal const float Tau = MathHelper.TwoPi, Pi = MathF.PI;
    internal static float Sat(float x) => Math.Clamp(x, 0, 1);
    internal static Vector2 Perp(Vector2 v) => new(-v.Y, v.X);
    internal static Vector2 Polar(float a, float r = 1) => a.ToRotationVector2() * r;
    internal static Vector2 Oval(float angle, float radius, float tilt, float rotation)
        => new Vector2(MathF.Cos(angle), MathF.Sin(angle) * tilt).RotatedBy(rotation) * radius;

    private static Texture2D Mask(bool tip)
    {
        const int w = 96;
        var data = new Color[w*w];
        for (int y = 0; y < w; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + .5f) / w, v = MathF.Abs(2 * (y + .5f) / w - 1);
            float edge = tip ? 1 - u - v : 1 - MathF.Sqrt((2*u-1)*(2*u-1) + v*v);
            data[x + y*w] = Color.White * Sat(edge * 43);
        }
        var texture = new Texture2D(Main.instance.GraphicsDevice, w, w);
        texture.SetData(data);
        return texture;
    }
    public override void Unload()
    {
        var a = disk; var b = wedge;
        disk = wedge = null;
        Main.QueueMainThreadAction(() => { a?.Dispose(); b?.Dispose(); });
    }
    internal static void Dot(Vector2 at, Vector2 size, Color color, float alpha = 1, float angle = 0)
    {
        if (alpha < .01f || size.X <= 0 || size.Y <= 0) return;
        disk ??= Mask(false);
        Main.EntitySpriteDraw(disk, at - Main.screenPosition, null, color * Sat(alpha),
            angle, disk.Size() * .5f, size / disk.Size(), SpriteEffects.None);
    }
    internal static void Edge(Vector2 a, Vector2 b, float width, Color color, float alpha = 1)
    {
        if (alpha < .01f || width <= 0) return;
        Vector2 v = b - a;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, a - Main.screenPosition, new Rectangle(0,0,1,1),
            color * Sat(alpha), v.ToRotation(), new Vector2(0,.5f), new Vector2(v.Length()+.55f,width), SpriteEffects.None, 0);
    }
    internal static void Spike(Vector2 from, Vector2 tip, float width, Color color, float alpha = 1)
    {
        if (alpha < .01f || width <= 0) return;
        Vector2 v = tip - from;
        wedge ??= Mask(true);
        Main.EntitySpriteDraw(wedge, from - Main.screenPosition, null, color * Sat(alpha),
            v.ToRotation(), new Vector2(0,48), new Vector2(v.Length(),width)/96f, SpriteEffects.None);
    }

    internal static void ItemIcon<T>(Vector2 at, float width, float angle, float alpha, Vector2 pivot,
        Color? tint = null) where T : ModItem
    {
        int id = ModContent.ItemType<T>();
        Main.instance.LoadItem(id);
        var tex = TextureAssets.Item[id].Value;
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, null, (tint ?? Color.White) * Sat(alpha),
            angle, tex.Size()*pivot, width / tex.Width, SpriteEffects.None);
    }

    internal static void Orbit(Vector2 at, float radius, float tilt, float rotation, float angle, float span,
        Color tint, float width, float alpha)
    {
        if (alpha < .005f || radius <= 0) return;
        int n = Math.Clamp((int)(MathF.Abs(span) * 9), 6, 62);
        Span<Vector2> p = stackalloc Vector2[n+1];
        for (int i=0; i<=n; i++) p[i] = at + Oval(angle + span*i/n, radius, tilt, rotation);
        Silk(p, width, tint, alpha, angle*.21f);
    }
    internal static void Flecks(Vector2 center, float age, float range, int seed, Color tint, int count, float stretch = 1)
    {
        if (age <= 0 || age >= 1) return;
        float f = 1 - age, expansion = 1 - f*f*f;
        for (int i=0; i<count; i++)
        {
            float a = OperatorAttack.Rand(seed + i * 239) * Tau;
            Vector2 vector = Polar(a, range * (.24f + .74f * OperatorAttack.Rand(seed + i*831)));
            vector.Y *= stretch;
            Vector2 p = center + vector * expansion + Vector2.UnitY * (age * age * 24);
            Streak(p-vector*(.18f*f+.024f), p, i%3==1 ? Snow : tint, (i%3+1)*1.6f, f);
        }
    }
    internal static void CutTrail(OperatorSwing swing, float scale, float width, Color tint, float alpha, float lag = 0)
    {
        float now = swing.DrawFrame - lag;
        if (now <= 0) return;
        Span<Vector2> points = stackalloc Vector2[23];
        for (int i=0; i<points.Length; i++)
            points[i] = swing.Hand + swing.Tip(Math.Max(0, now - i/22f * swing.Frames * .35f))*scale;
        Silk(points,width*(1+.11f*swing.Signed(8)),tint,alpha,swing.Sample(9));
    }
}
