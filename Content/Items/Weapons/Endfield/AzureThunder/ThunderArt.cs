using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;

namespace ArknightsMod.Content.Items.Weapons.Endfield.AzureThunder;

internal static class ThunderArt
{
    private const float Pi = MathF.PI, Tau = 2 * Pi;
    private static readonly Color Jade = new(13, 224, 167);
    private static readonly Color Blue = new(34, 178, 181);
    private static readonly Color Pearl = new(194, 255, 224);
    private static readonly Color Red = new(252, 22, 53);
    private static readonly Color Ink = new(3, 23, 27);
    private static readonly Vector2 Up = -Vector2.UnitY;
    private const string Path = "ArknightsMod/Content/Items/Weapons/Endfield/AzureThunder/AzureThunder";
    private static float Sat(float v) => Math.Clamp(v, 0, 1);
    private static Vector2 Normal(Vector2 d) => new(-d.Y, d.X);
    private static float Noise(int n)
    {
        uint v = unchecked((uint)n * 2654435761u);
        v = unchecked((v ^ (v >> 16)) * 2246822519u);
        return (v & 65535) / 65535f;
    }

    // Render dark cuts after the additive pass to keep a readable ink edge even on snow.
    private static void Cut(Vector2 a, Vector2 b, Color shade, float width, float alpha)
    {
        var d = b - a;
        if (alpha <= .005f || width < .12f) return;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, a - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), shade * Sat(alpha), d.ToRotation(), new Vector2(0, .5f),
            new Vector2(d.Length() + .65f, width), SpriteEffects.None, 0);
    }

    // The spiral is a tapered brush stroke. The dark side and narrow reflected rim
    // turn together as the sword plunges into the ground.
    private static void Brush(Vector2 root, Vector2 tip, float bow, float width, float opacity, int side, bool red)
    {
        Vector2 n = Normal((tip-root).SafeNormalize(Up));
        Vector2 prev = root, prevRim = root;
        for (int j = 1; j <= 22; j++)
        {
            float u = j / 22f;
            Vector2 next = Vector2.Lerp(root, tip, u) + n * (bow * MathF.Sin(u * Pi) * MathF.Cos(u * 4.7f));
            float w = width * MathF.Sin((j - .5f) * Pi / 22) * (1.27f - u * .88f);
            Cut(prev, next, Ink, w, opacity);
            Vector2 rim = n * (side * w * .4f);
            Cut(prevRim, next + rim, red ? Red : Jade, w * .26f, opacity * .89f);
            prevRim = next + rim;
            prev = next;
        }
    }

    private static void Blade(Vector2 tip, Vector2 axis, float length, float opacity, bool ghost = false)
    {
        if (opacity < .01f) return;
        bool large = length > 102;
        string key = large ? (ghost ? Path+"BigGhost" : Path+"Big") : (ghost ? Path+"Ghost" : Path);
        Texture2D t = ModContent.Request<Texture2D>(key, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        float angle = axis.ToRotation() + Pi * .25f;
        Vector2 origin = new(t.Width - 4, 4);
        float scale = length / ((t.Width - 8) * 1.414f);
        Main.spriteBatch.Draw(t, tip-Main.screenPosition, null, Ink * opacity, angle, origin,
            scale * 1.055f, SpriteEffects.None, 0);
        Main.spriteBatch.Draw(t, tip-Main.screenPosition, null, (ghost ? Jade : Color.White) * opacity,
            angle, origin, scale, SpriteEffects.None, 0);
        if (ghost) Cut(tip - axis * length * .75f, tip, Pearl, 1.6f, opacity);
    }

    private static void Orbit(Vector2 center, float rx, float ry, float angle, float span, float width,
        Color tint, float alpha, float tilt = 0)
    {
        if (alpha < .01f) return;
        Span<Vector2> pts = stackalloc Vector2[33];
        Vector2 x = tilt.ToRotationVector2(), y = Normal(x);
        for (int i = 0; i < pts.Length; i++)
        {
            float a = angle + span * i / (pts.Length - 1);
            pts[i] = center + x * (rx * MathF.Cos(a)) + y * (ry * MathF.Sin(a));
        }
        Silk(pts, width, tint, alpha, angle);
    }

    private static void SealLines(Vector2 p, float size, float flat, float angle, Color tint, float alpha, int count)
    {
        if (alpha < .01f) return;
        for (int i = 0; i < count; i++)
        {
            float a = i * Tau / count + angle;
            Vector2 d = new(MathF.Cos(a), flat * MathF.Sin(a));
            float next = a + Tau / count;
            Vector2 end = new(MathF.Cos(next), flat * MathF.Sin(next));
            Beam(p + size*d, p + size*end, tint, 3, alpha);
            if (count == 8)
            {
                Vector2 v = end-d;
                for (int j=0; j<3; j++)
                {
                    float r = size * (.74f - .07f*j);
                    bool split = (i & (1 << j)) != 0;
                    Beam(p + r*(d+v*.19f), p + r*(d+v*(split ? .43f : .81f)), tint, 3.4f, alpha);
                    if (split) Beam(p+r*(d+v*.57f), p+r*(d+v*.81f), tint, 3.4f, alpha);
                }
            }
        }
    }

    private static void Shatter(Vector2 p, float t, int seed, float size, Color tint)
    {
        float a = 1 - Sat(t / 20);
        if (t < 0 || a <= 0) return;
        Glow(p, new Vector2(155, 125) * size * (.55f + a*.55f), tint, .66f*a);
        Flash(p, new Vector2(184, 73)*size, Pearl, .85f*a*a, -.1f);
        Orbit(p + Vector2.UnitY*14, size*(20+86*(1-a*a)), size*(5+19*(1-a*a)), .3f, Tau, 7*a, tint, a);
        for (int i=0; i<15; i++)
        {
            float v = Noise(seed+i*79);
            var d = (i*2.4f + seed*.4f).ToRotationVector2();
            d.Y *= .72f;
            Vector2 head = p + d*((15 + v*98)*(1-a*a*a)*size) + Vector2.UnitY*(t*t*.058f);
            Streak(head-d*(6+v*32)*a, head, i%5==0 ? Pearl : tint, 2+v*4, a);
            if (i%3==0) Ice(head-d*(6+v*17),head,4+v*5,tint,a, v);
        }
    }

    private static void Fork(Vector2 head, Vector2 p, float size, int seed, Color tint, float alpha)
    {
        var d = p - head;
        Vector2 normal = Normal(d.SafeNormalize(Vector2.UnitY));
        Beam(head,p,tint,size*23,.7f*alpha);
        Arc(head,p,tint,size*8,24,seed,alpha);
        for (int i=0; i<3; i++)
        {
            float s = i%2==0 ? 1 : -1;
            float u = .16f + i * .22f;
            var a = head + d*u;
            var b = a + normal*(s*size*(25+Noise(seed+i)*34)) + d*.13f;
            Arc(a,b,tint,3*size,13,seed+i*17,alpha*.9f);
            Arc(b,b+d*.18f-normal*(s*size*21),tint,1.6f*size,13,seed+i*23,alpha*.72f);
        }
    }

    internal static void Seal(Vector2 p, float lean, int age, int left, bool sprites)
    {
        float fade=Sat(left/25f), drop=Sat(age/10f);
        var axis = (Pi*.5f + lean).ToRotationVector2();
        Vector2 tip = p - axis*(285*(1-drop*drop));
        float power = (.7f+.24f*MathF.Cos(age*.07f))*fade;
        if (sprites)
        {
            Blade(tip,axis,82,fade,true);
            Cut(tip-axis*63,tip,Pearl,2.1f,fade);
            return;
        }
        Beam(tip-axis*83,tip,Jade,18,power);
        if (age<12) Streak(tip-axis*280,tip,Jade,42,1);
        Shatter(p,age-10,(int)(lean*803),.65f,Jade);
        Orbit(tip,24,6,age*.05f,Tau,4,Jade,power);
        Glow(tip-axis*48,new Vector2(118,38),Blue,.42f*fade,axis.ToRotation());
        Flash(tip-axis*63,new Vector2(29,29),Pearl,power);
        if (age%60<10) Arc(tip-axis*69,tip,Jade,3,11,age/2,power);
    }

    internal static void Ascend(Vector2 p, int age, int facing)
    {
        float a = Sat((ThunderPlayer.Duration-age)/30f), t=age*.036f;
        Vector2 head = p + Up*24;
        float surge = Sat(1-Math.Abs(age-18)/18f);
        if (age < 45)
        {
            Fork(p+Up*480,p+Vector2.UnitY*22,2.7f,age/2,Jade,surge);
            SealLines(p + Vector2.UnitY*20, 40 + age*6, .31f,t,Jade,surge,8);
            Shatter(p,age-18,16,1.9f,Jade);
            Orbit(p,55+age*3,55+age*3,-t,Tau,12,Pearl,surge);
        }
        Glow(p,new Vector2(72,121),Jade,.50f*a);
        Orbit(head,32,32,t,Tau,5,Pearl,.84f*a);
        Orbit(p+Vector2.UnitY*17,50,10,t,Tau,6,Jade,.56f*a);
        Glow(head+Vector2.UnitY*14,new Vector2(38,70),Pearl,.69f*a);
        for (int i=0;i<8;i++)
        {
            float angle=i*Pi*.25f;
            Vector2 unit=angle.ToRotationVector2();
            Beam(head+unit*33,head+unit*(i%2==0?39:36),Pearl,3,.88f*a);
        }
        Orbit(head,37,37,-t,Pi*.78f,3,Jade,a);
        Orbit(head,37,37,-t+Pi,Pi*.78f,3,Jade,a);
        Flash(head+Up*32,new Vector2(24),Pearl,a);
        Span<Vector2> curve = stackalloc Vector2[21];
        for (int i=0; i<4; i++)
        {
            float s = (i%2==0 ? 1 : -1);
            for (int k=0;k<curve.Length;k++)
            {
                float u=k/20f;
                float angle=u*Pi*(i<2?1.92f:1.08f);
                float dx = s*39*MathF.Sin(angle) - u*u*(i<2?64:132)*facing;
                float dy = -9-47*MathF.Sin(angle*.7f)+u*22*MathF.Sin(5*u+t*2+i);
                curve[k]=p+new Vector2(dx, dy);
            }
            Silk(curve,i<2?17:12,i<2?Pearl:Jade,.74f*a,t);
        }
    }
    internal static void Strike(Stroke move, Vector2 origin, Vector2 p, int t, int delay, int seed, bool sprites)
    {
        if (t < -delay || t >= 21) return;
        bool storm = move is Stroke.Storm or Stroke.Red;
        bool final = move is Stroke.Final or Stroke.Red;
        bool grand = move == Stroke.GrandArray;
        bool bright = move is >= Stroke.LightOne and <= Stroke.LightHeavy;
        bool heavy = move is Stroke.Heavy or Stroke.LightHeavy or Stroke.Execute;
        float fade = Sat(1-t/12f);
        float k = Sat((t+delay)/(float)delay);
        float face = p.X >= origin.X ? 1 : -1;
        Vector2 axis = (p-origin).SafeNormalize(Vector2.UnitX*face);
        Vector2 side = Normal(axis)*face;
        int jitter = seed + t/2;
        if (move is >= Stroke.Bolt and <= Stroke.Red)
        {
            Vector2 tip = origin + Up * 66;
            if (t < -11 || sprites && !final) return;
            if (!sprites)
            {
                if (t<2)
                {
                    float f = Sat((t+11)/10f);
                    Flash(tip,new Vector2(68,41),Pearl,f);
                    Arc(tip,Vector2.Lerp(tip,p,f),Jade,7,17,jitter,.9f);
                }
                if (t<0) Orbit(p,58,14,t*.2f,Tau,5,Jade,1);
            }
            Column(p,t,jitter,final ? 1.52f : .78f,storm,final,sprites);
            return;
        }
        if (move is Stroke.Array or Stroke.GrandArray)
        {
            if (sprites) return;
            float rad = (grand?140:76)*(.55f+.45f*k);
            float spin = t*.045f;
            SealLines(p + Vector2.UnitY*18,rad,.32f,spin,Jade,fade,8);
            for(int i=0;i<3;i++)
                SealLines(p + Up*(24+i*22*k),rad*(.48f+i*.1f), .31f,Pi*.25f+spin, Pearl,fade,4);
            for (int i=0;i<(grand?4:1);i++)
            {
                var d = (i*Pi*.5f+spin).ToRotationVector2();
                var foot = grand ? p+d*new Vector2(81,26) : p;
                Vector2 top = foot + Up*(208+30*i);
                if(t<0) Beam(top,Vector2.Lerp(top,foot,k*k),Jade,9,.74f);
                else Fork(top,foot,1.2f,seed+i+t/2,Jade,fade);
            }
            if (t>=0)
            {
                Beam(p+Up*188,p,grand?Red:Jade,49,fade);
                Shatter(p,t,seed,grand?1.6f:.94f,Jade);
            }
            return;
        }
        if (t<0 && !sprites)
        {
            var hand=origin+axis*23;
            Orbit(hand,22,9,k*Pi,Tau,4,Jade,.8f,axis.ToRotation());
            Glow(hand,new Vector2(59),Jade,.54f);
            if (bright) Orbit(origin,58,58,-k*Pi,Tau*.78f,11,Pearl,.78f);
        }
        if (heavy)
        {
            if (!sprites && t<=2)
            {
                Orbit(origin,61,17,k*Tau,Tau*.9f,13,bright?Pearl:Jade,.8f,-.22f*face);
                Orbit(p,72,17,-k*Tau,Tau,6,Jade,1);
                Arc(origin+Up*30,p+Up*166,Jade,4,19,jitter,.65f);
            }
            if (sprites && t<4)
            {
                float f = Sat((t+10)/10f);
                Vector2 d = new Vector2(.29f*face,1).SafeNormalize(Vector2.UnitY);
                Blade(p - d*(220*(1-f*f)),d,144,Sat((t+14)/5f)*Sat(1-t/4f),true);
            }
            Column(p,t,jitter,bright?1.4f:1.08f,bright,true,sprites);
            return;
        }

        int count = move switch { Stroke.One=>1, Stroke.Two=>2, Stroke.Three=>2, Stroke.Four=>3,
            Stroke.LightTwo=>3, _=>2 };
        for (int i=0; i<count; i++)
        {
            float sign = i==0 ? 1 : -1;
            float u = Sat(k*1.2f-i*.09f);
            Vector2 a = origin + axis*23 - side*16;
            Vector2 bend = Vector2.Zero;
            switch(move)
            {
                case Stroke.One: bend = -side*18; break;
                case Stroke.Two: a+=side*sign*31; bend=side*sign*79; break;
                case Stroke.Three: a=p-axis*151+side*sign*114; break;
                case Stroke.Four: a=p+new Vector2((i-1)*94,-202+23*Math.Abs(i-1)); break;
                case Stroke.LightOne: a+=side*sign*41; bend=side*sign*105; break;
                case Stroke.LightTwo: a=p+new Vector2((i-1)*91,-251); break;
                default: a=p+new Vector2(-188*face,sign*136); bend=side*sign*31; break;
            }
            Vector2 Point(float v) => Vector2.Lerp(a,p,v)+bend*(4*v*(1-v));
            Vector2 dir=(Point(u)-Point(u-.02f)).SafeNormalize(axis);
            Vector2 head=Point(u)+dir*(Math.Max(0,t)*8);
            if (sprites)
            {
                if (t<6)
                {
                    Blade(head,dir,bright?90:67,Sat(1-t/6f),i!=0||bright);
                    Brush(head-Normal(dir)*9*sign,head-dir*112-Normal(dir)*16*sign,10,6,fade,(int)sign,false);
                }
                continue;
            }
            PathLight(a,p,bend,u,bright,fade);
            if (t<5) Arc(head-dir*70,head,Jade,4.8f,10,jitter+i,fade);
        }
        if (sprites) return;
        if (t>=0)
        {
            if (move is Stroke.Three or Stroke.LightThree)
                for (int i=-1; i<=1;i+=2)
                {
                    var v = new Vector2(83*face,i*67);
                    Beam(p-v,p+v,Jade,16,fade);
                }
            Shatter(p,t,seed,bright?1.15f:.78f,Jade);
        }
    }

    private static void PathLight(Vector2 a, Vector2 p, Vector2 bend, float u, bool bright, float fade)
    {
        Span<Vector2> path=stackalloc Vector2[18];
        for (int j=0;j<path.Length;j++)
        {
            float f = u*(1-j/17f);
            path[j]=Vector2.Lerp(a,p,f)+bend*(4*f*(1-f));
        }
        Silk(path,bright ? 34 : 23,Jade,fade,0);
        Silk(path,6,Pearl,fade,1);
        Glow(path[0],new Vector2(61),Jade,fade);
    }

    private static void Column(Vector2 p,int t,int seed,float size,bool storm,bool final,bool sprites)
    {
        float f=Sat(1-t/13f), warm=Sat(1+t/11f);
        if (warm<=0) return;
        float h=final ? 400 : 240;
        Vector2 top=p+Up*h;
        if (sprites)
        {
            if (t<0 || !final || f<=0) return;
            for(int i=-1; i<=1; i+=2)
            {
                Vector2 b = p+new Vector2(i*size*13,7);
                Brush(b,b+new Vector2(i*size*11,-h*.88f),size*(28+6*MathF.Sin(t*.5f))*i,12*size,.92f*f,i,storm);
                Brush(b,b+new Vector2(i*size*68,-89*size),-17*i,14*size,.87f*f,i,false);
                Brush(b,b+new Vector2(i*size*42,-110*size),17*i,10*size,.96f*f,i,false);
            }
            if (storm)
            {
                Brush(p,top,23,12*size,f,1,true);
                Cut(p,top,Red,3*size,f);
                Cut(p,top,Pearl,1,f);
            }
            return;
        }
        if (t<0)
        {
            Arc(top,Vector2.Lerp(top,p,warm),Jade,6*size,19,seed,warm);
            Flash(p,new Vector2(70,21),Pearl,warm);
            return;
        }
        if (f>0)
        {
            Fork(top,p,size,seed,Jade,f);
            if (final)
            {
                for (int i=-1; i<=1; i+=2)
                {
                    var offset = new Vector2(i*(storm ? 72 : 36)*size,-43);
                    Fork(top+offset,p+offset*.43f,.87f*size,seed+i*97,Jade,f);
                }
                Beam(top,p,storm?Red:Jade,size*48,f);
                Mist(p,new Vector2(230,116)*size,1-f,Blue,.68f*f);
            }
        }
        Shatter(p,t,seed,size,Jade);
    }
}
