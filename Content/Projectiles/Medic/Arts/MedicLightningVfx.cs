using Microsoft.Xna.Framework;
using static ArknightsMod.Content.Projectiles.Medic.Arts.MedicArtsVfx;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

// The game does not bounce between patients. Keep the line at the recipient instead
// of drawing a fictitious connection to a nearby ally on multiplayer clients.
internal static class MedicLightningVfx
{
    internal static void PairedHalo(Vector2 center)
    {
        Puff("trail_147", center, Vector2.Zero, new(48, 18), new(255, 95, 95), new(133, 59, 59), 23, .82f, -.32f, .3f, .018f);
        Puff("trail_147", center, Vector2.Zero, new(48, 18), new(64, 225, 248), new(59, 127, 133), 23, .82f, .32f, .3f, -.018f);
    }

    internal static void Contact(Vector2 center, int id)
    {
        void Line(string image, Color color, float width, float shift, int life, int delay = 0)
            => Puff(image, center + new Vector2(shift, 20), -Vector2.UnitY * .65f, new(58, width),
                color, color, life, .88f, MathHelper.PiOver2, -.32f, 0, delay);
        if (id == 14)
        {
            Line("trail_124", new(219, 99, 55), 12, -2, 36, 2);
            Line("flow_68", new(91, 116, 89), 14, 2, 36, 2);
        }
        else if (id == 15)
        {
            Line("trail_123", new(255, 24, 24), 18, -2, 30, 2);
            Line("trail_123", new(56, 247, 255), 18, 2, 30, 2);
            PairedHalo(center);
        }
        else
        {
            Line("trail_92", new(40, 51, 25), 18, 0, 25);
            Line("trail_260", new(90, 158, 36), 16, 1, 25);
            Line("star_179", new(104, 183, 57), 13, -1, 25);
            Puff("M3_03", center, -Vector2.UnitY * .8f, new(22), new(226, 255, 92), new(81, 187, 77), 27);
        }
    }
}
