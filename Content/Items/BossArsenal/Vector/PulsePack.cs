using System;
using ArknightsMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.BossArsenal.Vector.VectorEffects;

namespace ArknightsMod.Content.Items.BossArsenal.Vector;

public sealed class PulsePack : VectorWeapon
{
    public override void SetDefaults()
    {
        Configure<SeismicPulse>(DamageClass.Magic, 92, 63, 1);
        Item.mana = 19;
        Item.UseSound = SoundID.Item15 with { Pitch = -.7f, Volume = .58f };
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        for (int i = 0; i < 7; i++)
            Projectile.NewProjectile(source, player.MountedCenter, Vector2.Zero, type, damage, knockback,
                player.whoAmI, i, -17 - i * 4);
        return false;
    }
}

// Each front carries its own once-per-NPC hit. Sampling the previous radius
// prevents a fast expanding front from skipping a small target between ticks.
public sealed class SeismicPulse : VectorAttack
{
    private int Layer => (int)Projectile.ai[0];
    private ref float Age => ref Projectile.ai[1];
    private const int Life = 36;
    private float Radius(float time) => (428 + Layer * 39) *
        (1 - MathF.Pow(1 - Math.Clamp(time / Life, 0, 1), 2.35f));
    public override void SetDefaults() => Prepare(DamageClass.Magic, 4, 100);
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age is >= 0 and <= Life ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle box)
    {
        Vector2 d = box.Center.ToVector2() - Projectile.Center;
        Vector2 far = new Vector2(MathF.Abs(d.X), MathF.Abs(d.Y)) + box.Size() * .5f;
        return far.Length() >= Radius(Age - 1) - 14 && Touches(box, Projectile.Center, Radius(Age) + 14);
    }
    public override void AI()
    {
        if (++Age > Life) { Projectile.Kill(); return; }
        if (Age <= 0)
        {
            if (!Owner.active || Owner.dead || (Age < -4 * Layer && Owner.HeldItem.type != ModContent.ItemType<PulsePack>()))
            { Projectile.Kill(); return; }
            Projectile.Center = Owner.MountedCenter - Vector2.UnitX * Owner.direction * 10;
        }
        if (Main.dedServ) return;
        if (Age == 0 && Layer is 0 or 3 or 6)
        {
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = Layer == 0 ? .72f : .35f, Pitch = -.82f + Layer * .055f }, Projectile.Center);
            if (Layer == 0)
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, new Vector2(.22f,1), 4.6f, 6, 18, 900, "PlatePulse"));
            OperatorStroke.Flash(Projectile.Center, Amber, 38);
        }
        if (Age is >= 0 and <= 4) Lighting.AddLight(Projectile.Center, .85f, .72f, .45f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 c = Projectile.Center;
        if (Age < 0)
        {
            if (Layer != 0) return false;
            for (int i = 0; i < 12; i++)
            {
                Vector2 dir = (i * MathHelper.Pi / 6 + Age * .027f).ToRotationVector2();
                float r = 13 - Age * 4;
                OperatorStroke.Line(c + dir * r, c + dir * (r + 11), Ice, 2, 1 + Age / 20);
            }
            OperatorStroke.Ring(c, 15 - Age * 1.7f, Amber, .85f);
            return false;
        }
        float radius = Radius(Age);
        float k = MathF.Pow(1 - Age / Life, .72f);
        Color tone = Color.Lerp(new Color(255,184,71), new Color(255,251,213), Math.Min(1, Age / 14));
        // Broad pressure band, a hairline reflective edge and alternating broken crests.
        Vector2 prev = Vector2.UnitX;
        int segments = Math.Clamp((int)(radius / 6), 36, 100);
        for (int j = 1; j <= segments; j++)
        {
            Vector2 d = (j * MathHelper.TwoPi / segments).ToRotationVector2();
            Vector2 a = c + prev * radius, b = c + d * radius;
            OperatorStroke.Line(a, b, tone, 19 * k, .22f * k);
            OperatorStroke.Line(a, b, tone, (Layer % 3 == 0 ? 4.5f : 2.2f) * k, k * .9f);
            if ((j + Layer) % 5 < 3)
                OperatorStroke.Line(a - prev * 9, b - d * 9, White, 1.7f, .5f * k);
            prev = d;
        }
        return false;
    }
}
