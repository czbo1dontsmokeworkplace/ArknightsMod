using System;
using ArknightsMod.Common.Particle;
using ArknightsMod.Common.Particle.T;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

// SupernovaBomb's flight-only composition: offset copies of the actual item,
// short sprite afterimages and detached points/sparks. The three spinning items
// additionally carry Subsuming Vortex's historical-path streak trail.
internal static class MedicSpriteFlightVisuals
{
    internal static bool Handles(int id) => id is 0 or 1 or 3 or 9 or 16;
    internal static bool Spins(int id) => id is 0 or 1 or 3;
    // Age is measured in real frames and is already synchronized by MedicArt.
    // Keep the projectile's logical rotation/trajectory independent of this spin.
    internal static float SpriteRotation(int id,float age,float direction) => Spins(id)
        ? age*.22f
        : direction+(id==16?MathHelper.PiOver2:0);
    internal static string SpritePath(int id) => id switch
    {
        0 => "ArknightsMod/Content/Projectiles/Medic/Arts/AnselHealingArt",
        1 => "ArknightsMod/Content/Projectiles/Medic/Arts/MyrrhHealingArt",
        3 => "ArknightsMod/Content/Projectiles/Medic/Arts/SilenceHealingArt",
        9 => "ArknightsMod/Content/Projectiles/Medic/Arts/LumenHealingArt",
        _ => "Terraria/Images/Projectile_1"
    };

    internal static void Draw(MedicArt art,float opacity)
{ if (Main.dedServ) return; var q = art.Projectile; string path = SpritePath(art.ProfileId); var texture = ModContent.Request<Texture2D>(path).Value; Main.EntitySpriteDraw(texture, q.Center - Main.screenPosition, null, Color.White * opacity, SpriteRotation(art.ProfileId, art.Age, q.rotation), texture.Size() * .5f, Vector2.One, SpriteEffects.None); }

    internal static void Flight(MedicArt art,Vector2 previous)
{ if (Main.rand.NextBool(5)) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(art.Projectile.Center, art.Profile.Body, 1); }

    internal static void Muzzle(Vector2 position,Vector2 direction)
    {
        if (!Terraria.Main.dedServ)
            Terraria.Dust.NewDustPerfect(position, Terraria.ID.DustID.MagicMirror, null, 100, default, 0.85f);
    }
}
