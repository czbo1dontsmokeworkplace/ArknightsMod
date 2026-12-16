using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using static ArknightsMod.Content.OperatorSupport.AdvancedOperatorDispatcher;

namespace ArknightsMod.Content.OperatorSupport;

internal sealed partial class AdvancedEffects
{
    internal void Behind(Vector2 foot, float opacity)
    {
        atlas ??= ModContent.Request<Texture2D>(Art + "Effects", AssetRequestMode.ImmediateLoad).Value;
        alpha = opacity;
        float t = Clock;
        Vector2 up = -Vector2.UnitY * gravity, center = foot + up * (34f * scale);
        float energy = mode > 0 ? .8f : .46f;
        Paint(Stamp.Halo, foot, 83, 14, 0, Ink, .86f, true);
        if (launch > 0 || pulse > 0)
        {
            float s = 1f - Math.Max(pulse / 36f, launch / 32f);
            float extent = (15f + 43f*Out(s))*scale;
            Filament(foot,extent,extent*.15f,s*3,5.2f,0,MainColor,1-s);
            Drift(foot,Stamp.Star,13,78*scale,68*scale,9,-9,Accent,.95f*(1-s));
        }
        if (moving) Drift(foot,Stamp.Ash,6,41,19,6,-40,MainColor,.58f);
        switch (id)
        {
            case Wisadel: WisadelAura(center, up, t, energy); break;
            case Rosmontis: RosmontisAura(center, up, t, energy); break;
            case Tragodia: TragodiaAura(center, up, t, energy); break;
            case Closure: ClosureAura(center, up, t, energy); break;
            case Ebenholz: EbenholzAura(center, up, t, energy); break;
            case Oblivionis: OblivionisAura(center, up, t, energy); break;
            case TexasAlter: TexasAlterAura(center, up, t, energy); break;
            case Entelechia: EntelechiaAura(center, up, t, energy); break;
            case Fiammetta: FiammettaAura(center, up, t, energy); break;
            case Chen: ChenAura(center, up, t, energy); break;
            case Gavial: GavialAura(center, up, t, energy); break;
            case Reed: ReedAura(center, up, t, energy); break;
            case Necrass: NecrassAura(center, up, t, energy); break;
            case Carnelian: CarnelianAura(center, up, t, energy); break;
            case Typhon: TyphonAura(center, up, t, energy); break;
            case Bagpipe: BagpipeAura(center, up, t, energy); break;
            case Ulpianus: UlpianusAura(center, up, t, energy); break;
            case Lin: LinAura(center, up, t, energy); break;
            case Nian: NianAura(center, up, t, energy); break;
            case Blaze: BlazeAura(center, up, t, energy); break;
            case Mudrock: MudrockAura(center, up, t, energy); break;
        }
    }

    private void Crystal(Vector2 at, float s, float a, Color c)
    {
        for(int i=0;i<4;i++)
        {
            Vector2 u=Unit(a+i*1.5708f)*s, v=Unit(a+(i+1)*1.5708f)*s;
            Line(at+u,at+v,1.8f,Ink,.95f,true);
            Line(at+u,at+v,.9f,c,.92f);
        }
        Glow(at,s*3,c,.68f);
        Paint(Stamp.Star,at,s,s*2,a,c,.88f);
    }

    private void Reticle(Vector2 center,float radius,float energy,float phase)
    {
        for(int i=0;i<4;i++)
        {
            float a=phase+i*1.5708f;
            Vector2 u=Unit(a),v=Unit(a+1.5708f), corner=center+u*radius;
            Line(corner,corner+(v-u)*radius*.32f,1.4f,MainColor,energy);
            Line(corner,corner-(v+u)*radius*.32f,1.4f,MainColor,energy);
            Paint(Stamp.Star,corner,8,8,a,Accent,energy);
        }
    }

    internal void Front(Vector2 foot, float opacity)
    {
        alpha = opacity;
        var center = foot - Vector2.UnitY*gravity*34*scale;
        if (Surge>.04f) Drift(foot,Stamp.Star,6,64*scale,51*scale,6,-6,Accent,.65f*Surge);
        if(cue>0) Paint(Stamp.Ripple,cuePoint-Main.screenPosition,44+cue*6,18+cue*2,0,MainColor,.89f);
        if(recoil>0) Cast(center,1-recoil/16f);
        foreach(var blast in impacts)
        {
            if(blast.Seed==0) continue;
            float s=(tick-blast.Time)/(blast.Heavy?38f:29f);
            if(s<0 || s>=1) continue;
            var at=blast.Point-Main.screenPosition;
            if(at.X < -230 || at.Y < -230 || at.X > Main.screenWidth+230 || at.Y > Main.screenHeight+230) continue;
            float distance=Vector2.Distance(center,at);
            alpha=opacity*MathHelper.Lerp(.42f,1f,Math.Clamp((distance-32f)/86f,0,1));
            Burst(at,s,blast);
            alpha=opacity;
        }
    }

