using ArknightsMod.Content.Projectiles.Caster.CoreCasters;
using Microsoft.Xna.Framework;
using Terraria;
using System;

namespace ArknightsMod.Content.Projectiles.Caster.Hoolheyak;

// The wind fields share the energy spell's textured clouds, palette and particle budget.
internal static class HoolheyakWindVisuals
{
    internal static void Bolt(Vector2 center, float rotation, float age, float scale)
    {
        if (CoreCasterVisuals.Ready()) CoreCasterArt.Head(Main.spriteBatch, center - Main.screenPosition,
            rotation.ToRotationVector2(), CoreCasterKind.Hoolheyak, scale * 17, age / 60, 0);
    }
    internal static void Vortex(Vector2 center, float age, float scale, float opacity, int seed)
    {
        if (opacity <= 0) return;
        scale *= .74f;
        // An opaque jade body under the glowing spiral keeps the funnel distinct in daylight.
        for(int j=0;j<8;j++)
        {
            float h=j/7f;
            Vector2 p=center+new Vector2(MathF.Sin(age*.15f+h*3)*8,(.5f-h)*100)*scale;
            StrikeLight.Lens(p,(18+53*h)*scale,new Color(0,92,101),opacity*.56f,-.12f,.35f);
            float a=age*.19f+h*8;
            Vector2 dust=p+new Vector2(MathF.Cos(a)*66,MathF.Sin(a)*19)*scale;
            StrikeLight.Fleck(dust,new Vector2(9,5),a,new Color(5,32,54),opacity*.92f);
            StrikeLight.Ray(dust+new Vector2(0,5),-.46f,13,4,ArtsPulse.Ice,opacity);
        }
        for (int i=0;i<6;i++)
        {
            float p=(i+age*.072f)%6/6f;
            float w=(26+66*p)*scale;
            Vector2 pos=center+new Vector2(MathF.Sin(age*.14f+p*5)*9,(.5f-p)*120)*scale;
            ArtsPulse.Mask("OrbitSmear",pos,new Vector2(w*2.1f,w*.69f),-.14f,new Color(16,118,150),opacity*.58f);
            ArtsPulse.Mask("RuptureRing",pos,new Vector2(w*2,w*.55f),-.14f,ArtsPulse.Ice,opacity*.34f);
            Vector2 particle=pos+new Vector2(w*MathF.Cos(age*.2f+i),w*.24f*MathF.Sin(age*.2f+i));
            ArtsPulse.Line(particle,particle+new Vector2(6,-5),3,new Color(5,42,55),opacity,true);
        }
        if (CoreCasterVisuals.Ready()) CoreCasterArt.WindField(Main.spriteBatch,
            center - Main.screenPosition, age, scale, opacity, seed);
    }
    internal static void Mote(Vector2 position, Vector2 velocity, float scale) => CoreCasterVisuals.WindMote(position, velocity, scale, false);
    internal static void WindSpark(Vector2 position, Vector2 velocity, float scale) => CoreCasterVisuals.WindMote(position, velocity, scale, true);
    internal static void Burst(Vector2 center, Vector2 velocity, int count)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++) {
            Vector2 outward = Main.rand.NextVector2CircularEdge(1, 1);
            Mote(center + outward * 10, outward * Main.rand.NextFloat(1, 3) + velocity * .1f - Vector2.UnitY, .75f);
            WindSpark(center + outward * 8, outward.RotatedBy(.7f) * Main.rand.NextFloat(2, 4), .9f);
        }
    }
}
