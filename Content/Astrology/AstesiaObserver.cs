using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Astrology;

public sealed partial class AstesiaObserver : ModPlayer
{
    internal StarProgress Progress;
    internal bool Synced;
    private StarProgress localRecord;
    internal static DamageClass Rogue { get; set; }
    private bool Active => Main.hardMode && Player.active && !Player.dead && !Player.ghost && Synced;
    internal bool Knows(StarPath path, int slot) => Active && Progress.Has(path, slot);

    public override void Initialize() { Progress = localRecord = default; Synced = false; }
    public override void SaveData(TagCompound tag) => tag["Astesia"] = AstesiaRecords.Serialize(localRecord);

    public override void LoadData(TagCompound tag)
    {
        if (tag.TryGet("Astesia", out TagCompound entry)) Progress = localRecord = AstesiaRecords.Deserialize(entry);
    }

    public override void OnEnterWorld()
    {
        ClearCombat();
        if (Main.netMode != NetmodeID.MultiplayerClient) { Progress = localRecord; Observe(); }
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        if (Main.netMode != NetmodeID.Server) return;
        Observe();
        // Remote records matter for sentry movement. The joining player must also
        // get their own server-owned record even if vanilla skips the sender.
        AstesiaRecords.Send(Player, -1, 0, toWho);
        if (toWho >= 0 && toWho != Player.whoAmI && newPlayer)
            AstesiaRecords.Send(Player, -1, 0, Player.whoAmI);
    }

    internal void CommitLocal() => localRecord = Progress;

    public override void PostUpdate()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && Main.GameUpdateCount % 60 == 0)
            if (Observe() && Main.netMode == NetmodeID.Server) AstesiaRecords.Send(Player, -1, 0);
        if (Active) UpdateCombat();
    }

    internal bool Observe()
    {
        bool first = !Synced;
        StarProgress before = Progress;
        var records = ModContent.GetInstance<AstesiaRecords>();
        if (Main.netMode == NetmodeID.Server) Progress = records.Get(Player);
        Progress.Vanilla |= AstesiaRecords.VanillaBosses();
        if (Main.netMode == NetmodeID.Server) records.Set(Player, Progress);
        if (Main.netMode == NetmodeID.SinglePlayer) CommitLocal();
        Synced = true;
        return first || before.Vanilla != Progress.Vanilla || before.Nodes != Progress.Nodes;
    }
}
