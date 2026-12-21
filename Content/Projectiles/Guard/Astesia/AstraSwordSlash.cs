using ArknightsMod.Content.Items.Weapons.Guard.Astesia;
using ArknightsMod.Content.Projectiles.Guard.ArtsFighter;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Guard.Astesia;

public class AstraSwordSlash : ArtsFighterSlash
{
    internal static readonly Color Sky = new(255, 216, 69);
    protected override int WeaponType => ModContent.ItemType<AstraSword>();
    protected override Color SlashColor => Sky;
    protected override bool StarDetails => true;
    public override bool PreDraw(ref Color lightColor)
    {
        bool strong = Projectile.ai[1] > 1.1f;
        float t = 1 - Projectile.timeLeft / 25f;
        Vector2 root = Main.player[Projectile.owner].MountedCenter;
        float angle = Projectile.velocity.ToRotation();
        float radius = (strong ? 122f : 74f) + (strong ? 56f : 26f) * t;
        ArtsPulse.Arc(root, angle, radius, strong ? 2.35f : 1.45f, strong ? 26 : 13,
            new Color(219, 140, 12), Sky, 1 - t);
        if (strong)
        {
            Vector2 tip = root + angle.ToRotationVector2() * (radius * .66f);
            Vector2 cut = (angle - .83f).ToRotationVector2() * (60f + 42f * t);
            OperatorStroke.Prism(tip - cut, tip + cut, Color.LightGoldenrodYellow, 9f, 1 - t);
        }
        return false;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {

        if (Projectile.numHits < 4)
            AstraImpactSparkles.Burst(target.Hitbox.ClosestPointInRect(Projectile.Center),
                Projectile.velocity.SafeNormalize(Vector2.UnitX), Sky,
                MathHelper.Clamp(System.Math.Max(target.width, target.height) * .5f, 12f, 48f));
    }
}

public class AstraSwordHoldout : ArtsFighterHoldout
{
    public override string Texture => "ArknightsMod/Content/Items/Weapons/Guard/Astesia/AstraSword";
    protected override int WeaponType => ModContent.ItemType<AstraSword>();
    protected override int SlashType => ModContent.ProjectileType<AstraSwordSlash>();
    protected override Color BladeColor => AstraSwordSlash.Sky;
    protected override bool PhysicalSword => true;
}
