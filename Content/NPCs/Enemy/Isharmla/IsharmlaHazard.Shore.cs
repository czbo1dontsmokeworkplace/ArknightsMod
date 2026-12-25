using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    private bool ShoreShot => Kind is TideShot.Plunge or TideShot.DelugeIce or TideShot.DelugeFoam or TideShot.HealingSpray;

    private void UpdateShoreShot(Isharmla boss)
    {
        int t = Age - Delay;
        if (t >= Duration) { Projectile.Kill(); return; }
        if (t < 0) return;
        if (Kind == TideShot.Plunge)
        {
            // Reach the marked point in 60 ticks and carry the same heading
            // through it. No dependence on local camera height or live aim.
            float u = t / 60f;
            Projectile.Center = Vector2.Lerp(Origin, Target, u * (.36f + .64f * u));
            return;
        }
        if (Kind == TideShot.HealingSpray)
        {
            // Style and ai[0] identify the recipient and its NPC type.
            NPC recipient = Main.npc.IndexInRange(Style) ? Main.npc[Style] : null;
            if (recipient == null || recipient.type != (int)Projectile.ai[0] || !boss.SupportTarget(recipient))
            {
                if (boss.Authority) Projectile.Kill();
                return;
            }
            Vector2 gap = recipient.Center - Projectile.Center;
            if (t < 12) Direction.Y += .23f;
            else
            {
                float speed = MathHelper.Lerp(11, 25, IsharmlaRules.Smooth((t - 12) / 28f));
                if (gap.LengthSquared() <= (speed + 12) * (speed + 12))
                {
                    if (boss.Authority)
                    {
                        int recovered = Math.Min(1440, recipient.lifeMax - recipient.life);
                        if (recovered > 0)
                        {
                            recipient.life += recovered;
                            recipient.HealEffect(recovered, true);
                            recipient.netUpdate = true;
                        }
                    }
                    if (!Main.dedServ) TidalParticles.Splash(recipient.Center, false, .36f);
                    Projectile.Kill();
                    return;
                }
                Direction = Vector2.Lerp(Direction, gap.SafeNormalize(Vector2.UnitY) * speed,
                    MathHelper.Lerp(.16f, .65f, IsharmlaRules.Smooth((t - 12) / 19f)));
            }
        }
        else
        {
            Direction.Y += Kind == TideShot.DelugeIce ? .238f : .14f;
            if (Kind == TideShot.DelugeFoam) Direction.X *= .993f;
        }
        Projectile.Center += Direction;
    }

    private void DrawShoreShot()
    {
        int t = Age - Delay;
        if (Kind == TideShot.Plunge && t < 43)
        {
            Vector2 axis = Direction;
            Vector2 perpendicular = new(-axis.Y, axis.X);
            float lit = IsharmlaRules.Smooth(Age / (float)Delay) * (1 - IsharmlaRules.Smooth(t / 43f));
            Vector2 tip = Target - axis * 94;
            var ice = new Color(134, 237, 255, 0);
            IsharmlaVisuals.Line(tip - axis * 416, tip, ice * (.64f * lit), 1.7f);
            for (int j = 0; j < 3; j++)
            {
                Vector2 at = tip - axis * (j * 31 + 33 - Age * 2.4f % 31);
                for (int sign = -1; sign <= 1; sign += 2)
                    IsharmlaVisuals.Line(at, at - axis * 13 + perpendicular * (sign * 8), ice * lit, 2.6f);
            }
            CombatLight.Glint(tip, axis.ToRotation(), 39, ice, lit);
        }
        if (!CombatArtInView(Projectile.Center, Projectile.Center, 177)) return;
        bool healing = Kind == TideShot.HealingSpray;
        Color tint = healing ? new(78, 255, 182) : IsharmlaVisuals.ShotIce;
        float fade = Math.Clamp((Duration - t) / 12f, 0, 1);
        if (t < 0) fade *= .55f;
        float scale = Kind switch {
            TideShot.Plunge when Style == 2 => .62f,
            TideShot.DelugeFoam => .73f,
            TideShot.HealingSpray => 1f,
            _ => .78f
        };
        float angle = Direction.ToRotation();
        Vector2 atShot = Projectile.Center;
        CombatLight.Spot(atShot, 65, 37, angle, tint, fade * .63f);
        DrawTexturedShot(IsharmlaVisuals.Art(GeneratedTextureName), angle, scale, fade,
            tint, healing ? new Color(135, 255, 185) : Color.White, 8, true);
        if (healing)
        {
            Vector2 cross = atShot - Vector2.UnitY * 16;
            IsharmlaVisuals.Line(cross - Vector2.UnitY * 5, cross + Vector2.UnitY * 5, tint * fade, 3);
            IsharmlaVisuals.Line(cross - Vector2.UnitX * 5, cross + Vector2.UnitX * 5, tint * fade, 3);
        }
    }
}
