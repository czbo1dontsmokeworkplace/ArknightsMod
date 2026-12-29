using System;
using Microsoft.Xna.Framework;
using Terraria;
using static ArknightsMod.Content.Projectiles.Medic.Arts.MedicArtsVfx;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

internal static class MedicFieldVfx
{
    internal static float Radius(MedicHealingField field) => field.Profile.FieldRadius * Math.Min(1, field.Age / 14f);

    internal static void Boundary(Vector2 center, float radius, int id, float visibility, float progress)
    {
        if (visibility <= 0 || radius <= 0 || !Visible(center)) return;
        Color color = Tint(id);
        // The cursor area remains a circle at the exact gameplay radius.
        int count = (int)MathF.Ceiling(radius * MathHelper.TwoPi / 6);
        for (int i = 0; i < count; i++)
        {
            float angle = i * MathHelper.TwoPi / count - MathHelper.PiOver2;
            Vector2 pos = center + angle.ToRotationVector2() * radius;
            Sprite("star_02", pos, new(14, 4), color, visibility * .92f, angle + MathHelper.PiOver2);
            if (i % 12 == 0) Sprite(id == 12 ? "star_01" : "star_23", pos, new(13), Color.White, visibility * .78f);
        }
        if (progress < 1)
            Sprite("star_11", center + (progress * MathHelper.TwoPi - MathHelper.PiOver2).ToRotationVector2() * radius,
                new(25), Color.White, visibility);
    }

    internal static void Draw(MedicHealingField field)
    {
        Vector2 center = field.Projectile.Center;
        float radius = Radius(field);
        int id = field.ProfileId;
        Boundary(center, radius, id, field.Visibility, field.Progress);
        string ring = id switch { 10 or 11 => "ray_15", 12 => "star_09", _ => "qilang_01" };
        Sprite(ring, center, new(radius * (field.Activated ? 2 : .7f)), Tint(id),
            field.Visibility * (field.Activated ? .62f : .32f), field.Age * (id == 11 ? .04f : -.012f));
    }

    internal static void Ambient(MedicHealingField field)
    {
        Vector2 center = field.Projectile.Center;
        if (!Visible(center) || field.Age % 4 != 0) return;
        int id = field.ProfileId;
        Vector2 offset = (field.Age * .63f).ToRotationVector2() * Radius(field) * .82f;
        for (int sign = -1; sign <= 1; sign += 2)
            Puff(id == 12 ? "star_01" : "star_23", center + offset * sign, -Vector2.UnitY * .58f,
                new(13), Color.White, Tint(id), 23, field.Visibility * .72f);
    }
}
