using System;
using ArknightsMod.Content.Items.Weapons.Medic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

internal static class MedicIdentityVisuals
{
    internal static Effect Material;
    private static readonly VertexPositionColorTexture[] Quad=new VertexPositionColorTexture[4];
    internal static void DrawGlyph(int id,Vector2 center,Vector2 size,float rotation,float time,Color body,Color core,float opacity)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, Math.Max(size.X, size.Y) * .65f, rotation, Terraria.ID.ProjectileID.MagicMissile, body * opacity); }
    internal static void RestoreSprites()
{ return; }
    internal static void MaterialSprites(Action draw)
{ draw(); }
    internal static void DrawBody(int id,Vector2 center,Vector2 size,float rotation,float time,Color body,Color core,float opacity)
{ global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.Sprite(center, Math.Max(size.X, size.Y) * .65f, rotation, Terraria.ID.ProjectileID.MagicMissile, body * opacity); }
    internal static Vector2 Size(int id) => id switch {
        0=>new(43,24),1=>new(40,38),2=>new(72,32),3=>new(52,48),4=>new(48,48),5=>new(100,38),
        6=>new(48,40),7=>new(52,46),8=>new(44,54),9=>new(48,60),10=>new(60,60),11=>new(60,60),
        12=>new(62,50),13=>new(80,54),14=>new(60,42),15=>new(66,40),16=>new(68,50),17=>new(52,38),
        18=>new(48,56),19=>new(58,48),20=>new(72,64),21=>new(54,54),22=>new(52,52),23=>new(50,58),
        24=>new(95,65),_=>new(92,40)};
    internal static void Draw(MedicArt art)
{ var q = art.Projectile; var p = art.Profile; DrawBody(art.ProfileId, q.Center, Size(art.ProfileId), q.rotation, art.Age, p.Body, p.Core, 1f); }
    internal static void DrawWake(Projectile q,int id,Color body,Color core,MedicFlight f,float age,float fade)
{ return; }
    internal static void Feedback(Vector2 center,int id,float size,float time,float opacity)
{ if (time % 6 < 1) global::ArknightsMod.Content.Projectiles.ClassicWeaponVisuals.DustAt(center, Color.LightBlue, 2); }
    internal static void Field(MedicHealingField field) => MedicFieldVfx.Draw(field);
}
