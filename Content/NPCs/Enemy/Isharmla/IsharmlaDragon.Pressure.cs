
using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    // Pressure stays in the attack's setup/recovery beats. The final beam and
    // five-lane burst retain their own clear escape read rather than stacking damage.
    internal static bool PressureBeat(int pattern, int clock) => (TideMotion)pattern switch
    {
        TideMotion.Breach or TideMotion.Broadside or TideMotion.Undertow => clock % PassPeriod is 12 or 136,
        TideMotion.Spiral => clock is 27 or 118 or 187,
        TideMotion.Gate => clock is 20 or 234,
        TideMotion.Tempest => clock is 26 or 194 or 240 or 388,
        TideMotion.ReefTurn or TideMotion.RiftRelay or TideMotion.Counterflow or TideMotion.PearlCarillon
            => clock is 21 or 114 or 282,
        _ => false
    };

    private void AddDragonPressure(Isharmla boss, Player p, bool final)
    {
        int t = LocalTimer;
        if (!Authority || !PressureBeat(Pattern, t)) return;
        // In the last tide replace the dense side batteries with downpours.
        // Skip special attacks whose movement or safe lanes are already locked.
        if (final && Pattern is not (1 or 3 or 5 or 7 or 8) && t <= 60)
        {
            // Triple the clear space between hitboxes, including the wider centre lane.
            const float width = 112f, oldPitch = 236f;
            const float inner = (oldPitch - width / 2) * 3 + width / 2;
            const float pitch = (oldPitch - width) * 3 + width;
            for (int side = -1; side <= 1; side += 2)
                for (int lane = 0; lane < 3; lane++)
                    boss.RainLane(p.Center, 0, side * (inner + lane * pitch), TideDamage.Blast, 56, width, 196);
            return;
        }
        // Thin the side volleys without skipping a scheduled downpour.
        if ((Serial + t / 30) % 3 == 0) return;
        // Freeze a whole firing bank around a snapshot. The narrow homing component
        // belongs to the existing authored attacks, never to these side currents.
        Vector2 center = IsharmlaAbyss.ScoreCenter(IsharmlaRules.BoundedAim(
            p.Center + Vector2.Clamp(p.velocity * 8f, new Vector2(-145f), new Vector2(145f))));
        int direction = ((t / 55) & 1) == 0 ? AttackSide : -AttackSide;
        if (center.X < 1200f) direction = 1;
        else if (center.X > Main.maxTilesX * 16f - 1200f) direction = -1;
        bool vertical = Pattern == (int)TideMotion.Counterflow ||
            (Pattern == (int)TideMotion.Tempest || Pattern == (int)TideMotion.Undertow) && t >= 180;
        Vector2 axis = vertical ? new Vector2(0, -1) : new Vector2(-direction, 0);
        float slant = MathF.Sin(Serial * 2.4f + t * .033f) * .86f;
        axis = axis.RotatedBy(slant);
        Vector2 normal = new(-axis.Y, axis.X);
        int safe = ((t / 50) % 3 - 1);
        int count = final ? 4 : 6, damage = final ? TideDamage.Shot : TideDamage.Volley;
        for (int lane = -count; lane <= count; lane++)
        {
            float offset = lane * 72f;
            Vector2 source = center - axis * (710f + (Math.Abs(lane) % 3) * 52f) + normal * offset;
            if (!IsharmlaAbyss.OnStage(source)) continue;
            bool real = Math.Abs(lane - safe) > 1 && (lane + count) % 2 == 0;
            // Open the fan away from its marked channel rather than closing over it.
            Vector2 flow = axis.RotatedBy((lane - safe) * .036f);
            boss.SpawnShot(TideShot.Harpoon, source, flow * (9.2f + (Math.Abs(lane) % 3) * 1.6f),
                real ? damage : 0, 29 + (Math.Abs(lane) % 3) * 4, duration: 146, style: (real ? IsharmlaHazard.DragonVolleyStyle : 0) + (lane & 1));
            if (real)
            {
                Vector2 trailing = source - flow * 132f;
                if (IsharmlaAbyss.OnStage(trailing))
                    boss.SpawnShot(TideShot.Harpoon, trailing, flow * 7.9f, 0, 43 + (Math.Abs(lane) % 4) * 4,
                        duration: 133, style: 1);
            }
        }
    }
}

