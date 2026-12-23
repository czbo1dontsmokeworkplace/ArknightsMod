using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// A retired shot is never a live Projectile. Keep only its last pose on the
// client, so phase changes and expiry cannot leave a colliding afterimage.
public sealed class IsharmlaProjectileRetirement : GlobalProjectile
{
    public override void OnKill(Projectile projectile, int timeLeft)
    {
        if (!Main.dedServ)
            IsharmlaRetirementVisuals.Capture(projectile);
    }
}

public sealed class IsharmlaRetirementVisuals : ModSystem
{
    private const int Life = 18;
    private const int Capacity = 240;
    private static readonly List<Afterimage> afterimages = new(Capacity);
    private readonly record struct Afterimage(Vector2 Center, Vector2 Size, float Rotation, Texture2D Art, Color Tint, float Opacity, ulong Start);

    internal static void Capture(Projectile shot)
    {
        if (Main.gameMenu || shot.damage <= 0) return;
        Vector2 at = shot.Center;
        Texture2D art = null;
        float angle = shot.rotation;
        Vector2 size = new(Math.Max(22, shot.width * 1.4f), Math.Max(22, shot.height * 1.4f));
        Color tint = IsharmlaVisuals.Cyan;
        float opacity = 1f;
        switch (shot.ModProjectile)
        {
            case IsharmlaHazard hazard:
                if (hazard.Encounter == 0 || hazard.Kind == TideShot.Lattice) return;
                // Start at or below the outgoing silhouette's current energy;
                // an already vanished shot must not be painted again.
                opacity = hazard.RetirementOpacity;
                tint = hazard.Kind is TideShot.Note or TideShot.CharmNote or TideShot.Canticle
                    ? new Color(164, 153, 255) : IsharmlaVisuals.Cyan;
                if (IsharmlaRules.IsLineShot(hazard.Kind) && hazard.Length > 1f)
                {
                    var axis = hazard.Direction.SafeNormalize(Vector2.UnitX);
                    float width = hazard.IsWarningRail ? 2f : Math.Max(7f, hazard.Width);
                    AddBeam(at, at + axis * hazard.Length, width, tint, opacity *
                        (hazard.IsWarningRail ? .35f : 1f));
                    return;
                }
                if (hazard.GeneratedTextureName is { } name)
                    art = IsharmlaVisuals.Art(name);
                else if (hazard.CombatTexture >= 0 && TextureAssets.Projectile[hazard.CombatTexture].IsLoaded)
                    art = TextureAssets.Projectile[hazard.CombatTexture].Value;
                if (hazard.Direction.LengthSquared() > .001f) angle = hazard.Direction.ToRotation();
                break;
            case IsharmlaFinalBreathRay breath:
                if (!breath.HasFired) return;
                Vector2 forward = shot.rotation.ToRotationVector2();
                AddBeam(at, at + forward * IsharmlaFinalBreathRay.Reach, IsharmlaFinalBreathRay.HitWidth * IsharmlaFinalBreathRay.VisualMultiplier, new Color(72, 162, 255));
                return;
            case IsharmlaFanPulse fan:
                if (fan.TryRetirementPose(out Vector2 source, out Vector2 facing, out int clock))
                    for (int lane = 0; lane < IsharmlaFanPulse.LaneCount; lane++)
                    {
                        var axis = IsharmlaFanPulse.LaneDirection(facing, lane);
                        Vector2 start = source + axis * IsharmlaFanPulse.LaneStart;
                        Vector2 end = source + axis * IsharmlaFanPulse.LaneEnd;
                        if (clock < IsharmlaDragon.FanBurstFire)
                        {
                            float build = IsharmlaFanPulse.WarningBuild(clock, lane);
                            AddBeam(start, Vector2.Lerp(start, end, MathHelper.Lerp(.24f, 1f, build)),
                                2f, tint, build * .35f);
                        }
                        else
                            AddBeam(start, end, IsharmlaFanPulse.HitWidth, tint, IsharmlaFanPulse.BeamEnergy(clock));
                    }
                return;
            case IsharmlaNetherBlade:
                art = IsharmlaVisuals.Art("TideHarpoon");
                size = new Vector2(52f, 30f);
                break;
            case IsharmlaBoomerang rotor:
                opacity = rotor.RetirementOpacity;
                art = IsharmlaVisuals.Art("TideRay");
                if (art == null) return;
                angle = rotor.RetirementSpin;
                size = art.Size() * new Vector2(.79f, .91f) * (.88f + .12f * opacity);
                break;
            case IsharmlaTorpedoFish torpedo:
                opacity = torpedo.RetirementOpacity;
                break;
            case IsharmlaShadow:
            case IsharmlaDepthCells:
            case IsharmlaBlueSouls:
            case IsharmlaUnholyWave:
            case IsharmlaRiptideBottle:
            case IsharmlaRisingAbyss:
            case IsharmlaWaterSlug:
                if ((shot.ModProjectile is IsharmlaUnholyWave or IsharmlaRiptideBottle) && TextureAssets.Projectile[shot.type].IsLoaded)
                    art = TextureAssets.Projectile[shot.type].Value;
                break;
            default:
                return;
        }

        Add(at, size, angle, art ?? IsharmlaVisuals.Glow, tint, opacity);
    }

    private static void AddBeam(Vector2 from, Vector2 to, float width, Color tint, float opacity = 1f)
    {
        Vector2 span = to - from;
        Add((from + to) * .5f, new Vector2(span.Length(), width * 2.4f), span.ToRotation(), IsharmlaVisuals.Glow, tint, opacity);
    }

    private static void Add(Vector2 at, Vector2 size, float angle, Texture2D art, Color tint, float opacity)
    {
        if (art == null || !float.IsFinite(at.X) || !float.IsFinite(at.Y) || !float.IsFinite(size.X) ||
            !float.IsFinite(size.Y) || !float.IsFinite(angle) || !float.IsFinite(opacity) || opacity <= .015f) return;
        if (afterimages.Count == Capacity) afterimages.RemoveAt(0);
        afterimages.Add(new(at, size, angle, art, tint, MathHelper.Clamp(opacity, 0f, 1f), Main.GameUpdateCount));
    }

    public override void OnWorldUnload() => afterimages.Clear();
    public override void Unload() => afterimages.Clear();
    public override void PostUpdateEverything()
    {
        if (!Main.dedServ)
            afterimages.RemoveAll(x => Main.GameUpdateCount - x.Start >= Life);
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || afterimages.Count == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        foreach (Afterimage image in afterimages)
        {
            float fade = 1f - MathHelper.Clamp((Main.GameUpdateCount - image.Start) / (float)Life, 0f, 1f);
            batch.Draw(image.Art, image.Center - Main.screenPosition, null,
                Color.Lerp(image.Tint, Color.White, .28f) * (.63f * image.Opacity * fade * fade), image.Rotation,
                image.Art.Size() * .5f, image.Size / image.Art.Size(), SpriteEffects.None, 0f);
        }
        batch.End();
    }
}

