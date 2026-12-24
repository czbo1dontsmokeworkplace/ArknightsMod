using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FurnaceFinale;

public sealed class PastGuidepost : ModNPC
{
    public override string Texture => "ArknightsMod/Content/NPCs/Enemy/FurnaceFinale/Textures/Furnace01";
    internal int Serial => (int)NPC.ai[1];
    public override void SetStaticDefaults()
    {
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });
    }
    public override void SetDefaults()
    {
        NPC.width = 46;
        NPC.height = 88;
        NPC.lifeMax = 520;
        NPC.defense = 16;
        NPC.damage = 0;
        NPC.knockBackResist = 0;
        NPC.noGravity = NPC.noTileCollide = NPC.lavaImmune = true;
        NPC.dontCountMe = NPC.netAlways = true;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath6;
    }

    internal void Dismiss()
    {
        NPC.active = false;
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void AI()
    {
        NPC.timeLeft = 300;
        if (NPC.ai[3] > 0) NPC.ai[3]--;
        if (Main.netMode != NetmodeID.MultiplayerClient &&
            FurnaceAmiya.Resolve((int)NPC.ai[0], Serial)?.InRelay != true) Dismiss();
    }

    public override void HitEffect(NPC.HitInfo hit)
    {
        if (NPC.life <= 0 && !Main.dedServ) FinaleArt.Splinters(NPC.Center, 18);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        FinaleArt.Beacon(NPC);
        return false;
    }
}