    private void Cast(Vector2 center,float s)
    {
        float a=shot.ToRotation(), f=1-s, k=heavy?1.15f:.86f;
        Vector2 muzzle=source-Main.screenPosition;
        Glow(muzzle,40*k,MainColor,.53f*f*f);
        Paint(Stamp.Glint,muzzle,47*k,17,a,Color.White,.72f*f*f);
        switch(id)
        {
            case Wisadel: WisadelRelease(center, muzzle, s, a, f, k); break;
            case Rosmontis: RosmontisRelease(center, muzzle, s, a, f, k); break;
            case Tragodia: TragodiaRelease(center, muzzle, s, a, f, k); break;
            case Closure: ClosureRelease(center, muzzle, s, a, f, k); break;
            case Ebenholz: EbenholzRelease(center, muzzle, s, a, f, k); break;
            case Oblivionis: OblivionisRelease(center, muzzle, s, a, f, k); break;
            case TexasAlter: TexasAlterRelease(center, muzzle, s, a, f, k); break;
            case Entelechia: EntelechiaRelease(center, muzzle, s, a, f, k); break;
            case Fiammetta: FiammettaRelease(center, muzzle, s, a, f, k); break;
            case Chen: ChenRelease(center, muzzle, s, a, f, k); break;
            case Gavial: GavialRelease(center, muzzle, s, a, f, k); break;
            case Reed: ReedRelease(center, muzzle, s, a, f, k); break;
            case Necrass: NecrassRelease(center, muzzle, s, a, f, k); break;
            case Carnelian: CarnelianRelease(center, muzzle, s, a, f, k); break;
            case Typhon: TyphonRelease(center, muzzle, s, a, f, k); break;
            case Bagpipe: BagpipeRelease(center, muzzle, s, a, f, k); break;
            case Ulpianus: UlpianusRelease(center, muzzle, s, a, f, k); break;
            case Lin: LinRelease(center, muzzle, s, a, f, k); break;
            case Nian: NianRelease(center, muzzle, s, a, f, k); break;
            case Blaze: BlazeRelease(center, muzzle, s, a, f, k); break;
            case Mudrock: MudrockRelease(center, muzzle, s, a, f, k); break;
        }
    }

    private void Burst(Vector2 at,float s,Blast blast)
    {
        float u=Out(s), f=1-s, fade=f*f, seed=blast.Seed;
        float k=(blast.Heavy?1.18f:.84f)*(id is Closure or Ebenholz ? .76f:1f);
        float size=(49+112*u)*k;
        Color c=MainColor, b=Accent;
        Paint(Stamp.Smoke,at,size*.71f,size*.6f,seed,Ink,.51f*f,true);
        Glow(at,61*k,c,.48f*fade);
        Paint(Stamp.Glint,at,118*k,36,seed*.13f,Color.White,.64f*fade);
        switch(id)
        {
            case Wisadel: WisadelImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Rosmontis: RosmontisImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Tragodia: TragodiaImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Closure: ClosureImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Ebenholz: EbenholzImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Oblivionis: OblivionisImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case TexasAlter: TexasAlterImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Entelechia: EntelechiaImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Fiammetta: FiammettaImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Chen: ChenImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Gavial: GavialImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Reed: ReedImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Necrass: NecrassImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Carnelian: CarnelianImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Typhon: TyphonImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Bagpipe: BagpipeImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Ulpianus: UlpianusImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Lin: LinImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Nian: NianImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Blaze: BlazeImpact(at, s, u, f, fade, seed, size, k, c, b); break;
            case Mudrock: MudrockImpact(at, s, u, f, fade, seed, size, k, c, b); break;
        }
        int count=blast.Heavy?23:13;
        for(int i=0;i<count;i++)
        {
            float a=seed+i*2.4f;
            Vector2 d=Unit(a);
            Vector2 r=at+d*(13+u*k*(32+52*MathF.Abs(Sin(a*7))))+new Vector2(0,s*s*29);
            float len=4+23*fade*(.55f+.45f*Sin(a*4));
            Line(r-d*len,r,1.8f,i%2==1?c:b,f);
            if(i%3==0)Paint(Stamp.Star,r,9*f,14*f,a,Color.White,f);
        }
    }
}
