using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Projectiles.Guard.BladeRoutes;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// These six roster weapons have no native skill entries. Their squad abilities live on the
// deployed actor, never the item or the summoner. One shared recovery clock prevents cycling.
internal sealed record SquadArt(string Key, int Duration, int Recovery, float Damage, float Speed, bool Arts = false);

internal static class SquadArts
{
    private static readonly SquadArt Fang = new("FangRally", 360, 720, 1f, 1.35f);
    private static readonly SquadArt Texas = new("TexasRain", 300, 900, 1.3f, 1f, true);
    private static readonly SquadArt Orchid = new("OrchidSwift", 420, 840, 1f, 1.45f);
    private static readonly SquadArt Sundial = new("Sundial", 720, 900, 1.35f, 1f);
    private static readonly SquadArt Wolf = new("WolfSpirit", 480, 900, 1.4f, 1f, true);
    private static readonly SquadArt Midnight = new("MidnightArts", 480, 840, 1.35f, 1f, true);
    private static readonly SquadArt TexasAlter = new("TexasAlterRain", 300, 900, 1.3f, 1f, true);

    internal static SquadArt Find(int id, int skill) => (id, skill) switch
    {
        (1, 1) => Fang, (6, 1) => Texas, (7, 1) => Orchid,
        (25, 1) => Sundial, (25, 2) => Wolf, (26, 1) => Midnight, (50, 1) => TexasAlter,
        _ => null
    };

    internal static int Mask(int id) => Find(id, 1) == null ? 0 : Find(id, 2) == null ? 1 : 3;

    internal static void Start(Player fighter, SquadArt art)
    {
        if (art == Texas || art == TexasAlter)
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(fighter) || !npc.WithinRange(fighter.Center, 168f) ||
                    !Collision.CanHitLine(fighter.position, fighter.width, fighter.height, npc.position, npc.width, npc.height)) continue;
                OperatorStunNPC.TryApply(npc, 60);
                Flash(npc.Center, DustID.Electric);
            }
        Flash(fighter.MountedCenter, art.Arts ? DustID.PurpleTorch : DustID.GoldFlame);
    }

    private static void Flash(Vector2 point, int type)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 16; i++)
        {
            Vector2 ray = (i * MathHelper.TwoPi / 16).ToRotationVector2();
            Dust.NewDustPerfect(point + ray * 14, type, ray * 2f, Scale: 1.25f).noGravity = true;
        }
    }

    internal static void OnShot(Player fighter, SquadArt art, Projectile shot)
    {
        if (art != Wolf || shot.ModProjectile is not LapplandNoxShard) return;
        // One extra wolf bolt per actual native release. Never spawn from the second bolt.
        NPC second = null;
        float best = 270f * 270f;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.whoAmI == fighter.MinionAttackTargetNPC || !npc.CanBeChasedBy(fighter)) continue;
            float d = npc.DistanceSQ(fighter.Center);
            if (d > best || !Collision.CanHitLine(shot.Center, 1, 1, npc.position, npc.width, npc.height)) continue;
            second = npc;
            best = d;
        }
        if (second == null) return;
        Vector2 aim = (second.Center - shot.Center).SafeNormalize(Vector2.UnitX * fighter.direction);
        int i = Projectile.NewProjectile(shot.GetSource_FromThis(), shot.Center, aim * shot.velocity.Length(),
            shot.type, shot.damage, shot.knockBack, shot.owner, 5);
        if (Main.projectile.IndexInRange(i)) Main.projectile[i].CritChance = shot.CritChance;
    }
}
