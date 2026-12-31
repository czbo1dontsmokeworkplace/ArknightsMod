using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaDragon
{
    // Every approach keeps forward travel. A tell locks its aim before the damaging pass.
    private void Commit(Player player, float lead)
    {
        if (!Authority) return;
        Vector2 prediction = player.velocity * lead;
        if (prediction.LengthSquared() > 420 * 420) prediction = prediction.SafeNormalize(Vector2.Zero) * 420;
        Aim = IsharmlaRules.BoundedAim(player.Center + prediction);
        Start = NPC.Center;
        SweepDirection = OceanHeading((Aim - Start).SafeNormalize(Direction));
        LockChargeLane(38, 1.48f);
        NPC.netUpdate = true;
    }
    private void CoilAssault(Isharmla boss, Player p, bool final)
    {
        int t = LocalTimer;
        preparingPass = t >= 242;
        if (t < 70) Navigate(Aim + new Vector2(AttackSide * 900, -100), 28, .047f);
        else if (t < 242)
        {
            float a = (t - 70) * .018f * AttackSide;
            float lead = a + .42f * AttackSide;
            Navigate(Aim + new Vector2(MathF.Cos(lead) * AttackSide * 850, MathF.Sin(lead) * 650), 28, .043f);
            if (t == 96)
            {
                Vector2 axis = (Aim - Muzzle).SafeNormalize(Direction);
                // Early in the coil, these tangible pearls settle and kick off along
                // their announced spokes. They expire before the body pass can arm.
                for (int i = -2; i <= 2; i++)
                    boss.SpawnShot(TideShot.TideSeed, Muzzle, axis.RotatedBy(i * .27f) * 5f,
                        final ? TideDamage.Blast : TideDamage.Volley, 26, duration: 146, style: IsharmlaHazard.DragonVolleyStyle);
            }
            else if (t % 32 == 0)
                boss.Score(Muzzle, (Aim - Muzzle).SafeNormalize(Direction), 5, .6f, 12, 1, 32);
            if (t is 108 or 156) boss.SpawnDrifter(Muzzle, Aim, AttackSide);
            if (t == 150) boss.SendHomingRay(Muzzle, p, final);
        }
        else if (t < 280)
        {
            if (t == 242) Commit(p, 24);
            if (SweepDirection.LengthSquared() < .5f) return;
            Charge = IsharmlaRules.Smooth((t - 242) / 38f);
            NPC.velocity = IsharmlaMotion.WindUp(NPC.velocity, Direction, PassDirection);
        }
        else if (SweepDirection.LengthSquared() > .5f)
        {
            if (t == 280) IsharmlaPresentation.Cue(4, Muzzle);
            NPC.velocity = IsharmlaMotion.PowerPass(NPC.velocity, PassDirection, t - 280, final ? 50 : 43);
            ContactActive = t >= 286 && NPC.velocity.LengthSquared() > 22 * 22;
        }
    }

    private void DrawSpecialChargeGuide()
    {
        if (Boss is not { Transition: 0 } || Dying > 0) return;
        if (Boss.Stage == TideStage.Finale && LocalTimer >= IsharmlaFinale.Opening) { DrawFinaleRushGuide(); return; }
        if (Pattern == (int)TideMotion.BreachDash) { DrawBreachGuide(); return; }
        if (Pattern == 5) { DrawFinalBreathCharge(); return; }
        if (FanPattern) { DrawEarlyFanGuide(); return; }
        if (Pattern == 8) return;
        if (Pattern == 2 && LocalTimer is >= 242 and < 280 && SweepDirection.LengthSquared() > .5f)
            DrawDashGuide(Start, PassDirection, 2550, PassHalfWidth(PassDirection), LocalTimer - 242, 38);
        else if (Pattern == 3)
        {
            if (PortalOpen && !PortalCrossed && PortalExitTimer > 0)
                DrawDashGuide(PortalExit, PortalOutgoing, 2350, PassHalfWidth(PortalOutgoing), LocalTimer - PortalExitTimer, PortalDashWindup);
        }
        else
            IsharmlaPresentation.DrawDragonTell(this);
    }

    internal const int PortalDashWindup = 38;

    private void GateAssault(Isharmla boss, Player p, bool final)
    {
        int t = LocalTimer;
        if (t == 1 && Authority)
        {
            PortalIncoming = NPC.velocity.SafeNormalize(Direction);
            float room = PortalIncoming.X > 0 ? Main.maxTilesX * 16 - NPC.Center.X : NPC.Center.X;
            if (Math.Abs(PortalIncoming.X) > .2f && room < 1900)
                PortalIncoming = new Vector2(-Math.Sign(PortalIncoming.X) * .65f, PortalIncoming.Y > .1f ? .76f : -.76f);
            PortalEntrance = IsharmlaRules.BoundedAim(NPC.Center + PortalIncoming * 1600);
            PortalIncoming = (PortalEntrance - NPC.Center).SafeNormalize(Direction);
            PortalExit = IsharmlaRules.BoundedAim(Aim + new Vector2(-AttackSide * 1100, -320));
            PortalOutgoing = (Aim - PortalExit).SafeNormalize(Vector2.UnitX);
            PortalOpen = true; PortalCrossed = false; PortalExitTimer = 0; NPC.netUpdate = true;
        }
        if (!PortalOpen) { Navigate(p.Center + new Vector2(AttackSide * 1100, -400), 32, .06f); return; }
        if (!PortalCrossed)
        {
            Charge = IsharmlaRules.Smooth(t / 70f);
            Vector2 toEntrance = PortalEntrance - NPC.Center;
            if (PortalExitTimer == 0 && t >= 55 && toEntrance.LengthSquared() < 165f * 165f && Authority)
            {
                PortalExitTimer = t; // In approach this stores warning start; after crossing, exit time.
                NPC.netUpdate = true;
            }
            if (PortalExitTimer == 0) Navigate(PortalEntrance, t < 75 ? 20 : 32, .085f);
            else
            {
                NPC.velocity = IsharmlaMotion.Hover(NPC.velocity, toEntrance, .07f, 18f);
                if (t >= PortalExitTimer + PortalDashWindup)
                {
                    Spine.CrossPortal(NPC.Center, PortalExit, NPC.velocity.SafeNormalize(Direction), PortalOutgoing);
                    NPC.Center = PortalExit; Direction = PortalOutgoing; NPC.velocity = Direction * 24;
                    PortalCrossed = true; PortalExitTimer = t; PortalCrossTravel = Spine.Travel; NPC.netUpdate = Authority;
                    IsharmlaPresentation.Impact(PortalExit, 2.6f);
                }
            }
        }

        else if (t < PortalExitTimer + 88)
        {
            int age = t - PortalExitTimer;
            NPC.velocity = age < 58
                ? IsharmlaMotion.PowerPass(NPC.velocity, PortalOutgoing, age, final ? 49 : 42)
                : IsharmlaMotion.Brake(NPC.velocity, .06f, 1.7f);
            ContactActive = age is >= 12 and < 58 && NPC.velocity.LengthSquared() > 22 * 22;
        }
        else Navigate(p.Center + new Vector2(AttackSide * 1100, -550), 32, .05f);
        preparingPass = PortalExitTimer > 0 && (!PortalCrossed || t < PortalExitTimer + 58);
        if (PortalCrossed && !boss.Mounted && t == PortalExitTimer + 34)
            boss.Score(PortalExit, PortalOutgoing, 9, 1.2f, 13, 1, 30);
    }
    private void PassPressure(Player player)
    {
        if (Main.dedServ || !ContactActive || NPC.velocity.LengthSquared() < 30 * 30) return;
        float proximity = 1 - MathHelper.Clamp(Vector2.Distance(player.Center, NPC.Center) / 950, 0, 1);
        if (LocalTimer % 8 == 0 && proximity > 0) IsharmlaVisuals.Shake(proximity * 7);
        if (LocalTimer % 42 == 0 && proximity > .25f) IsharmlaPresentation.Cue(4, NPC.Center);
    }
}
