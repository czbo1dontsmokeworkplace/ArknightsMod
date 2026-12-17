using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.Graphics.Shaders;
using ReLogic.Content;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class Isharmla
{
    public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox)
    {
        npcHitbox = IsharmlaHumanShield.ContactHitbox(NPC.Center);
        // Only the original body can inflict contact damage. Damage and
        // cooldown slots are untouched; the NPC defaults remain the hurtbox.
        return false;
    }
}

internal static class IsharmlaHumanShield
{
    internal const int BodyWidth = 82, BodyHeight = 92;
    internal const int HurtWidth = 112, HurtHeight = 124;
    private const string Surface = "CalamityMod/NPCs/SupremeCalamitas/ForcefieldTexture";
    private static Effect standalone;
    internal static void Release() => standalone = null;

    internal static Rectangle ContactHitbox(Vector2 center) => Utils.CenteredRectangle(center, new Vector2(BodyWidth, BodyHeight));

    internal static void Draw(SpriteBatch batch, Isharmla human, Vector2 screen)
    {
        if (Main.dedServ || Main.gameMenu || !human.Initialized) return;
        float opacity = human.Stage == TideStage.Finale ? IsharmlaRules.FinaleOpacity(human.Timer, human.Transition) : 1f;
        if ((human.Stage is TideStage.Covenant or TideStage.LastTide) && human.Dragon is { } mount)
            opacity *= mount.Visibility;
        if (opacity < .006f) return;
        var device = batch.GraphicsDevice;
        bool native = GameShaders.Misc.TryGetValue("CalamityMod:SupremeShield", out MiscShaderData shader)
            && ModContent.HasAsset(Surface);
        Texture2D texture = native
            ? ModContent.Request<Texture2D>(Surface, AssetRequestMode.ImmediateLoad).Value
            : Main.Assets.Request<Texture2D>("Images/Misc/Perlin", AssetRequestMode.ImmediateLoad).Value;
        if (!native)
        {
            standalone ??= ModContent.Request<Effect>("ArknightsMod/Assets/Effects/IsharmlaHumanShield",
                AssetRequestMode.ImmediateLoad).Value;
            standalone.Parameters["uTime"].SetValue(IsharmlaVisuals.Clock);
        }
        batch.End();
        Texture prior = device.Textures[1];
        SamplerState sampler = device.SamplerStates[1];
        batch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
            DepthStencilState.None, RasterizerState.CullNone, native ? null : standalone, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            if (native)
            {
                shader.UseImage1("Images/Misc/Perlin").UseColor(new Color(12, 48, 194))
                    .UseSecondaryColor(new Color(36, 206, 255)).UseSaturation(1).UseOpacity(.65f * opacity).Apply();
            }
            float diameter = native ? 220f : 198f;
            batch.Draw(texture, human.NPC.Center - screen, null, Color.White * opacity, 0f,
                texture.Size() * .5f, new Vector2(diameter) / texture.Size(), SpriteEffects.None, 0f);
        }
        finally
        {
            device.Textures[1] = prior;
            device.SamplerStates[1] = sampler;
            IsharmlaVisuals.SetDragonSampling(batch, SamplerState.LinearClamp);
        }
    }
}
