using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    private static Vector2 FindPerch(Vector2 wanted)
    {
        Vector2 point = IsharmlaRules.BoundedAim(wanted);
        int tileX = (int)(point.X / 16);
        // Prefer a nearby platform, shoreline or solid floor. Over open
        // ocean, use the surface as a stationary perch. Never alter tiles.
        for (int step = -6; step <= 28; step++)
        {
            int tileY = (int)(point.Y / 16) + step;
            if (!WorldGen.InWorld(tileX, tileY, 12)) continue;
            Tile tile = Main.tile[tileX, tileY];
            if (!WorldGen.SolidTile(tileX, tileY) && !(tile.HasTile && Main.tileSolidTop[tile.TileType]) &&
                tile.LiquidAmount < 162) continue;
            Vector2 feet = new(point.X, tileY * 16);
            if (!Collision.SolidCollision(feet - new Vector2(20, 80), 40, 80))
                return feet - Vector2.UnitY * 50;
        }
        return point;
    }

    private void ShoreSong(Player p)
    {
        NPC.velocity = Vector2.Zero;
        Lean = 0;
        if (Authority && (PhraseSerial == -1 || (Timer % 30 == 0 && p.DistanceSQ(NPC.Center) > 900 * 900)))
        {
            int side = p.Center.X < 880 ? 1 : p.Center.X > Main.maxTilesX * 16 - 880 ? -1 :
                p.Center.X >= NPC.Center.X ? -1 : 1;
            NPC.Center = FindPerch(p.Center + Vector2.UnitX * (side * 370));
            PhraseSerial = 0;
            NPC.netUpdate = true;
        }
        if (Timer < 0) return;
        Cast = Timer % 360;
        Gesture = IsharmlaRules.Envelope(Cast % 90, 0, 78, 17);
        if (!Authority) return;
        int cycle = Timer / 360;
        if (Cast == 0)
        {
            PhraseAnchor = IsharmlaRules.BoundedAim(p.Center);
            PhraseSide = NPC.Center.X < p.Center.X ? 1 : -1;
            NPC.netUpdate = true;
        }
        // Send complete quartets. The second rank uses the same four paths
        // and anchor, trailing the leaders instead of re-aiming at the player.
        if (Cast is 0 or 24 && SeabornCount() <= 8)
        {
            Vector2 anchor = PhraseAnchor;
            anchor.X = Math.Clamp(anchor.X, 710f, Main.maxTilesX * 16f - 710f);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    Vector2 side = new(x, y);
                    SpawnSeaborn(2, anchor + IsharmlaSeaborn.FlightOffset(side, 0), side);
                }
        }
        if (Cast is 26 or 178)
        {
            for (int side = -1; side <= 1; side += 2)
                SpawnSeaborn(0, p.Center + new Vector2(315 * side, 300), new Vector2(side, -3));
        }
        if (Cast is 104 or 234)
            SpawnSeaborn(1, NPC.Center, new Vector2(PhraseSide * 6, -10));

        if (Cast is 62 or 202 or 310)
        {
            Vector2 axis = (p.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
            if ((cycle + Cast / 100) % 2 == 0)
                SingVolley(NPC.Center, axis, 5, 1.03f, 8.4f, 25);
            else
                for (int j = -1; j <= 1; j++)
                    SpawnShot(TideShot.ReefSpine, NPC.Center, axis.RotatedBy(j * .36f) * 9, TideDamage.Spray, 26, duration: 192);
        }
        if (Cast == 147)
            for (int i = -1; i <= 1; i++)
                SpawnShot(TideShot.ChorusWave, NPC.Center, (p.Center - NPC.Center)
                    .SafeNormalize(Vector2.UnitX).RotatedBy(i * .48f) * 8, TideDamage.Spray, 23, width: 94, duration: 146);
        if (Cast == 266 && cycle % 2 == 1)
            SendHomingRay(NPC.Center, p, false);
    }

    private void FlyingSong(Player p, IsharmlaDragon head)
    {
        int t = head.LocalTimer;
        Cast = t;
        Vector2 offset = new(490 * MathF.Cos(.023f * t), -236 + 118 * MathF.Sin(.043f * t));
        Hover(p.Center + offset, .15f, 26);
        Gesture = IsharmlaRules.Envelope(t % 80, 5, 65);
        if (t is 42 or 122 or 202 or 282)
            SingVolley(NPC.Center, (p.Center - NPC.Center).SafeNormalize(Vector2.UnitY), 5, 1.2f, 8, 32);
    }
}

public sealed partial class IsharmlaDragon
{
    private void SurfaceDuet(Isharmla boss, Player p)
    {
        int t = LocalTimer % 160;
        int side = LocalTimer < 160 ? AttackSide : -AttackSide;
        if (t == 1)
        {
            Lock(p);
            SweepDirection = Vector2.Zero;
        }
        if (t < 47)
            Navigate(Aim + new Vector2(side * 1020, 232), 18, .055f);
        else if (t < 101)
        {
            // Lock a water exit before turning upwards. The head is harmless
            // during the leap. Only the emitted waves and seaborn can hit.
            if (t == 47)
            {
                Lock(p);
                Start = IsharmlaRules.BoundedAim(Aim + new Vector2(side * 208, 297));
                if (Authority) NPC.netUpdate = true;
            }
            Vector2 bottom = Start + new Vector2(side * 110, 344);
            NPC.velocity = Vector2.Clamp((bottom - NPC.Center) / Math.Max(1, 101 - t), new(-42), new(42));
            if (t > 55 && t % 5 == 0 && !Main.dedServ)
                TidalParticles.Emit(TideParticle.Bubble, Start, new Vector2(Main.rand.NextFloat(-3, 3), -3),
                    new Vector2(16), IsharmlaVisuals.Cyan, 30);
        }
        else if (t <= 138)
        {
            float leap = (t - 100) / 38f;
            Vector2 at = Start + new Vector2(side * (110 - 450 * leap), 344 - 1500 * leap + 439 * leap * leap);
            NPC.velocity = Vector2.Clamp(at - NPC.Center, new(-44), new(44));
            if (t == 110)
            {
                if (!Main.dedServ)
                {
                    TidalParticles.Splash(Start, true, 1.55f);
                    IsharmlaPresentation.Impact(Start, 2.2f);
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    boss.SpawnShot(TideShot.ChorusWave, Start, new Vector2(sign * 9, -3), TideDamage.Volley, 20, width: IsharmlaHazard.BreachWaveWidth, duration: 158);
                    boss.SpawnSeaborn(0, Start + Vector2.UnitX * sign * 94, new Vector2(sign, -4));
                    boss.SpawnSeaborn(1, Start, new Vector2(sign * 8, -15));
                }
            }
        }
        else Navigate(Aim + new Vector2(-side * 1100, -124), 23, .063f);
    }
}
