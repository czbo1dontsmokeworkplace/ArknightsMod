using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto;

internal static class DuoEncounter
{
    // Temporarily withdrawn from the live encounter roster; old downed flags remain intact.
    internal static bool Enabled => false;
    private static int nextToken;
    internal static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    internal static bool Alive(Player p) => p != null && p.active && !p.dead && !p.ghost;

    internal static Faust Owner(float slot, float token)
    {
        int index = (int)slot - 1;
        return index >= 0 && index < Main.maxNPCs && Main.npc[index].active &&
            Main.npc[index].ModNPC is Faust f && f.NPC.ai[3] == token && token > 0 ? f : null;
    }
    internal static Mephisto Partner(Faust f)
    {
        if (f == null) return null;
        int index = (int)f.NPC.ai[0] - 1;
        return index >= 0 && index < Main.maxNPCs && Main.npc[index].active &&
            Main.npc[index].ModNPC is Mephisto m && m.NPC.ai[3] == f.NPC.ai[3] ? m : null;
    }
    internal static bool TryGround(Vector2 wanted, int width, int height, out Vector2 center)
    {
        wanted.X = MathHelper.Clamp(wanted.X, 160, Main.maxTilesX * 16 - 160);
        wanted.Y = MathHelper.Clamp(wanted.Y, 160, Main.maxTilesY * 16 - 200);
        int x = (int)(wanted.X / 16), y = (int)(wanted.Y / 16);
        for (int offset = -6; offset <= 37; offset++)
        {
            int ty = y + offset;
            if (!WorldGen.InWorld(x, ty, 10) || !WorldGen.SolidTile(x, ty)) continue;
            Vector2 point = new(wanted.X, ty * 16 - height * .5f - 2);
            Vector2 corner = point - new Vector2(width, height) * .5f;
            if (Collision.SolidCollision(corner, width, height) || Collision.WetCollision(corner, width, height)) continue;
            center = point;
            return true;
        }
        center = default;
        return false;
    }

    private static bool FindStage(Player target, out Vector2 leader, out Vector2 sniper)
    {
        leader = sniper = default;
        foreach (int side in new[] { 1, -1 })
        foreach (int range in new[] { 258, 196, 320, 140 })
        {
            if (!TryGround(target.Center + new Vector2(side * range, 0), 32, 52, out leader) ||
                Math.Abs(leader.Y - target.Center.Y) > 310) continue;
            foreach (int approach in new[] { 640, 490, 780, 380 })
            {
                if (TryGround(target.Center - new Vector2(side * approach, 26), 32, 52, out sniper) &&
                    Math.Abs(sniper.Y - target.Center.Y) < 480f && sniper.Distance(leader) > 260f)
                    return true;
            }
        }
        return false;
    }

    internal static bool CanStage(Player player) => Enabled && Alive(player) && FindStage(player, out _, out _);

    internal static void Initialize(NPC seed)
    {
        if (!Enabled || !Authority || seed.ai[3] != 0) return;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.whoAmI != seed.whoAmI && npc.ModNPC is Faust or Mephisto)
            { Remove(seed); return; }
        seed.TargetClosest();
        if ((uint)seed.target >= (uint)Main.maxPlayers || !Alive(Main.player[seed.target]) ||
            !FindStage(Main.player[seed.target], out Vector2 leader, out Vector2 sniper))
        { Remove(seed); return; }

        int token = nextToken = nextToken % 8000000 + 1;
        seed.ai[3] = token;
        int partnerType = seed.ModNPC is Faust ? ModContent.NPCType<Mephisto>() : ModContent.NPCType<Faust>();
        int index = NPC.NewNPC(seed.GetSource_FromAI(), (int)seed.Center.X, (int)seed.Center.Y, partnerType,
            ai0: seed.whoAmI + 1, ai3: token);
        if ((uint)index >= (uint)Main.maxNPCs) { Remove(seed); return; }

