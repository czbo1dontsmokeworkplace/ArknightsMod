using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    // Each of the nine entries occupies one slot in the normal shuffle bag.
    // Hold a target snapshot for each phrase, then release without tracking.
    private void OceanAssault(Isharmla boss, Player player, bool final)
    {
        int t = LocalTimer, beat = t % 104, sweep = t / 104;
        int side = AttackSide * (sweep % 2 == 0 ? 1 : -1);
        var move = (TideMotion)Pattern;
        if (beat == 1 && sweep < 3) Lock(player);
        float turn = t * .015f * AttackSide + Pattern * .87f;
        Navigate(Aim + new Vector2(854 * MathF.Cos(turn), 492 * MathF.Sin(turn) - 115), 24, .053f);
        Charge = IsharmlaRules.Envelope(beat, 1, 46, 15);
        if (sweep >= 3) return;
        if (beat == 17) IsharmlaPresentation.Cue(1, Muzzle);
        if (!Authority) return;
        Vector2 center = Aim;
        int damage = final ? TideDamage.Volley : TideDamage.Spray;
        void Cast(Vector2 at, Vector2 dir, float speed, int tell = 30, TideShot kind = TideShot.Harpoon)
        {
            if (!IsharmlaAbyss.OnStage(at)) return;
            boss.SpawnShot(kind, at, dir.SafeNormalize(Vector2.UnitY) * speed, damage, tell, duration: 137);
        }
        switch (move)
        {
            case TideMotion.TideScissors when beat == 16:
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 inward = new Vector2(-sign, .72f * side).SafeNormalize(Vector2.UnitY);
                    Vector2 source = center - inward * 670;
                    for (int j = -2; j <= 2; j++)
                        Cast(source, inward.RotatedBy(j * .215f), 11f, 32 + (sign + 1) * 5);
                }
                break;
            case TideMotion.Ripples when beat is 16 or 54:
                Vector2 well = center + new Vector2(315 * side, beat == 16 ? -270 : 270);
                for (int k = 0; k < 14; k++)
                    Cast(well, (k * MathHelper.TwoPi / 14 + sweep * .29f).ToRotationVector2(), 7.7f, 23, TideShot.FoamArc);
                break;
            case TideMotion.FallingStars when beat == 15:
                for (int j = -6; j <= 6; j++)
                {
                    if (Math.Abs(j - side * 2) <= 1) continue;
                    Vector2 at = center + new Vector2(j * 112 - side * 204, -610);
                    Cast(at, new Vector2(.34f * side + .023f * j, 1), 12, 26 + (j * side + 6) * 3);
                }
                break;
            case TideMotion.SplitWake when beat is 12 or 47:
                Vector2 axis = new Vector2(side, beat == 12 ? .71f : -.62f).SafeNormalize(Vector2.UnitX);
                for (int j = -3; j <= 3; j++)
                    if (j != 0) Cast(center - axis * 630, axis.RotatedBy(j * .195f), 10, 32, TideShot.Canticle);
                break;
            case TideMotion.Breakwater when beat == 16:
                for (int j = -3; j <= 3; j++)
                {
                    Vector2 at = center + new Vector2(j * 172, 485 + Math.Abs(j) * 42);
                    Cast(at, new Vector2(-j * .064f, -1), 8, 24 + Math.Abs(j) * 9, TideShot.ChorusWave);
                }
                break;
            case TideMotion.ReverseSpiral when beat >= 9 && beat <= 73 && (beat - 9) % 8 == 0:
                Vector2 radial = (side * beat * .042f).ToRotationVector2();
                for (int j = -1; j <= 1; j += 2)
                    Cast(center + radial * (j * 566), (-radial * j).RotatedBy(side * .24f), 10.6f, 25);
                break;
            case TideMotion.Starfish when beat == 14:
                for (int j = 0; j < 5; j++)
                {
                    Vector2 arm = (j * MathHelper.TwoPi / 5 + sweep * .4f).ToRotationVector2();
                    for (int k = -1; k <= 1; k++)
                        Cast(center + arm * 570, (-arm).RotatedBy(k * .27f), 8.6f, 29 + j * 4);
                }
                break;
            case TideMotion.CrossSwell when beat is 12 or 55:
                Vector2 flow = (side * (beat == 12 ? .69f : 2.27f)).ToRotationVector2();
                for (int j = -3; j <= 3; j++)
                {
                    if (j == side) continue;
                    Vector2 edge = flow.RotatedBy(MathHelper.PiOver2) * (j * 158);
                    Cast(center + edge - flow * 636, flow.RotatedBy(-j * .035f), 9.4f, 32, TideShot.ChorusWave);
                }
                break;
            case TideMotion.Crown when beat == 19:
                for (int j = -5; j <= 5; j++)
                {
                    Vector2 ray = (-Vector2.UnitY).RotatedBy(j * .24f);
                    Vector2 at = center + ray * 650;
                    Cast(at, center + new Vector2(j * 100 + side * 52, 0) - at, 9.6f, 26 + (5 - Math.Abs(j)) * 4, TideShot.TideRay);
                }
                break;
        }
    }
}
