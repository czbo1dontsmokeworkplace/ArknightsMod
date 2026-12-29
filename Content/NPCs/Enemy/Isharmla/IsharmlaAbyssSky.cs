using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Capture;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

internal sealed class IsharmlaAbyssSky : CustomSky
{
    internal const string Key = "ArknightsMod:IsharmlaAbyssSky";
    private Texture2D noise;
    private Effect sky;
    private bool active, failed;
    private float opacity, horizon = .33f, target, tension, blackoutStrength, dusk;
    internal float Target { set => target = value; }

    public override void Activate(Vector2 position, params object[] args) => active = true;
    public override void Deactivate(params object[] args) => active = false;
    public override bool IsActive() => active || opacity > .005f;
    public override float GetCloudAlpha() => 1f - opacity;
    public override void Reset()
    {
        active = false;
        opacity = target = tension = blackoutStrength = dusk = 0f;
        horizon = .33f;
    }

    internal void SetArena(float waterLine, float energy, float blackout, float twilight)
    {
        horizon = MathHelper.Lerp(horizon, Math.Clamp(waterLine, .18f, .66f), .09f);
        tension = MathHelper.Lerp(tension, Math.Clamp(energy, 0f, 1f), .075f);
        blackoutStrength = blackout;
        dusk = twilight;
    }

    public override void Update(GameTime gameTime)
    {
        float goal = active && !Main.gameMenu ? target : 0f;
        opacity = MathHelper.Lerp(opacity, goal, goal > opacity ? .055f : .062f);
        if (Math.Abs(goal - opacity) < .001f) opacity = goal;
    }

    public override void Draw(SpriteBatch batch, float minDepth, float maxDepth)
    {
        if (opacity <= .005f || failed || minDepth >= 0 || maxDepth < 0 || CaptureManager.Instance.IsCapturing) return;
        var mod = ModContent.GetInstance<IsharmlaScreen>().Mod;
        var matrix = Main.CurrentFrameFlags.Hacks.CurrentBackgroundMatrixForCreditsRoll;
        batch.End();
        try
        {
            GraphicsDevice device = batch.GraphicsDevice;
            sky ??= new Effect(device, mod.GetFileBytes("Assets/Effects/IsharmlaAbyss.fxc"));
            noise ??= SkyNoise.Create(device);
            int w = Main.screenWidth, h = Math.Max(Main.screenHeight, 1);
            sky.Parameters["View"].SetValue(new Vector4(w / (float)h, Main.GlobalTimeWrappedHourly,
                horizon, Main.screenPosition.X * .000019f));
            sky.Parameters["Dusk"].SetValue(dusk);
            sky.Parameters["Mood"].SetValue(new Vector4(tension, blackoutStrength, opacity, Main.screenPosition.Y * .000013f));
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearWrap,
                DepthStencilState.None, RasterizerState.CullNone, sky, Matrix.Identity);
            batch.Draw(noise, new Rectangle(0, 0, w, h), Color.White);
            batch.End();
        }
        catch (Exception ex)
        {
            failed = true;
            mod.Logger.Warn("Unable to draw the Isharmla ocean sky.", ex);
        }
        finally
        {
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, Main.Rasterizer, null, matrix);
        }
    }

    internal void Release()
    {
        Reset();
        var map = noise;
        var material = sky;
        noise = null;
        sky = null;
        Main.QueueMainThreadAction(() => { map?.Dispose(); material?.Dispose(); });
    }
}
