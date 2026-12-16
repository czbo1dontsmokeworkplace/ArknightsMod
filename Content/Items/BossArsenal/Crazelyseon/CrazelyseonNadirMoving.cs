using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public abstract class CrazelyseonNadirMoving : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";
    protected void Setup(int size, int life, int extra, int penetrate, int cooldown)
    {
        Projectile.width = Projectile.height = size;
        Projectile.timeLeft = life;
        Projectile.extraUpdates = extra;
        Projectile.penetrate = penetrate;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = cooldown;
    }
    protected void Trail(int length)
    {
        ProjectileID.Sets.TrailCacheLength[Type] = length;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 260;
    }
    protected bool DrawTrail(float width, float lengthFade)
    {
        for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
        {
            if (Projectile.oldPos[i] == Vector2.Zero || Projectile.oldPos[i - 1] == Vector2.Zero) continue;
            float f = 1f - i / (float)Projectile.oldPos.Length;
            Vector2 a = Projectile.oldPos[i] + Projectile.Size * .5f, b = Projectile.oldPos[i-1] + Projectile.Size * .5f;
            float w = MathHelper.Lerp(2f, width, f);
            CrazelyseonNadirEffects.Ribbon(a, b, w, Color.Black * (f * .91f * lengthFade));
            CrazelyseonNadirEffects.Ribbon(a, b, w * .57f,
                (Color.Lerp(CrazelyseonNadirEffects.Deep, CrazelyseonNadirEffects.Pale, f) * (f * .66f * lengthFade)) with { A = 0 });
        }
        CrazelyseonNadirEffects.Draw("NadirBloom", "Particles/BloomCircle", Projectile.Center, Projectile.rotation,
            new Vector2(width, width * .66f), (CrazelyseonNadirEffects.Green * (.70f * lengthFade)) with { A = 0 });
        return false;
    }
}

public sealed class CrazelyseonNadirLance : CrazelyseonNadirMoving
{
    private int visualTick;
    public override void SetStaticDefaults() => Trail(58);
    public override void SetDefaults() => Setup(40, 600, 12, -1, 12);
    public override void ModifyDamageHitbox(ref Rectangle box)
    {
        Vector2 end = Projectile.Center, start = end - Projectile.velocity.SafeNormalize(Vector2.UnitX) * 96f;
        Vector2 a = Vector2.Min(start, end) - new Vector2(20f), b = Vector2.Max(start, end) + new Vector2(20f);
        box = new Rectangle((int)a.X, (int)a.Y, (int)(b.X - a.X), (int)(b.Y - a.Y));
    }
    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Main.dedServ || Projectile.numUpdates != -1) return;
        Vector2 forward = Projectile.velocity.SafeNormalize(Vector2.UnitX), side = forward.RotatedBy(MathHelper.PiOver2);
        for (int i = 0; i < 9; i += 2)
        {
            Vector2 at = Projectile.Center - Projectile.velocity * (9 - i);
            float offset = MathF.Sin((visualTick + i / 9f) * .7f + Projectile.identity) * 17f;
            CrazelyseonNadirEffects.DustGreen(at + side * offset, -forward * .4f, 1.2f);
            var d = Dust.NewDustPerfect(at - side * offset, DustID.DarkCelestial, -forward * .4f, 100, Color.Black, 1.3f);
            d.noGravity = true;
        }
        visualTick++;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damage)
    {
        CrazelyseonNadirErosion.Apply(target, 2, 180);
        if (Projectile.owner == Main.myPlayer)
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero,
                ModContent.ProjectileType<CrazelyseonNadirImpact>(), Math.Max(1, Projectile.damage / 2), Projectile.knockBack,
                Projectile.owner, 1f, 20f + Projectile.velocity.ToRotation());
    }
    public override bool PreDraw(ref Color light) => DrawTrail(41f, Utils.GetLerpValue(0f, 10f, Projectile.timeLeft, true));
}

public sealed class CrazelyseonNadirBolt : CrazelyseonNadirMoving
{
    private int time;
    public override void SetStaticDefaults() => Trail(38);
    public override void SetDefaults() => Setup(18, 90, 1, 1, 8);
    public override void AI()
    {
        time++;
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (time < 4) Projectile.velocity *= .98f;
        else if (Projectile.velocity.Length() < 22f) Projectile.velocity *= 1.055f;
        if (time > 3)
        {
            float u = MathF.Pow(MathHelper.Clamp((time - 3f) / 16f, 0f, 1f), 1.45f);
            float range = MathHelper.Lerp(560f, 820f, u), best = float.MaxValue;
            NPC target = null;
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!n.CanBeChasedBy(Projectile)) continue;
                float distance = Vector2.Distance(n.Center, Projectile.Center);
                float score = distance * (1f - .045f * CrazelyseonNadirErosion.Read(n));
                if (distance < range && score < best) { target = n; best = score; }
            }
            if (target != null)
            {
                Vector2 delta = target.Center - Projectile.Center;
                float dir = Projectile.velocity.ToRotation();
                float cap = MathHelper.Lerp(.095f, .28f, u) * (delta.LengthSquared() < 180 * 180 ? 1.35f : 1f);
                Projectile.velocity = (dir + MathHelper.Clamp(MathHelper.WrapAngle(delta.ToRotation() - dir), -cap, cap)).ToRotationVector2() * Projectile.velocity.Length();
            }
        }
        if (Projectile.numUpdates == -1 && !Main.dedServ && Main.rand.NextBool(2))
            CrazelyseonNadirEffects.DustGreen(Projectile.Center, -Projectile.velocity * .13f, .86f);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damage) => CrazelyseonNadirErosion.Apply(target, 1, 90);
    public override bool PreDraw(ref Color light)
    {
        float fade = Utils.GetLerpValue(0f, 14f, Projectile.timeLeft, true);
        Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        DrawTrail(25f, fade);
        CrazelyseonNadirEffects.Ribbon(Projectile.Center - direction * 19f, Projectile.Center + direction * 8f,
            13f, new Color(8, 3, 16) * fade);
        CrazelyseonNadirEffects.Ribbon(Projectile.Center - direction * 21f, Projectile.Center + direction * 5f,
            7f, new Color(105, 47, 157, 0) * (.42f * fade));
        CrazelyseonNadirEffects.Ribbon(Projectile.Center - direction * 16f, Projectile.Center + direction * 8f,
            5f, Color.Black * fade);
        return false;
    }
}

