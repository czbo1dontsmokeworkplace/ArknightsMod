using System;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

// The holdout owns a single steady light envelope. Moving highlights cannot
// extinguish its core, no matter how frequently damage packets are fired.
internal static class BlastCasterFluxTrail
{
    private static Texture2D mask;
    internal static void Unload()=>mask=null;
    internal static void Stream(Vector2 at,Vector2 axis,float reach,BlastCasterKind kind,float width,int tick,float brightness=1f)
    {
        if(reach<1 || Main.dedServ)return;
        mask??=ModContent.Request<Texture2D>("ArknightsMod/Content/Textures/ShpcEnergy/BloomCircle",AssetRequestMode.ImmediateLoad).Value;
        Color tint=BlastCasterRules.Tint(kind);
        Color edge=BlastCasterRules.FluxAccent(kind);
        Vector2 origin=at-Main.screenPosition;
        Vector2 side=new(-axis.Y,axis.X);
        float angle=axis.ToRotation();
        Rectangle strip=new(mask.Width/2,0,1,mask.Height);
        var batch=Main.spriteBatch;
        Color Glow(Color c,float a)=>new Color(c.R,c.G,c.B,(byte)0)*(a*brightness);
        void Line(float len,float height,Color c,float intensity)
        {
            batch.Draw(mask,origin,strip,Glow(c,intensity),angle,new Vector2(0,mask.Height*.5f),
                new Vector2(len,height*width/mask.Height),SpriteEffects.None,0);
        }
        void Ball(Vector2 center,float w,float h,Color c,float intensity)
        {
            batch.Draw(mask,center,null,Glow(c,intensity),angle,mask.Size()*.5f,
                new Vector2(w,h*width)/mask.Size(),SpriteEffects.None,0);
        }
        Line(reach,58,tint,.32f);
        Line(reach,26,tint,.73f);
        Line(reach,13,edge,.59f);
        Line(reach,5,Color.Lerp(edge,Color.White,.74f),.86f);
        Ball(origin,45,37,edge,.61f);
        Ball(origin+axis*reach,36,30,tint,.52f);
        for(int j=0;j<19;j++)
        {
            float t=(tick%1200/40f+j*.618034f)%1;
            float u=MathF.Sin(t*MathHelper.Pi);
            float wave=MathF.Sin(j*3.78f+t*7.8f);
            var pos=origin+axis*(t*reach)+side*(wave*width*(4+8*t));
            Ball(pos,26+u*32,3+u*5,j%2==0?tint:edge,.28f*u);
        }
    }
}

public sealed class BlastCasterVfxSystem : ModSystem
{
    public override void Unload()
    {
        BlastCasterFluxTrail.Unload();
        global::ArknightsMod.Common.Particle.T.T_BlastCasterEmber.Glow = null;
    }
}
