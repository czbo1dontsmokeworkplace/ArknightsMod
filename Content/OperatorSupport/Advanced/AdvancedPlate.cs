using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

// Rosmontis's original atlas packs the front and edge views side by side.
// Select only the panel facing the camera, keeping the tip aligned with the hit box.
internal static class AdvancedPlate
{
    internal static void Draw(Projectile p, bool heavy, int slot, float opacity, bool ready, bool flying,
        Vector2[] trail, int count)
    {
        static Texture2D Plate(string variant) =>
            ModContent.Request<Texture2D>(Art+"RosmontisPlate"+variant,AssetRequestMode.ImmediateLoad).Value;
        Vector2 at = p.Center-Main.screenPosition;
        Texture2D front = heavy ? Plate("01") : ModContent.Request<Texture2D>(Art+"Rosmontis", AssetRequestMode.ImmediateLoad).Value;
        Texture2D edge = Plate(slot==1 ? "03" : "04");
        Texture2D light = Plate("05");
        Rectangle panel = heavy ? new(27,16,72,224) : slot==1 ? new(74,319,65,191) : new(2,288,70,222);
        Rectangle emissive = new(27,16,72,224);
        Rectangle trim = new(34,16,57,224);
        Vector2 pivot = panel.Size()*.5f;
        float rotation=p.rotation;
        float roll = ready ? MathF.Sin((float)Main.GameUpdateCount*.10f+p.identity) : 0;
        Vector2 size=new(heavy ? .64f:.49f,heavy ? .57f:.44f);
        var sb=Main.spriteBatch;
        Color cyan = new(94,207,255,0);
        if(flying)
            for(int i=count-1;i>=0;i--)
            {
                if(trail[i]==Vector2.Zero)continue;
                float k=1-i/(float)trail.Length;
                sb.Draw(edge,trail[i]-Main.screenPosition,trim,cyan*(k*.19f),rotation,new Vector2(28,112),size,SpriteEffects.None,0);
            }
        Vector2 lateral=Vector2.UnitX.RotatedBy(rotation)*(3+4*roll);
        sb.Draw(edge,at-lateral,trim,Color.White*(opacity*.9f),rotation,new Vector2(28,112),size,SpriteEffects.None,0);
        sb.Draw(front,at,panel,Color.White*opacity,rotation,pivot,size,SpriteEffects.None,0);
        sb.Draw(light,at,emissive,Color.White*(opacity*(ready ? .5f : .22f)),rotation,new Vector2(36,112),size,SpriteEffects.None,0);
    }
}
