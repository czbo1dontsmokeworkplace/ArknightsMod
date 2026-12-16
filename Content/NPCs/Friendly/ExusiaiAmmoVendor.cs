using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

[AutoloadHead]
public sealed partial class ExusiaiAmmoVendor : OperatorVendor
{
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type]=22;
        NPCID.Sets.ExtraFramesCount[Type]=6;
        NPCID.Sets.AttackFrameCount[Type]=1;
        NPCID.Sets.AttackType[Type]=-1;
    }

    public override void SetDefaults()
    {
        NPC.townNPC=NPC.friendly=true;
        NPC.width=18;
        NPC.height=40;
        NPC.aiStyle=NPCAIStyleID.Passive;
        NPC.lifeMax=250;
        NPC.defense=15;
        NPC.knockBackResist=.5f;
        NPC.HitSound=SoundID.NPCHit1;
        NPC.DeathSound=SoundID.NPCDeath1;
        AnimationType=NPCID.Guide;
    }

    public override bool CanTownNPCSpawn(int numTownNPCs) => !NPC.AnyNPCs(Type);
    public override bool CanGoToStatue(bool queen) => queen;
    public override List<string> SetNPCNameList() => [];
    public override void SetBestiary(BestiaryDatabase database,BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement(this.GetLocalizationKey("Bestiary")));
    public override string GetChat() => OperatorSmallTalk.Pick(this, this.GetLocalizedValue("Chat"));

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        // The town sheet includes a gun even in its walk cycle. Keep only the
        // head, halo and wings. OperatorTownWeaponAction draws the defense weapon.
        const string armor = "ArknightsMod/Content/Items/Armor/Sniper/Exusiai/Exusiai";
        Texture2D body = ModContent.Request<Texture2D>(armor + "Body_Body").Value;
        Texture2D legs = ModContent.Request<Texture2D>(armor + "Legs_Legs").Value;
        Texture2D town = TextureAssets.Npc[Type].Value;
        int frame = NPC.frame.Y / 56;
        int stride = NPC.velocity.Y != 0f ? 5 : frame is >= 1 and <= 14 ? frame + 5 : 0;
        int bob = stride is >= 7 and <= 9 or >= 14 and <= 16 ? -2 : 0;
        Vector2 feet = (NPC.Bottom - screenPos + new Vector2(0, NPC.gfxOffY + 2)).Floor();
        SpriteEffects outfitFlip = NPC.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        SpriteEffects townFlip = NPC.spriteDirection > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        void Layer(Texture2D texture, Rectangle source, int offset, SpriteEffects flip)
        {
            spriteBatch.Draw(texture, feet, source, drawColor, NPC.rotation,
                new Vector2(20, 56 - offset), NPC.scale, flip, 0f);
        }

        Layer(legs, new Rectangle(0, stride * 56, 40, 56), 0, outfitFlip);
        Layer(body, new Rectangle(80, 112, 40, 56), bob - 2, outfitFlip);
        Layer(body, new Rectangle(0, 112, 40, 56), bob - 2, outfitFlip);
        Layer(body, new Rectangle(80, 0, 40, 56), bob - 2, outfitFlip);
        Layer(town, new Rectangle(0, 0, 40, 31), bob, townFlip);
        return false;
    }
}
