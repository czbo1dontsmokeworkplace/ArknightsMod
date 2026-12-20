using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArknightsMod.Content.Weapons1218.Arcana;

// Source materials are unmodified battle-prefab Texture2D exports; placement and
// motion are the 2D adaptation of the corresponding Unity emitters.
internal static class ArcanaLayers
{
    private static Color Mix(Rite route,float f)=>Color.Lerp(ArcanaFx.Hue(route),Color.White,f);
    private static Vector2 Unit(float a)=>a.ToRotationVector2();
    private static void Art(string name,Vector2 at,float x,float y,Color c,float rot=0)
        =>ArcanaFx.Draw(name,at,new Vector2(x,y),c,rot);
    internal static void Trail(Rite route,Vector2 p,float a,float f,bool boosted)
    {
        Color c=Mix(route,.58f)*f;
        switch(route)
        {
            case Rite.Curse: Art("vodfoxRayFeather",p,33,10,c,a);break;
            case Rite.Cold:  Art("gnosisGlyphOverlay",p,31,10,c,a);break;
            case Rite.Thread:CombatLight.Spot(p,29,5,a,c,f*.58f);break;
            case Rite.Neural:Art("graceb_flowArc",p,31,9,c,a);break;
            case Rite.Dart: Art(boosted?"haak_05":"haak_02",p,30,9,c,a);break;
        }
    }
    internal static void Spell(Rite route,Vector2 c,float a,int age,float f,float size,bool enhanced,bool impact)
    {
        if(f<.004f)return;
        Color hue=ArcanaFx.Hue(route),bright=Mix(route,.6f);
        float t=age*.055f;
        float s=size*(impact?1f:.64f);
        switch(route)
        {
            case Rite.Curse:
                // A folded pair of wings opens at the impact site.
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float flap=sign*(.55f+.27f*MathF.Sin(age*.61f));
                    var wing=c+Unit(a+flap)*s*.42f;
                    Art("Special_vodfox_02",wing,s*.98f,s*.74f,hue*(f*.83f),a+flap);
                    CombatLight.Arc(c,a,s*.87f,s*.61f,0,flap*3,4,bright,f*.74f,9);
                }
                if(impact||enhanced)CombatLight.Glint(c,a+.78f,s*1.12f,bright,f);
                break;
            case Rite.Cold:
                int spokes=impact?6:3;
                for(int j=0;j<spokes;j++)
                {
                    Vector2 axis=Unit(a+j*MathHelper.TwoPi/spokes+t);
                    Vector2 tip=c+axis*s*(impact?.92f:.63f);
                    CombatLight.Beam(c,tip,impact?4:2.4f,hue,.94f*f);
                    if(impact)
                    {
                        Vector2 fork=c+axis*s*.43f;
                        CombatLight.Beam(fork,fork+axis.RotatedBy(.7)*s*.31f,2,bright,f);
                        CombatLight.Beam(fork,fork+axis.RotatedBy(-.7)*s*.31f,2,bright,f);
                    }
                }
                CombatLight.Spot(c,s*1.8f,s*.73f,a,bright,.67f*f);
                if(enhanced)CombatLight.Arc(c,-t,s*.72f,s*.72f,0,5.8f,2.5f,bright,f*.74f);
                break;
            case Rite.Thread:
                for(int j=0;j<3;j++)
                {
                    float b=a+j*MathHelper.TwoPi/3+t;
                    Vector2 v=c+Unit(b)*s*.78f;
                    Vector2 next=c+Unit(b+MathHelper.TwoPi/3)*s*.78f;
                    CombatLight.Beam(v,next,2,bright,f*.78f);
                    CombatLight.Spot(v,s*.65f,5,b,hue,f);
                    if(impact)CombatLight.Beam(v,v-Vector2.UnitY*s,1.7f,bright,.62f*f);
                }
                CombatLight.Glint(c,a,s,bright,.78f*f);
                break;
            case Rite.Neural:
                for(int j=-1;j<=1;j++)
                {
                    float b=a+j*.65f;
                    CombatLight.Beam(c-Unit(b)*s*.32f,c+Unit(b)*s*(j==0?1.4f:.66f),j==0?6:3,hue,f);
                }
                CombatLight.Glint(c,a-.5f,s*1.53f,bright,f);
                break;
            default:
                Art(enhanced?"haak_07":"haak_01",c,size*1.24f,size*.60f,bright*f,a);
                CombatLight.Beam(c-Unit(a)*s*1.6f,c,3,hue,.72f*f);
                if(impact)CombatLight.Arc(c,a,s*.5f,s*.73f,-1.76f,3.52f,4,bright,.85f*f);
                break;
        }
    }
    internal static void Injection(Vector2 p,float a,int age,float f,bool attack,bool impact)
    {
        Color tint=attack?new Color(255,183,107):new Color(137,224,255);
        if(!impact)
        {
            Art(attack?"haak_02":"haak_01",p,26,15,Color.White*f,a+MathHelper.Pi);
            CombatLight.Spot(p-Unit(a)*13,31,9,a,tint,.54f*f);
            return;
        }
        float phase=age*.17f;
        CombatLight.Glint(p,phase*.12f,45,tint,f*.72f);
        Art(attack?"haak_04":"haak_06",p+new Vector2(0,-8+4*MathF.Sin(phase)),29,19,Color.White*(f*.8f),-a);
        for(int i=0;i<4;i++)
        {
            float angle=i*MathHelper.PiOver2+phase;
            Art(attack?"haak_07":"haak_05",p+Unit(angle)*16,11,11,tint*(f*.66f),angle);
        }
    }
    internal static void Field(Rite route,Vector2 c,float radius,float t,float f,int mode)
    {
        if(f<.006f)return;
        Color hue=ArcanaFx.Hue(route),bright=Mix(route,.5f);
        switch(route)
        {
            case Rite.Curse:
                // Original curse doll prefabs use ring, mountain silhouettes and drifting clouds.
                Art("cloudIvory",c+new Vector2(MathF.Sin(t*.9f)*radius*.28f,-radius*.22f),radius*1.39f,radius*.28f,hue*(.32f*f));
                Art("cloudGold",c+new Vector2(MathF.Cos(t*.7f)*radius*.37f,radius*.20f),radius*1.36f,radius*.25f,bright*(.35f*f));
                for(int i=0;i<4;i++)
                {
                    float a=t*.7f+i*MathHelper.PiOver2;
                    var p=c+new Vector2(MathF.Cos(a)*radius*.77f,MathF.Sin(a)*radius*.31f);
                    float flap=.55f+.36f*MathF.Sin(t*12+i*1.1f);
                    Art("Special_vodfox_02",p+new Vector2(6*flap,0),22*flap,19,bright*(.59f*f),-.2f);
                    ArcanaFx.Draw("Special_vodfox_02",p-new Vector2(6*flap,0),new Vector2(22*flap,19),
                        bright*(.59f*f),.2f,Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally);
                }
                for(int i=0;i<7;i++)
                {
                    float a=i*MathHelper.TwoPi/7+t*.16f;
                    var p=c+new Vector2(MathF.Cos(a)*radius*.88f,MathF.Sin(a)*radius*.31f);
                    Art(i%2==0?"vodfox_mountain01":"vodfox_mountain02",p,
                        radius*.37f,radius*.43f,bright*(.63f*f));
                }
                break;
            case Rite.Cold:
                // Delimit the field with separated ice facets. The full texture
                // sheet includes matte and mask channels, never draw it as a disk.
                int count=mode==3?12:8;
                for(int i=0;i<count;i++)
                {
                    float a=i*MathHelper.TwoPi/count+t*.16f;
                    Vector2 dir=Unit(a);
                    float extent=radius*(.86f+.035f*MathF.Sin(i*3+t*2));
                    Vector2 tip=c+dir*extent;
                    CombatLight.Arc(c,0,radius*.9f,radius*.9f,a,MathHelper.TwoPi/count*.85f,3,hue,f*.58f,6);
                    CombatLight.Beam(tip-dir*17,tip+dir*8,4,bright,.83f*f);
                    CombatLight.Spot(tip,33,13,a,hue,.64f*f);
                    float rise=(t*.44f+i*.618f)%1;
                    CombatLight.Glint(c+dir*extent*(1-rise*.46f)-Vector2.UnitY*rise*26,
                        a,mode==3?25:15,hue,f*MathF.Sin(rise*MathHelper.Pi));
                }
                break;
            case Rite.Thread:
                int threads=mode==2?6:3;
                for(int i=0;i<threads;i++)
                {
                    float a=i*MathHelper.TwoPi/threads+t*.64f;
                    Vector2 point=c+new Vector2(MathF.Cos(a)*radius*.72f,MathF.Sin(a)*radius*.25f);
                    Vector2 knot=c-Vector2.UnitY*(radius*.68f)+Vector2.UnitX*(i-threads*.5f)*4;
                    CombatLight.Beam(knot,point,1.9f,bright,.53f*f);
                    CombatLight.Spot(point,14,5,a,hue,.85f*f);
                }
                CombatLight.Arc(c,0,radius*.72f,radius*.25f,t,5.7f,3.3f,hue,.77f*f,28);
                break;
            case Rite.Neural:
                for(int i=0;i<3;i++)
                    CombatLight.Arc(c,t*.25f+i*2.0944f,radius*.7f,radius*.44f,-.8f,1.52f,6,hue,f*.9f);
                break;
        }
    }
}
