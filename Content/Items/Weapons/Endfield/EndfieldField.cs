using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

internal sealed partial class EndfieldFx
{
    private static float Hash(int input)
    {
        uint x=unchecked((uint)input+0x9e3779b9u);
        x=(x^(x>>16))*0x7feb352du;
        x=(x^(x>>15))*0x846ca68bu;
        return ((x^(x>>16))>>8)*(1f/16777216f);
    }

    private static int Key(int x,int y,int mask) => (x & mask) + (y & mask)*197;
    private static float Noise(float x,float y,int cells)
    {
        int a=(int)x,b=(int)y,k=cells-1;
        float u=x-a,v=y-b;
        u=u*u*(3-2*u); v=v*v*(3-2*v);
        return MathHelper.Lerp(
            MathHelper.Lerp(Hash(Key(a,b,k)), Hash(Key(a+1,b,k)),u),
            MathHelper.Lerp(Hash(Key(a,b+1,k)), Hash(Key(a+1,b+1,k)),u),v);
    }

    // One seamless tile for every technique. The alpha channel stores a random value per
    // facet, not transparency, so the texture must not go through the PNG premultiplier.
    private static Texture2D CreateField(GraphicsDevice device)
    {
        const int side=192;
        Color[] pixels=new Color[side*side];
        for(int y=0;y<side;y++)
        for(int x=0;x<side;x++)
        {
            float u=x/(float)side, v=y/(float)side, density=0, ripple=0;
            for(int n=4;n<=64;n*=2)
            {
                float f=Noise(u*n,v*n,n);
                density+=f*(2f/n);
                ripple+=Math.Abs(f*2-1)/MathF.Sqrt(n);
            }
            Vector2 p=new(u*8,v*8);
            float nearest=10, second=10, grain=0;
            for(int j=(int)p.Y-1;j<=(int)p.Y+1;j++)
            for(int i=(int)p.X-1;i<=(int)p.X+1;i++)
            {
                int key=Key(i,j,7);
                Vector2 site=new(i+Hash(key),j+Hash(key+6143));
                float d=Vector2.DistanceSquared(site,p);
                if(d<nearest) {second=nearest;nearest=d;grain=Hash(key+2891);}
                else if(d<second) second=d;
            }
            float seam=Math.Max(0,1-10*(MathF.Sqrt(second)-MathF.Sqrt(nearest)));
            pixels[x+y*side]=new Color(density,seam,Math.Min(ripple,1f),grain);
        }
        var result=new Texture2D(device,side,side);
        result.SetData(pixels);
        return result;
    }
}
