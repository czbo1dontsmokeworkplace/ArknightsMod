using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaScreen : ModSystem
{
    private const string Key = "ArknightsMod:IsharmlaOceanPressure";
    private const int DarkenTicks = 24, RestoreTicks = 72;
    private int netBlend;
    private float blackout;
    private Vector2 focus;
    private float seaLevel;
    private IsharmlaAbyssSky abyssSky;
    private bool skyActive;

    // Leviathan in Calamity ramps its sky over its 180-tick spawn animation.
    // Begin our shallower ramp two seconds before the model rises and finish at emergence.
    internal static float ArrivalIntensity(TideStage stage, int remaining, bool dragonSummoned)
    {
        if (stage == TideStage.Cantor) return .10f;
        if (stage == TideStage.Finale) return .72f;
        if (stage == TideStage.Leviathan && remaining > 0)
            return MathHelper.Lerp(.10f, .72f, IsharmlaRules.Smooth((180f - remaining) / 180f));
        return dragonSummoned ? .72f : .10f;
    }

    internal static float ArrivalShake { get; private set; }

    // The head spawns underwater. Keep the rumble going through the dive
    // and peak at the first splash, not at NPC creation or on repeat leaps.
    private static float FirstBreachShake(Isharmla boss, IsharmlaDragon dragon)
    {
        const int breach = IsharmlaDragon.SurfaceBreachTick;
        if (boss.Stage != TideStage.Leviathan || boss.MissingPlayers != 0) return 0f;
        int clock;
        if (boss.Transition > 0)
            clock = -boss.Transition;
        else if (boss.Timer <= breach + 78 && dragon is { Pattern: (int)TideMotion.Breach })
            clock = dragon.LocalTimer;
        else
            return 0f;

        // 3.75 s of buildup, then the crest recedes to a low rumble and settles.
        int t = clock - breach;
        if (t <= -225 || t >= 78) return 0f;
        float rumble = 6f * MathF.Pow(Math.Clamp((t + 225) / 110f, 0f, 1f), .3f);
        float surge = 10f * IsharmlaRules.Smooth((t + 105) / 105f);
        if (t > 0)
        {
            surge *= 1f - IsharmlaRules.Smooth(t / 45f);
            rumble *= 1f - Math.Clamp((t - 45) / 33f, 0f, 1f);
        }
        return rumble + surge;
    }

    public override void Load()
    {
        if (Main.dedServ) return;
        var effect = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/IsharmlaScreen", AssetRequestMode.ImmediateLoad);
        Filters.Scene[Key] = new Filter(new ScreenShaderData(new Ref<Effect>(effect.Value), "OceanPressure").UseOpacity(0),
            EffectPriority.High);
        Filters.Scene[Key].Load();
        abyssSky = new IsharmlaAbyssSky();
        SkyManager.Instance[IsharmlaAbyssSky.Key] = abyssSky;
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ) return;
        ArrivalShake = 0f;
        var filter = Filters.Scene[Key];
        if (filter == null) return;
        var boss = IsharmlaWorld.ActiveBoss();
        bool finale = boss is { Stage: TideStage.Finale } && IsharmlaFinale.For(Main.LocalPlayer) == boss;
        float dusk = finale ? IsharmlaRules.Smooth(IsharmlaFinale.Elapsed(boss) / (float)IsharmlaFinale.DissolveTicks) : 0f;
        bool present = !Main.gameMenu && Main.LocalPlayer.active && !Main.LocalPlayer.dead &&
            boss is { Initialized: true } && (boss.Stage != TideStage.Finale || finale);
        bool net = present && boss.CovenantNetActive;
        // Both layers sample the same smooth fade. Reversing mid-transition keeps
        // the current exposure instead of restarting from black or full daylight.
        netBlend = Math.Clamp(netBlend + (net ? RestoreTicks / DarkenTicks : -1), 0, RestoreTicks);
        blackout = IsharmlaRules.Smooth(netBlend / (float)RestoreTicks);
        float target = 0f, desiredPulse = 0f;
        if (present)
        {
            var dragon = boss.Dragon;
            Vector2 encounter = net || finale ? Main.LocalPlayer.Center : dragon?.NPC.Center ?? boss.NPC.Center;
            float proximity = 1f - IsharmlaRules.Smooth((Vector2.Distance(Main.LocalPlayer.Center, encounter) - 3000f) / 2900f);
            ArrivalShake = FirstBreachShake(boss, dragon) * proximity;
            target = ArrivalIntensity(boss.Stage, boss.Transition, boss.DragonSummoned) * proximity;
            desiredPulse = target > .10f ? MathHelper.Lerp(.22f, .92f, Math.Clamp((target - .10f) / .62f, 0f, 1f)) : .22f;
            if (!skyActive || focus == Vector2.Zero) focus = encounter;
            Vector2 waveCenter = net ? boss.PhraseAnchor : encounter;
            focus = Vector2.Lerp(focus, waveCenter, .075f);
            seaLevel = boss.Anchor.Y;
        }

        Vector2 resolution = new(Math.Max(1, Main.screenWidth), Math.Max(1, Main.screenHeight));
        Matrix zoom = Main.GameViewMatrix.ZoomMatrix;
        float surface = Vector2.Transform(new Vector2(0, seaLevel - Main.screenPosition.Y), zoom).Y / resolution.Y;
        if (abyssSky != null)
        {
            // Preserve the ocean through the final act, including a direct retry.
            float sea = present && target > .025f ? Math.Clamp(target / .10f, 0f, 1f) : 0f;
            abyssSky.Target = Math.Max(sea, blackout);
            bool dragonAct = sea > 0f || blackout > .001f;
            float energy = present && (boss.CovenantNetActive || boss.Stage == TideStage.LastTide) ? .84f : desiredPulse * .54f;
            abyssSky.SetArena(surface, energy, blackout, dusk);
            if (dragonAct != skyActive)
            {
                if (dragonAct) SkyManager.Instance.Activate(IsharmlaAbyssSky.Key, focus);
                else SkyManager.Instance.Deactivate(IsharmlaAbyssSky.Key);
                skyActive = dragonAct;
            }
        }

        // Keep the silhouettes and warnings legible over the darker sea.
        float shade = Math.Max(blackout, dusk * .56f);
        filter.GetShader().UseOpacity(shade);
        if (shade <= 0f)
        {
            if (filter.IsActive()) filter.Deactivate();
            return;
        }
        if (present && !filter.IsActive()) Filters.Scene.Activate(Key, focus);
    }

    internal static float SeaLipY => Main.screenPosition.Y + Main.screenHeight * (.5f + .38f / Main.GameViewMatrix.Zoom.Y);

    // A hidden boss can be outside the viewport. Its NPC draw hook may be culled.
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.LocalPlayer.dead ||
            IsharmlaWorld.ActiveBoss() is not { Initialized: true } boss ||
            Main.LocalPlayer.DistanceSQ(boss.NPC.Center) > 5800 * 5800) return;
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        Vector2 extent = new Vector2(Main.screenWidth, Main.screenHeight) / Main.GameViewMatrix.Zoom;
        Vector2 center = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * .5f;
        float height = extent.Y * .24f;
        float alpha = boss.Stage == TideStage.Finale ? 1f - .76f *
            IsharmlaRules.Smooth(IsharmlaFinale.Elapsed(boss) / (float)IsharmlaFinale.DissolveTicks) : 1f;
        IsharmlaVisuals.DrawField(new Vector2(center.X, SeaLipY + height * .18f),
            new Vector2(extent.X + 32, height), 0, Color.White * alpha, "SeaLip");
        Main.spriteBatch.End();
    }

    private void Reset()
    {
        netBlend = 0;
        ArrivalShake = blackout = seaLevel = 0;
        focus = Vector2.Zero;
        if (skyActive) SkyManager.Instance.Deactivate(IsharmlaAbyssSky.Key);
        skyActive = false;
        abyssSky?.Reset();
        if (!Main.dedServ && Filters.Scene[Key] is { } filter)
        {
            filter.GetShader().UseOpacity(0);
            if (filter.IsActive()) filter.Deactivate();
        }
    }
    public override void OnWorldUnload() => Reset();
    public override void Unload()
    {
        Reset();
        IsharmlaHumanShield.Release();
        IsharmlaTidalBeam.Release();
        abyssSky?.Release();
        abyssSky = null;
    }
}
