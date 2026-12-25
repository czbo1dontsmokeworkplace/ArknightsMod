using System;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Capture;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

// The final background layer is behind both NPC draw passes and solid tiles.
public sealed class FurnaceNight : ModSystem
{
    private const string Key = "ArknightsMod:FurnaceNight";
    private Firmament sky;
    private Asset<Effect> night;
    private Texture2D noise;
    private float intensity, phase, flare;
    internal float Intensity => intensity;

    public override void Load()
    {
        if (Main.dedServ) return;
        night = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/FurnaceNight", AssetRequestMode.ImmediateLoad);
        SkyManager.Instance[Key] = sky = new Firmament(this);
    }

    public override void PostUpdateEverything()
    {
        if (Main.dedServ) return;
        int slot = NPC.FindFirstNPC(ModContent.NPCType<FurnaceAmiya>());
        NPC boss = slot < 0 ? null : Main.npc[slot];
        bool present = !Main.gameMenu && Main.LocalPlayer is { active: true, dead: false } player &&
            boss?.ModNPC is FurnaceAmiya { ShowSky: true } && player.DistanceSQ(boss.Center) < 3600f * 3600f;
        ModContent.GetInstance<FinaleArt>().Advance(present ? (FurnaceAmiya)boss.ModNPC : null);
        intensity = Math.Clamp(intensity + (present ? 1f / 58 : -1f / 48), 0, 1);
        if (intensity <= 0) { ClearSky(); return; }
        if (!sky.IsActive()) SkyManager.Instance.Activate(Key, Main.LocalPlayer.Center);
        if (present)
        {
            phase = MathHelper.Lerp(phase, boss.ai[2], .026f);
            flare = MathHelper.Lerp(flare, ((FurnaceAmiya)boss.ModNPC).OpeningCrown ? 1 : 0, .07f);
        }
    }

    private sealed class Firmament(FurnaceNight scene) : CustomSky
    {
        private bool active;
        public override void Activate(Vector2 position, params object[] args) => active = true;
        public override void Deactivate(params object[] args) => active = false;
        public override bool IsActive() => active;
        public override float GetCloudAlpha() => 1f - scene.intensity;
        public override void Reset() => active = false;
        public override void Update(GameTime time) { }
        public override void Draw(SpriteBatch batch, float minDepth, float maxDepth)
        {
            if (!active || minDepth >= 0 || maxDepth < 0 || Main.gameMenu || CaptureManager.Instance.IsCapturing) return;
            scene.DrawStars(batch);
        }
    }

    private void DrawStars(SpriteBatch batch)
    {
        if (noise == null || noise.IsDisposed) noise = SkyNoise.Create(batch.GraphicsDevice);
        int w = Main.screenWidth, h = Math.Max(1, Main.screenHeight);
        Effect fx = night.Value;
        fx.Parameters["Scene"].SetValue(new Vector4(w / (float)h, Main.GlobalTimeWrappedHourly,
            MathHelper.SmoothStep(0, 1, intensity), phase));
        fx.Parameters["Drift"].SetValue(new Vector4(Main.screenPosition * .000021f, 1f / h, flare));
        var matrix = Main.CurrentFrameFlags.Hacks.CurrentBackgroundMatrixForCreditsRoll;
        batch.End();
        try
        {
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearWrap,
                DepthStencilState.None, RasterizerState.CullNone, fx, Matrix.Identity);
            try { batch.Draw(noise, new Rectangle(0, 0, w, h), Color.White); }
            finally { batch.End(); }
        }
        finally
        {
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, Main.Rasterizer, null, matrix);
        }
    }

    private void ClearSky()
    {
        if (sky?.IsActive() == true) SkyManager.Instance.Deactivate(Key);
        intensity = phase = flare = 0;
    }
    public override void OnWorldUnload() => ClearSky();
    public override void Unload()
    {
        ClearSky();
        sky = null;
        var map = noise;
        noise = null;
        night = null;
        if (map != null) Main.QueueMainThreadAction(map.Dispose);
    }
}
