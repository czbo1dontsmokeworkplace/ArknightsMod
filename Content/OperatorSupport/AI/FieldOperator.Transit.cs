using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

public sealed partial class FieldOperator
{
    internal const int ArrivalTicks = 22;
    private const float SkyArrivalHeight = 168f;
    internal const int DepartureTicks = 24;
    private Vector2 transitAnchor;
    private bool transitAnchorReady;
    private bool arrivalPathReady;
    private float arrivalHeight;
    private float departureInitialVisibility = 1f;
    private float phaseOpacity = 1f;

    internal bool IsDeparting => Projectile.ai[2] > 0f;
    internal bool IsInTransit => Projectile.ai[2] != 0f;

    public override void OnSpawn(IEntitySource source)
    {
        transitAnchor = Projectile.Center;
        transitAnchorReady = true;
        if (Projectile.ai[2] < 0f) phaseOpacity = 0f;
    }

    internal void BeginWithdrawal()
    {
        if (IsDeparting || !Projectile.active) return;
        departureInitialVisibility = MathHelper.Clamp(phaseOpacity, 0f, 1f);
        transitAnchor = Projectile.Center;
        transitAnchorReady = true;
        Projectile.ai[2] = DepartureTicks;
        Projectile.velocity = Vector2.Zero;
        Projectile.netUpdate = true;
        targetIndex = -1;
        attackPose = blockPose = 0;
        ThreatReady = false;
        WatchedThreat = null;
        GuardAim = null;
        hasNativeHoldout = false;
        weapon.Dispose(); // Clear weapon-owned activity as soon as the departure begins.
    }

    private bool RunTransit(Player owner)
    {
        if (!IsInTransit) return false;
        if (!transitAnchorReady)
        {
            transitAnchor = Projectile.Center;
            transitAnchorReady = true;
        }
        bool leaving = IsDeparting;
        float duration = leaving ? DepartureTicks : ArrivalTicks;
        float t = MathHelper.Clamp(1f - MathF.Abs(Projectile.ai[2]) / duration, 0f, 1f);
        float smooth = t * t * (3f - 2f * t);
        float gravity = Terminal == null && owner.gravDir < 0f ? -1f : 1f;
        if (!leaving && !arrivalPathReady)
        {
            arrivalHeight = ClearSkyHeight(gravity);
            arrivalPathReady = true;
        }
        float revealed = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(t * 3.7f, 0f, 1f));
        phaseOpacity = leaving ? departureInitialVisibility * (1f - smooth) : revealed;
        Projectile.velocity = Vector2.Zero;
        float fall = MathF.Pow(t, 1.68f);
        Projectile.Center = transitAnchor - Vector2.UnitY * gravity * (leaving ? 20f * smooth : arrivalHeight * (1f - fall));
        if (!Main.dedServ) TransitMotes(leaving, gravity, t);
        Projectile.ai[2] += leaving ? -1f : 1f;
        if (Projectile.ai[2] == 0f)
        {
            phaseOpacity = leaving ? 0f : 1f;
            if (leaving && Authoritative)
                Projectile.Kill();
            else if (!leaving)
            {
                Projectile.Center = transitAnchor;
                if (!Main.dedServ) LandingMotes(gravity);
            }
        }
        return true;
    }

    private float ClearSkyHeight(float gravity)
    {
        // Only use the clear column above the destination. Tight caves can still deploy in place.
        float clear = 0f;
        Vector2 size = Projectile.Size;
        float limit = Terminal == null ? SkyArrivalHeight : 640f;
        for (float height = 8f; height <= limit; height += 8f)
        {
            Vector2 candidate = transitAnchor - Vector2.UnitY * gravity * height - size * .5f;
            if (candidate.Y < 16f || Collision.SolidCollision(candidate, Projectile.width, Projectile.height))
                break;
            clear = height;
        }
        return clear;
    }

    private void LandingMotes(float gravity)
    {
        var feet = Projectile.Center + Vector2.UnitY * (Projectile.height * .42f * gravity);
        for (int i = 0; i < 7; i++)
        {
            float side = i - 3f;
            var haze = Dust.NewDustPerfect(feet + new Vector2(side * 2f, 0f), DustID.Cloud,
                new Vector2(side * .62f, -gravity * Main.rand.NextFloat(.22f, .82f)),
                130, new Color(173, 203, 224), .56f + Main.rand.NextFloat(.28f));
            haze.noGravity = true;
        }
    }

    private void TransitMotes(bool leaving, float gravity, float progress)
    {
        int age = leaving ? DepartureTicks - (int)Projectile.ai[2] : ArrivalTicks + (int)Projectile.ai[2];
        if (age % 3 != 0 || progress > .92f) return;
        // The sparks peel away from the actual actor and disperse, rather than describing a geometric glyph.
        Color tint = leaving ? new Color(165, 147, 229) : new Color(143, 205, 243);
        float intensity = 1f - MathF.Abs(progress * 2f - 1f);
        Vector2 point = Projectile.Center + Main.rand.NextVector2Circular(10f, 13f);
        Vector2 drift = new Vector2(Main.rand.NextFloat(-.8f, .8f), -gravity * (leaving ? 1.6f : .85f));
        var spark = Dust.NewDustPerfect(point, DustID.TintableDustLighted, drift, 95, tint, .52f + intensity * .37f);
        spark.noGravity = true;
        if (age % 6 == 0)
        {
            var mist = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(8f, 11f),
                DustID.Smoke, drift * .38f, 156, tint, .55f + intensity * .27f);
            mist.noGravity = true;
        }
        Lighting.AddLight(Projectile.Center, tint.ToVector3() * (.20f * intensity));
    }
}