public sealed class CrazelyseonNadirEssence : CrazelyseonNadirMoving
{
    private int ticks, cooldown;
    private bool fading;
    public override string Texture => CrazelyseonLootWeapon.AssetRoot + "GnawingRRNadirEssence";
    public override void SetStaticDefaults() { Trail(6); Main.projFrames[Type] = 4; }
    public override void SetDefaults() { Setup(24, 340, 1, 2, 6); Projectile.alpha = 80; }
    public override bool? CanDamage() => ticks >= 18 ? null : false;
    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
        if (++Projectile.frameCounter > 12) { Projectile.frame = (Projectile.frame + 1) % 4; Projectile.frameCounter = 0; }
        if (++ticks >= 26)
        {
            NPC n = CrazelyseonLootFx.Target(Projectile.Center, 520f);
            if (n != null)
            {
                Vector2 d = n.Center - Projectile.Center;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, d.SafeNormalize(Vector2.Zero) * 13f, .09f);
                if (cooldown <= 0 && Projectile.owner == Main.myPlayer && d.LengthSquared() <= 150f * 150f)
                {
                    Tentacle(d.SafeNormalize(Vector2.UnitX) * 6f);
                    cooldown = 22;
                }
            }
        }
        cooldown--;
        if (fading) Projectile.alpha = Math.Min(255, Projectile.alpha + 12);
        if (!Main.dedServ && Main.rand.NextBool(2)) CrazelyseonNadirEffects.DustGreen(Projectile.Center, Projectile.velocity * .30f, .9f);
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damage)
    {
        CrazelyseonNadirErosion.Apply(target, 1, 90);
        Projectile.velocity *= .55f;
        fading = true;
    }
    public override void OnKill(int timeLeft)
    {
        CrazelyseonNadirEffects.Flash(Projectile.Center, 1, .35f, false);
        if (Projectile.owner != Main.myPlayer) return;
        for (int i = 0; i < 2; i++) Tentacle(Main.rand.NextVector2Unit() * 5.65f);
    }
    private void Tentacle(Vector2 v)
    {
        int type = ModContent.TryFind<ModProjectile>("CalamityMod/VoidTentacle", out var native) ? native.Type : ModContent.ProjectileType<CrazelyseonNadirTentacle>();
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, v, type, Math.Max(1, (int)(Projectile.damage * 1.10f)),
            Projectile.knockBack, Projectile.owner, Main.rand.NextFloat(.01f, .08f) * (Main.rand.NextBool() ? 1f : -1f),
            Main.rand.NextFloat(.01f, .08f) * (Main.rand.NextBool() ? 1f : -1f));
    }
    public override bool PreDraw(ref Color light)
    {
        var tex = CrazelyseonGnawingRRVisualSystem.Tex("NadirEssence");
        Rectangle frame = tex.Frame(1, 4, 0, Projectile.frame);
        for (int i = Projectile.oldPos.Length - 1; i >= 0; i--)
        {
            var at = i == 0 ? Projectile.Center : Projectile.oldPos[i] + Projectile.Size * .5f;
            if (i != 0 && Projectile.oldPos[i] == Vector2.Zero) continue;
            Main.EntitySpriteDraw(tex, at - Main.screenPosition, frame,
                Projectile.GetAlpha(light) * (1f - i / (float)Projectile.oldPos.Length), Projectile.rotation, frame.Size() * .5f, 1f, SpriteEffects.None);
        }
        return false;
    }
}

public sealed class CrazelyseonNadirTentacle : CrazelyseonNadirMoving
{
    public override void SetStaticDefaults() => Trail(10);
    public override void SetDefaults() { Setup(20, 90, 2, -1, 12); Projectile.tileCollide = true; }
    public override void AI()
    {
        float a = Projectile.localAI[0];
        Projectile.localAI[0] += a < .10f ? .01f : .025f;
        if (a >= .95f) { Projectile.Kill(); return; }
        Projectile.scale = 1f - a;
        Vector2 center = Projectile.Center;
        Projectile.width = Projectile.height = Math.Max(1, (int)(20f * Projectile.scale));
        Projectile.Center = center;
        Projectile.velocity += new Vector2(Projectile.ai[0], Projectile.ai[1]) * 1.5f;
        if (Projectile.velocity.LengthSquared() > 256f) Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 16f;
        Projectile.ai[0] *= 1.05f; Projectile.ai[1] *= 1.05f;
        if (!Main.dedServ) CrazelyseonNadirEffects.DustGreen(Projectile.Center, -Projectile.velocity * (.3f + a), 1.1f + Projectile.scale * .75f);
    }
    public override bool PreDraw(ref Color light) => DrawTrail(16f * Projectile.scale, Projectile.scale);
}
