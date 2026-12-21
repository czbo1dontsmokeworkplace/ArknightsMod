using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

public sealed partial class RosmontisTrial
{
    // Called only by the authoritative ordnance after it reaches its locked floor.
    // Dust and the much larger cosmetic debris remain harmless.
    internal void Fracture(VectorOrdnance source, VectorKind kind, int tick, Vector2 floor, float pattern)
    {
        if (Action == Move.Deploy || !NPC.HasValidTarget) return;
        Vector2 at = floor - new Vector2(0, 12);
        switch (kind)
        {
            case VectorKind.Bolt:
                if (tick == 0)
                {
                    Arc(-8, 12);
                    Arc(8, 12);
                    if (Stage > 0) Arc(-Math.Sign(pattern) * 3, 18);
                }
                if (tick == 20) Lift(0, 178);
                break;

            case VectorKind.Twin:
                // Crack outwards first, then fold the two higher arcs over the opening.
                if (tick == 0)
                {
                    Arc(pattern * 10, 12);
                    Arc(pattern * 4, 17);
                    Arc(-pattern * 6, 15);
                }
                if (tick == 20 && Stage > 0) Lift(pattern * 75, 215, pattern * .12f);
                break;

            case VectorKind.Landing:
            case VectorKind.Heavy:
                if (tick == 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Arc(side * 12, 10, true);
                        Arc(side * 9, 15);
                        Arc(side * 5, 20);
                        if (Stage > 0) Arc(side * 2, 23);
                    }
                }
                // A second beat after the slam. The lifted stones mark their shot before firing.
                if (tick == 20)
                {
                    Lift(-158, 234, -.15f);
                    Lift(158, 234, .15f);
                    if (Stage == 2) Lift(0, 332);
                }
                break;

            case VectorKind.Wave:
                // Erupt from the actual moving crest, so gaps in the floor end the sequence.
                if (tick == 12 || tick == 28 || Stage == 2 && tick == 44)
                {
                    at = source.Projectile.Center - new Vector2(0, 10);
                    Arc(pattern * 3, tick == 28 ? 19 : 14);
                }
                break;

            case VectorKind.Row:
                if (tick == 0)
                {
                    int profile = (int)Math.Abs(pattern) - 1;
                    bool high = (profile & 1) != 0;
                    float lean = profile >= 2 ? 2.8f : .7f;
                    Arc(Math.Sign(pattern) * lean * (high ? 1 : .5f), high ? 21 : 14);
                }
                break;

            case VectorKind.Sweep:
                if (tick >= 7 && tick < 65 && (tick - 7) % 14 == 0)
                {
                    at = source.Projectile.Center - new Vector2(0, 14);
                    Arc(-Math.Sign(pattern) * 4, tick % 28 == 7 ? 14 : 19);
                    if (Stage == 2) Arc(Math.Sign(pattern) * 9, 8, true);
                }
                break;

            case VectorKind.Stake:
                // The two airborne beacons alternate a crossfire and a narrow centre shot.
                if (tick is 52 or 100 or 148)
                {
                    at -= new Vector2(0, 154);
                    int beat = (tick - 52) / 48;
                    Lift(pattern * 65, 94, pattern * (1 - beat) * .22f);
                    if (Stage > 0 && (beat == 1 || Stage == 2))
                        Lift(-pattern * 58, 40, -pattern * .31f);
                }
                break;
        }

        void Arc(float vx, float rise, bool bounce = false) =>
            Emit(bounce ? ShardMotion.Skip : ShardMotion.Arc, new Vector2(vx, -rise), 0);
        void Lift(float x, float height, float angle = 0) =>
            Emit(ShardMotion.Lift, new Vector2(x, -height), angle);

        void Emit(ShardMotion motion, Vector2 vector, float angle)
        {
            int damage = Math.Max(1, (int)(source.Projectile.damage * (kind == VectorKind.Row ? .60f : .66f)));
            int index = Projectile.NewProjectile(source.Projectile.GetSource_FromThis(), at,
                motion == ShardMotion.Lift ? Vector2.Zero : vector * VectorFragment.FlightScale, ModContent.ProjectileType<VectorFragment>(),
                damage, 1.5f, Main.myPlayer, NPC.whoAmI, (int)motion, angle);
            if (Main.projectile.IndexInRange(index) && Main.projectile[index].ModProjectile is VectorFragment shard)
                shard.Init(Serial, at, vector);
        }
    }
}
