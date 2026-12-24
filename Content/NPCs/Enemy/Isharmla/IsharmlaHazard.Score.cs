using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    private void ModernAI(Isharmla boss)
    {
        int time = Age - Delay;
        if (Age >= Delay + Duration) { Projectile.Kill(); return; }
        if (Kind == TideShot.Stillwater) { StillwaterAI(boss); return; }
        if (Tempest) { TempestParticles(time); return; }
        if (Kind == TideShot.EchoSinger)
        {
            if (time is 0 or 38 or 76)
            {
                boss.SingVolley(Origin + new Vector2(0, -22), Direction.SafeNormalize(Vector2.UnitY), 5, .65f, Direction.Length(), 18);
                IsharmlaPresentation.Cue(1, Origin);
            }
            return;
        }
        if (Kind == TideShot.WakeMark)
        {
            if (time == 0)
            {
                Vector2 normal = Direction.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                for (int side = -1; side <= 1; side += 2)
                    for (int layer = 0; layer < (Style == 1 ? 2 : 1); layer++)
                        boss.SpawnShot(TideShot.FoamArc, Origin + normal * side * 20, normal * side * (6 + layer * 2),
                            Projectile.damage, 18, duration: 155, style: layer);
                if (!Main.dedServ) TidalParticles.Burst(Origin, 9);
            }
            return;
        }
        if (Kind == TideShot.TideHeart)
        {
            if (time == -48 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Target = IsharmlaRules.BoundedAim(Main.player[boss.NPC.target].Center + Main.player[boss.NPC.target].velocity * 12);
                Direction = (Target - Projectile.Center).SafeNormalize(Vector2.UnitY) * (Style == 1 ? 10 : 8);
                Projectile.netUpdate = true;
            }
            if (time < 0)
            {
                if (!Main.dedServ && Age % 4 == 0)
                {
                    Vector2 offset = Main.rand.NextVector2CircularEdge(160, 120);
                    TidalParticles.Emit(TideParticle.Foam, Origin + offset, -offset * .035f, new Vector2(9), IsharmlaVisuals.Crest, 30);
                }
                return;
            }
            if (time == 0)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient && Direction.LengthSquared() < 1)
                {
                    Target = IsharmlaRules.BoundedAim(Main.player[boss.NPC.target].Center + Main.player[boss.NPC.target].velocity * 12);
                    Direction = (Target - Projectile.Center).SafeNormalize(Vector2.UnitY) * (Style == 1 ? 10 : 8);
                    Projectile.netUpdate = true;
                }
                IsharmlaPresentation.Impact(Projectile.Center, 1.4f);
            }
            Projectile.Center += Direction;
            if (time > 0 && time < 108 && time % 27 == 0) boss.BubbleRing(Projectile.Center, Style == 1 ? 24 : 18, 4.8f, time * .015f);
            if (time == 112)
            {
                boss.BubbleRing(Projectile.Center, Style == 1 ? 40 : 32, 7.5f, .13f);
                IsharmlaPresentation.Impact(Projectile.Center, 1.5f);
                Projectile.Kill();
            }
            return;
        }
        if (Kind == TideShot.ReefCutter) { MoveReefCutter(time); return; }
        if (Kind == TideShot.PortalLance)
        {
            MovePortalLance(time);
            return;
        }
        if (time < 0) return;
        if (Kind == TideShot.ReefSpine)
        {
            Direction.Y = Math.Min(12, Direction.Y + .094f);
            Vector2 v = Collision.TileCollision(Projectile.position, Direction, Projectile.width, Projectile.height);
            Projectile.position += v;
            if (v.X != Direction.X) Direction.X *= -.94f;
            if (v.Y != Direction.Y) Direction.Y *= -.91f;
            return;
        }
        if (RotorShard) { Projectile.Center += Direction; return; }
        if(Kind==TideShot.Harpoon) {
            // Carry the authored heading; gain speed only once the clearly visible charge releases.
            float build = IsharmlaRules.Smooth(time / 34f);
            Projectile.Center += Direction * MathHelper.Lerp(.76f, 1.38f, build);
        }
        else if(Kind==TideShot.TideSeed) {
            if (time < 40)
                Projectile.Center += Direction * MathHelper.Lerp(1, 0, IsharmlaRules.Smooth(time / 40f));
            else if (time == 62)
            {
                // Lock the relaunch line before it can hurt; rendering uses this same direction.
                Direction = Direction.SafeNormalize(Vector2.UnitY) * 10.8f;
                if (!Main.dedServ) TidalParticles.Burst(Projectile.Center, 5);
                Projectile.netUpdate = Main.netMode != NetmodeID.MultiplayerClient;
            }
            if (time >= 76)
                Projectile.Center += Direction * MathHelper.Lerp(.66f, 1.25f, IsharmlaRules.Smooth((time - 76) / 24f));
        }
        else if (Kind == TideShot.TideRay)
        {
            // Side curtains hold their lane from warning to exit; their neighbours
            // can be dense without eating the advertised path through the middle.
            Projectile.Center += Direction;
        }
        else if (Kind == TideShot.HomingRay)
        {
            float heading = Direction.ToRotation();
            Player target = (uint)Style < Main.maxPlayers ? Main.player[Style] : null;
            if (time < 37 && target is { active: true, dead: false } && Vector2.DistanceSquared(Projectile.Center, target.Center) > 112 * 112)
                heading = heading.AngleTowards((target.Center - Projectile.Center).ToRotation(), .021f);
            if (time is 12 or 24 or 37 && Main.netMode != NetmodeID.MultiplayerClient) Projectile.netUpdate = true;
            float speed = MathHelper.Lerp(7.4f, 13.2f, IsharmlaRules.Smooth(time / 42f));
            Direction = heading.ToRotationVector2() * speed;
            Projectile.Center += Direction;
            if (!Main.dedServ && time % 4 == 0)
                TidalParticles.Emit(TideParticle.Prism, Projectile.Center, -Direction * .12f,
                    new Vector2(6, 11), new Color(142, 184, 255), 18);
        }
        else if (Kind == TideShot.Canticle)
        {
            float speed = Style == VoiceCurtainStyle ? Direction.Length() : Math.Min(18, Direction.Length() + .065f);
            float angle = Direction.ToRotation();
            if (HasAim && Style == 1 && time < 34)
                angle = angle.AngleTowards((Target - Projectile.Center).ToRotation(), .009f);
            Direction = angle.ToRotationVector2() * speed;
            Vector2 normal = Direction.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
            float sway = MathF.Sin(time * .1f) - MathF.Sin((time - 1) * .1f);
            // Untargeted notes are the rails of a safe corridor; don't let them drift out of it.
            Projectile.Center += Direction + normal * sway * (HasAim ? 14f : 0f);
        }
        else if (Kind == TideShot.ChorusWave)
        {
            Projectile.Center += Direction;
            if (!Main.dedServ && Age % 10 == 0)
                TidalParticles.Emit(TideParticle.Prism, Projectile.Center - Direction,
                    -Direction * .07f, new Vector2(4, 7), new Color(166, 153, 255), 15);
        }
        else if (Kind == TideShot.FoamArc)
        {
            if (Style == 2) Direction.Y += .075f;
            Projectile.Center += Direction;
        }
        else if (Kind == TideShot.Current) Projectile.Center += Direction;
        if (!Main.dedServ && Age % 8 == 0 && Kind != TideShot.Canticle)
            TidalParticles.Emit(TideParticle.Foam, Projectile.Center, -Direction * .06f, new Vector2(4), IsharmlaVisuals.Crest, 15);
    }

    private void MovePortalLance(int time)
    {
        if (!HasAim) return; // Never teleport to Vector2.Zero on an incomplete network bind.
        Vector2 axis = Direction.SafeNormalize(Vector2.UnitX);
        if (time < 0)
        {
            float preview = IsharmlaRules.Smooth(Age / (float)Math.Max(1, Delay));
            Projectile.Center = Origin - axis * MathHelper.Lerp(125f, 0f, preview);
            return;
        }
        if (time == 0)
        {
            Projectile.Center = Target;
            if (!Main.dedServ)
            {
                TidalParticles.Burst(Origin, 12);
                TidalParticles.Burst(Target, 15);
                IsharmlaPresentation.Cue(6, Target);
            }
        }
        // Derive position from synchronized age and endpoints, including on late client arrival.
        // Sum the cubic smoothstep ramp over whole updates (rather than accumulating a second trajectory).
        const int accelerationTime = 24;
        int ramp = Math.Clamp(time - PortalGrace, 0, accelerationTime);
        float sum2 = ramp * (ramp + 1f) * (2f * ramp + 1f) / 6f;
        float sum1 = ramp * (ramp + 1f) * .5f;
        float span = accelerationTime;
        float integral = 3f * sum2 / (span * span) - 2f * sum1 * sum1 / (span * span * span);
        float travel = .22f * time + 1.13f * (integral + Math.Max(0, time - PortalGrace - accelerationTime));
        Projectile.Center = Target + Direction * travel;
        if (!Main.dedServ && time % 5 == 0)
            TidalParticles.Emit(TideParticle.Foam, Projectile.Center, -Direction * .12f,
                new Vector2(5), IsharmlaVisuals.Crest, 18);
    }

    public void DrawModern() => DrawCombatArt();
}
