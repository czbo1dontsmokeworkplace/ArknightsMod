using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaHazard
{
    // A pending player contact is consumed on the next tick. This gives Terraria
    // the normal damage frame, including local immunity and dodge checks. Server
    // overlap detection also works when only the victim receives OnHitPlayer.
    private bool touchPending;
    private bool rooted;

    private void AdvanceReefSpine(Isharmla boss)
    {
        if (touchPending) { RootSpine(boss); return; }
        Direction.Y = Math.Min(12, Direction.Y + .094f);
        Vector2 step = Collision.TileCollision(Projectile.position, Direction, Projectile.width, Projectile.height,
            fallThrough: false, fall2: false);
        // Solid-top tiles normally allow a shot from below to pass. Treat the top
        // surface as a two-sided anchoring plane, even for a horizontal throw.
        Vector2 next = Projectile.position + step;
        bool stop = step != Direction;
        int left = Math.Max(1, (int)(next.X / 16));
        int right = Math.Min(Main.maxTilesX - 2, (int)((next.X + Projectile.width - .01f) / 16));
        int top = Math.Max(1, (int)(next.Y / 16));
        int bottom = Math.Min(Main.maxTilesY - 2, (int)((next.Y + Projectile.height) / 16));
        for (int x = left; !stop && x <= right; x++)
            for (int y = top; y <= bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                if (!tile.HasUnactuatedTile || !Main.tileSolidTop[tile.TileType] || tile.TileFrameY != 0 ||
                    next.Y > y * 16 + 2) continue;
                if (Projectile.position.Y >= y * 16) next.Y = y * 16 + 2;
                else if (Projectile.Bottom.Y <= y * 16) next.Y = y * 16 - Projectile.height;
                stop = true;
                break;
            }
        Projectile.position = next;
        if (!boss.Authority) return;
        if (stop) { RootSpine(boss); return; }
        foreach (Player player in Main.ActivePlayers)
            if (Isharmla.IsCombatTarget(player) && Projectile.Hitbox.Intersects(player.Hitbox))
            {
                touchPending = true;
                break;
            }
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        if (Kind != TideShot.ReefSpine) return;
        IsharmlaReefBrood.Corrode(target, Projectile.damage, .5f);
        if (Boss is { Authority: true } boss) RootSpine(boss);
    }

    private void RootSpine(Isharmla boss)
    {
        if (!boss.Authority || rooted || !Projectile.active) return;
        rooted = true;
        Vector2 at = Projectile.Center;
        Projectile.Kill();
        if (boss.Cleaning || boss.Stage == TideStage.Finale) return;
        int count = 0;
        foreach (NPC n in Main.ActiveNPCs)
            if (n.ModNPC is IsharmlaReefBrood brood && brood.OwnerIndex == OwnerIndex && brood.Encounter == Encounter)
                count++;
        // Separate cap so broodlings cannot crowd out the choreography of the shoal.
        if (count >= 12) return;
        int slot = NPC.NewNPC(boss.NPC.GetSource_FromAI(), (int)at.X, (int)at.Y, ModContent.NPCType<IsharmlaReefBrood>());
        if ((uint)slot >= Main.maxNPCs) return;
        var creature = (IsharmlaReefBrood)Main.npc[slot].ModNPC;
        creature.Bind(boss, 3, at, Vector2.Zero);
        creature.NPC.netUpdate = true;
    }
}