        NPC other = Main.npc[index]; seed.ai[0] = index + 1;
        Faust faust = (seed.ModNPC as Faust) ?? (Faust)other.ModNPC;
        Mephisto mephisto = (seed.ModNPC as Mephisto) ?? (Mephisto)other.ModNPC;
        mephisto.NPC.Center = leader;
        faust.Arena = Main.player[seed.target].Center;
        faust.Aim = faust.Arena;
        faust.NPC.Center = sniper;
        faust.NPC.direction = faust.NPC.spriteDirection = sniper.X < faust.Arena.X ? 1 : -1;
        faust.NPC.ai[2] = -40;
        faust.NPC.dontTakeDamage = true;
        seed.netUpdate = other.netUpdate = true;
        for (int i = 0; i < 4; i++)
            SpawnSupport(faust, i < 2 ? ModContent.NPCType<ReunionCrusher>() : ModContent.NPCType<ReunionCaster>(),
                mephisto.NPC.Center + new Vector2((i - 1.5f) * 76f, 0));
    }

    internal static bool IsSupport(NPC npc, Faust f) => f != null && npc.active &&
        npc.ModNPC is ReunionSupport && npc.ai[0] == f.NPC.whoAmI + 1 && npc.ai[1] == f.NPC.ai[3];
    internal static bool SpawnSupport(Faust f, int type, Vector2 position)
    {
        if (!Authority || f.NPC.ai[3] == 0) return false;
        int total = 0, sameType = 0;
        int cap = type == ModContent.NPCType<ReunionBallista>() ? DuoRules.BallistaCap : 2;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!IsSupport(npc, f)) continue;
            total++;
            if (npc.type == type) sameType++;
        }
        if (total >= DuoRules.SupportCap || sameType >= cap ||
            !TryGround(position, 34, 50, out Vector2 point)) return false;
        for (int p = 0; p < Main.maxPlayers; p++)
            if (f.InArena(Main.player[p]) && Main.player[p].Distance(point) < 85f) return false;
        foreach (NPC npc in Main.ActiveNPCs)
            if (IsSupport(npc, f) && npc.Distance(point) < 46f) return false;
        int i = NPC.NewNPC(f.NPC.GetSource_FromAI(), (int)point.X, (int)point.Y, type,
            ai0: f.NPC.whoAmI + 1, ai1: f.NPC.ai[3]);
        if ((uint)i >= (uint)Main.maxNPCs) return false;
        Main.npc[i].Center = point;
        Main.npc[i].ai[2] = sameType * 44;
        Main.npc[i].netUpdate = true;
        return true;
    }

    internal static int Turrets(Faust f)
    {
        int count = 0;
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is ReunionBallista && IsSupport(npc, f)) count++;
        return count;
    }
    internal static bool HealTarget(NPC n, NPC healer) =>
        n.active && !n.friendly && !n.dontTakeDamage && n.life > 0 && n.life < n.lifeMax &&
        n.Distance(healer.Center) < 780 && n.ModNPC is ReunionSupport && n.ModNPC is not ReunionBallista &&
        n.ai[0] == healer.ai[0] && n.ai[1] == healer.ai[3];

    internal static void Walk(NPC npc, Vector2 destination, float speed)
    {
        float dx = destination.X - npc.Center.X;
        if (Math.Abs(dx) > 7) npc.direction = npc.spriteDirection = dx < 0 ? -1 : 1;
        npc.velocity.X = MathHelper.Lerp(npc.velocity.X, Math.Abs(dx) > 36 ? Math.Sign(dx) * speed : 0, .09f);
        if (npc.collideY && (npc.collideX || (destination.Y < npc.Center.Y - 110 && Math.Abs(dx) < 210)))
            npc.velocity.Y = -6.4f;
    }
    internal static void Remove(NPC npc)
    {
        if (!Authority) return;
        npc.active = false;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, npc.whoAmI);
    }
    internal static void ClearSupport(Faust f)
    {
        if (!Authority) return;
        foreach (NPC npc in Main.ActiveNPCs)
            if (IsSupport(npc, f)) Remove(npc);
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is DuoProjectile && p.ai[0] == f.NPC.whoAmI + 1 && p.ai[1] == f.NPC.ai[3]) p.Kill();
    }
    internal static void Cleanup(Faust f)
    {
        if (!Authority) return;
        ClearSupport(f);
        if (Partner(f) is Mephisto m) Remove(m.NPC);
    }
}
