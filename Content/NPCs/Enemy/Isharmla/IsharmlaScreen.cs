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
    private float strength, pulse;
    private Vector2 focus;
    private float seaLevel;

    // Leviathan in Calamity ramps its sky over its 180-tick spawn animation.
    // Begin our shallower ramp two seconds before the model rises and finish at emergence.
    internal static float ArrivalIntensity(TideStage stage, int remaining, bool dragonSummoned)
    {
        if (stage == TideStage.Cantor) return .10f;
        if (stage == TideStage.Finale) return 0f;
        if (stage == TideStage.Leviathan && remaining > 0)
            return MathHelper.Lerp(.10f, .72f, IsharmlaRules.Smooth((180f - remaining) / 180f));
        return dragonSummoned ? .72f : .10f;
    }

    public override void Load()
    {
        if (Main.dedServ) return;
        var effect = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/IsharmlaScreen", AssetRequestMode.ImmediateLoad);
        Filters.Scene[Key] = new Filter(new ScreenShaderData(new Ref<Effect>(effect.Value), "OceanPressure").UseOpacity(0),
            EffectPriority.High);
        Filters.Scene[Key].Load();
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ) return;
        var filter = Filters.Scene[Key];
        if (filter == null) return;
        var boss = IsharmlaWorld.ActiveBoss();
        bool present = !Main.gameMenu && Main.LocalPlayer.active && !Main.LocalPlayer.dead &&
            boss is { Initialized: true, Stage: not TideStage.Finale };
        float target = 0f, desiredPulse = 0f;
        if (present)
        {
            var dragon = boss.Dragon;
            Vector2 encounter = dragon?.NPC.Center ?? boss.Anchor;
            float proximity = 1f - IsharmlaRules.Smooth((Vector2.Distance(Main.LocalPlayer.Center, encounter) - 3000f) / 2900f);
            target = ArrivalIntensity(boss.Stage, boss.Transition, boss.DragonSummoned) * proximity;
            desiredPulse = target > .10f ? MathHelper.Lerp(.22f, .92f, Math.Clamp((target - .10f) / .62f, 0f, 1f)) : .22f;
            if (strength <= .001f || focus == Vector2.Zero) focus = encounter;
            Vector2 waveCenter = dragon is { Pattern: 6 } ? dragon.Aim : encounter;
            focus = Vector2.Lerp(focus, waveCenter, .075f);
            seaLevel = boss.Anchor.Y;
        }

        strength = MathHelper.Lerp(strength, target, target >= strength ? .045f : .036f);
        pulse = MathHelper.Lerp(pulse, desiredPulse, .072f);
        if (strength < .001f)
        {
            strength = 0f;
            if (filter.IsActive()) filter.Deactivate();
            return;
        }

        var shader = filter.GetShader();
        shader.UseOpacity(strength);
        Vector2 resolution = new(Math.Max(1, Main.screenWidth), Math.Max(1, Main.screenHeight));
        Matrix zoom = Main.GameViewMatrix.ZoomMatrix;
        Vector2 center = Vector2.Transform(focus - Main.screenPosition, zoom) / resolution;
        float surface = Vector2.Transform(new Vector2(0, seaLevel - Main.screenPosition.Y), zoom).Y / resolution.Y;
        shader.Shader.Parameters["WaveCenter"].SetValue(Vector2.Clamp(center, new Vector2(-.8f), new Vector2(1.8f)));
        shader.Shader.Parameters["Aspect"].SetValue(resolution.X / resolution.Y);
        shader.Shader.Parameters["Pulse"].SetValue(pulse);
        shader.Shader.Parameters["WaterLine"].SetValue(Math.Clamp(surface, -1f, 2f));
        if (present && !filter.IsActive()) Filters.Scene.Activate(Key, focus);
    }

    private void Reset()
    {
        strength = pulse = seaLevel = 0;
        focus = Vector2.Zero;
        if (!Main.dedServ && Filters.Scene[Key] is { } filter)
        {
            filter.GetShader().UseOpacity(0);
            if (filter.IsActive()) filter.Deactivate();
        }
    }
    public override void OnWorldUnload() => Reset();
    public override void Unload() => Reset();
}
