using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

internal static class CrazelyseonNadirEffects
{
    internal static readonly Color Green = Color.LightGreen, Deep = new(48, 120, 60), Pale = new(200, 255, 210);
    internal static void DustGreen(Vector2 p, Vector2 v, float size)
    {
        if (Main.dedServ) return;
        int type = ModContent.TryFind<ModDust>("CalamityMod/VoidDustInverted", out var d) ? d.Type : DustID.GreenTorch;
        var dust = Dust.NewDustPerfect(p, type, v, 0, Green, size);
        dust.noGravity = true;
    }
    internal static void SwingMotes(Vector2 p, Vector2 blade, float t)
    {
        float speed = MathF.Pow(1f - t, 1.55f);
        if (Main.rand.NextFloat() > .13f + speed * .28f) return;
        Vector2 tip = p + blade * 58f;
        Vector2 edge = tip + Main.rand.NextVector2Circular(36f, 36f);
        DustGreen(edge, (tip - edge).SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(1.5f, 4.5f), Main.rand.NextFloat(.64f, 1.2f));
    }
    internal static void Flash(Vector2 p, int stage, float size, bool inward)
    {
        if (Main.dedServ) return;
        int count = 6 + stage * 4;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Main.rand.NextVector2Unit();
            Vector2 at = inward ? p + v * Main.rand.NextFloat(20f, 106f) * size : p;
            DustGreen(at, v * (inward ? -1f : 1f) * Main.rand.NextFloat(3f, 6f + stage * 2f), Main.rand.NextFloat(.75f, 1.35f));
        }
    }
    internal static void Pull(Vector2 p, float range, float speed)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.friendly || n.dontTakeDamage || n.immortal) continue;
            Vector2 d = p - n.Center;
            float l = d.Length();
            if (l >= range || l < 8f) continue;
            n.velocity += d / l * (speed * (1f - l / range) * (n.boss || n.knockBackResist <= 0f ? .12f : 1f));
            if (Main.netMode == NetmodeID.Server && Main.GameUpdateCount % 15 == 0) n.netUpdate = true;
        }
    }
    internal static void Draw(string texture, string optional, Vector2 at, float rotation, Vector2 widthHeight, Color color)
    {
        var tex = CrazelyseonGnawingRRVisualSystem.Tex(texture, optional);
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, null, color, rotation, tex.Size() * .5f,
            widthHeight / tex.Size(), SpriteEffects.None);
    }
    private static void DrawSmear(string texture, string optional, Vector2 at, float rotation, Vector2 axes, Color color)
    {
        var tex = CrazelyseonGnawingRRVisualSystem.Tex(texture, optional);
        Main.EntitySpriteDraw(tex, at - Main.screenPosition, null, color, rotation, tex.Size() * .5f,
            axes / Math.Max(tex.Width, tex.Height), SpriteEffects.None);
    }
    internal static void Ribbon(Vector2 from, Vector2 to, float width, Color color)
    {
        Vector2 d = to - from;
        if (d.LengthSquared() <= 1f) return;
        Draw("NadirPetal", "ExtraTextures/Trails/SylvestaffStreak", (from + to) * .5f, d.ToRotation(),
            new Vector2(d.Length() + width * .6f, width), color);
    }
    internal static void DrawSwing(Projectile p, Vector2 pivot, Vector2 blade, int stage, float t, bool attacking, float coil, Color light)
    {
        float reach = (stage == 2 ? 102f : 122f) * p.scale;
        if (attacking)
        {
            float strength = .32f + MathF.Pow(1f - t, 1.55f) * .47f;
            float rot = blade.ToRotation() + MathHelper.PiOver2;
            DrawSmear("Twirl1", "Particles/CircularSmearSmokey", pivot, -rot * .35f, new Vector2(2.16f, 1.8f) * reach, (Deep * (.20f * strength)) with { A = 0 });
            DrawSmear("Twirl1", "Particles/CircularSmearSmokey", pivot, rot * .7f, new Vector2(2f) * reach, (Deep * (.09f * strength)) with { A = 0 });
            DrawSmear("NadirArc", "Particles/SemiCircularSmearSwipe", pivot, rot, new Vector2(2.12f, stage == 2 ? 1.52f : 2.12f) * reach, (Green * (.19f * strength)) with { A = 0 });
            DrawSmear("NadirArc", "Particles/SemiCircularSmearSwipe", pivot, rot + MathHelper.Pi, new Vector2(1.99f, 2.12f) * reach, (Deep * (.14f * strength)) with { A = 0 });
        }
        // The inventory spear points up-right. Match its 112px diagonal to the
        // strike segment and use the same shaft and pivot throughout the combo.
        var spear = CrazelyseonGnawingRRVisualSystem.Artwork(nameof(CrazelyseonCeaselessGnawing));
        float spearScale = p.scale * 1.24f;
        Vector2 origin = spear.Size() * .5f;
        for (int i = p.oldPos.Length - 1; i > 0; i--)
        {
            if (p.oldPos[i] == Vector2.Zero) continue;
            float f = MathF.Pow(1f - i / (float)p.oldPos.Length, 2f);
            Vector2 at = p.oldPos[i] + p.Size * .5f;
            float rotation = p.oldRot[i];
            Vector2 tip = (rotation - MathHelper.PiOver4).ToRotationVector2() * (92f * p.scale);
            if (attacking && p.oldPos[i-1] != Vector2.Zero)
            {
                Vector2 next = p.oldPos[i-1] + p.Size * .5f +
                    (p.oldRot[i-1] - MathHelper.PiOver4).ToRotationVector2() * (92f * p.scale);
                float w = MathHelper.Lerp(3f, stage == 2 ? 31f : 21f, f) * p.scale;
                Ribbon(at + tip, next, w, Color.Black * (.88f * f));
                Ribbon(at + tip, next, w * .58f, (Color.Lerp(Deep, Green, 1f - f) * (.66f * f)) with { A = 0 });
            }
            Main.EntitySpriteDraw(spear, at - Main.screenPosition, null, Color.Black * (f * .18f), rotation, origin, spearScale * 1.04f, SpriteEffects.None);
        }
        Main.EntitySpriteDraw(spear, p.Center - Main.screenPosition, null, Color.Black * .5f, p.rotation, origin, spearScale * coil * 1.08f, SpriteEffects.None);
        Main.EntitySpriteDraw(spear, p.Center - Main.screenPosition, null, light, p.rotation, origin, spearScale * coil, SpriteEffects.None);
    }
}
public sealed class CrazelyseonNadirImpact : ModProjectile
{
    private int Stage => Math.Clamp((int)Projectile.ai[0], 0, 2);
    private float Radius => CrazelyseonNadirRules.ImpactRadius(Stage);
    public override string Texture => "Terraria/Images/MagicPixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 32;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 16;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 10;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Projectile.timeLeft >= 13 ? null : false;
    public override bool? Colliding(Rectangle a, Rectangle b) => Vector2.DistanceSquared(b.ClosestPointInRect(Projectile.Center), Projectile.Center) <= Radius * Radius;
    public override void OnSpawn(IEntitySource source)
    {
        if (Main.dedServ) return;
        CrazelyseonNadirEffects.Flash(Projectile.Center, Stage, Radius / 100f, false);
        CrazelyseonNadirEffects.Flash(Projectile.Center, Stage, Radius / 100f, true);
        bool lance = Projectile.ai[1] >= 16f;
        if (lance)
        {
            float angle = Projectile.ai[1] - 20f;
            for (int i = 0; i < 9; i++)
            {
                Vector2 d = (angle + MathHelper.Lerp(-.88f, .88f, i / 8f)).ToRotationVector2();
                CrazelyseonNadirEffects.DustGreen(Projectile.Center + d * 12f, d * (7f + 4f * MathF.Sin(i / 8f * MathHelper.Pi)), 1.2f);
            }
        }
        SoundEngine.PlaySound((Stage == 2 ? SoundID.Item62 : SoundID.Item103) with { Volume = Stage == 2 ? .80f : .55f, Pitch = Stage == 2 ? -.15f : .15f + Stage * .06f }, Projectile.Center);
    }
    public override void AI()
    {
        if (Projectile.timeLeft >= 10 && CrazelyseonNadirRules.PullScale(Stage) > 0)
            CrazelyseonNadirEffects.Pull(Projectile.Center, CrazelyseonNadirRules.PullRange(Stage), CrazelyseonNadirRules.PullScale(Stage));
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damage) => CrazelyseonNadirErosion.Apply(target, 1, 90);
    public override bool PreDraw(ref Color light)
    {
        float t = 1f - Projectile.timeLeft / 16f;
        Vector2 p = Projectile.Center;
        float size = Radius * MathHelper.Lerp(.45f, 1.75f, 1f - MathF.Pow(1f - t, 2.7f));
        CrazelyseonNadirEffects.Draw("NadirBloom", "Particles/SmallBloom", p, t, new Vector2(size * .82f), Color.Black * ((1f - t) * .92f));
        CrazelyseonNadirEffects.Draw("Twirl3", null, p, .47f + t, new Vector2(size), (CrazelyseonNadirEffects.Green * ((1f - t) * .53f)) with { A = 0 });
        CrazelyseonNadirEffects.Draw("Ring", "Particles/BloomRing", p, -t, new Vector2(size * 1.1f), (CrazelyseonNadirEffects.Pale * ((1f - t) * .47f)) with { A = 0 });
        return false;
    }
}
public sealed class CrazelyseonNadirWell : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    private int Age => CrazelyseonNadirRules.WellTime - Projectile.timeLeft;
    private float Size => MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(0f, 12f, Age, true)) *
        (1f - MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(80f, 96f, Age, true))) * (1f + .05f * MathF.Sin(Age * .4f));
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 250;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 96;
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.timeLeft = CrazelyseonNadirRules.WellTime;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 12;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age >= 12 ? null : false;
    public override bool? Colliding(Rectangle a, Rectangle b)
    {
        float r = 70f * MathHelper.Clamp(Size, .30f, 1.20f);
        return Vector2.DistanceSquared(b.ClosestPointInRect(Projectile.Center), Projectile.Center) <= r * r;
    }
    public override void OnSpawn(IEntitySource source)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(SoundID.Item62 with { Volume = .55f, Pitch = -.4f }, Projectile.Center);
        CrazelyseonNadirEffects.Flash(Projectile.Center, 0, .7f, false);
    }
    public override void AI()
    {
        Projectile.rotation += .16f + .12f * Utils.GetLerpValue(66f, 96f, Age, true);
        CrazelyseonNadirEffects.Pull(Projectile.Center, 360f * MathHelper.Clamp(Size, .4f, 1.2f), 1.5f);
        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, .10f * Size, .34f * Size, .18f * Size);
            if (Size > .2f)
                for (int i = 0; i < 2; i++)
                {
                    Vector2 d = Main.rand.NextVector2Unit();
                    CrazelyseonNadirEffects.DustGreen(Projectile.Center + d * Main.rand.NextFloat(65f, 155f) * Size, -d * Main.rand.NextFloat(3f, 7f), Main.rand.NextFloat(.67f, 1.10f));
                }
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damage) => CrazelyseonNadirErosion.Apply(target, 1, 120);
    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner != Main.myPlayer || timeLeft > 1) return;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<CrazelyseonNadirImpact>(),
            Math.Max(1, (int)(Projectile.ai[0] * .9f)), Projectile.knockBack, Projectile.owner, 2f);
    }
    public override bool PreDraw(ref Color light)
    {
        float s = Size;
        if (s <= .01f) return false;
        Vector2 p = Projectile.Center;
        for (int i = 0; i < 2; i++)
            CrazelyseonNadirEffects.Draw("NadirBloom", "Particles/BloomCircle", p, Projectile.rotation * (i == 0 ? 1f : -1f),
                new Vector2((107f + i * 41f) * s), (CrazelyseonNadirEffects.Green * (.57f - i * .17f)) with { A = 0 });
        for (int i = 0; i < 9; i++)
        {
            float a = MathHelper.TwoPi * i / 9f + Projectile.rotation;
            CrazelyseonNadirEffects.Draw("NadirPetal", "Particles/WaterFlavored", p + a.ToRotationVector2() * (32f * s),
                a - MathHelper.PiOver2, new Vector2(19f, 58f) * s, Color.Black * .9f);
        }
        CrazelyseonNadirEffects.Draw("NadirBloom", "Particles/SmallBloom", p, Projectile.rotation, new Vector2(39f * s), Color.Black);
        CrazelyseonNadirEffects.Draw("NadirBloom", "Particles/BloomCircle", p, 0, new Vector2(15f * s), CrazelyseonNadirEffects.Pale with { A = 0 });
        return false;
    }
}
