using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

// Only invoked on the render thread, before the world projectile sprite batch begins.
internal interface IEndfieldFx
{
    void DrawEndfieldFx();
}

[Autoload(Side = ModSide.Client)]
internal sealed partial class EndfieldFx : ModSystem
{
    private enum Layer { Mist, Freeze, PlasmaBurst, Bloom, Stream, Column, Spark, Facet, Flare }
    private sealed class Batch
    {
        internal VertexPositionColorTexture[] Data = new VertexPositionColorTexture[384];
        internal int Count;

        internal void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float u, float v, float state)
        {
            // A single bounded, reusable triangle list per material, even for multi-target bursts.
            if (Count >= 49152) return;
            if (Count + 6 > Data.Length) Array.Resize(ref Data, Data.Length * 2);
            Vector2 origin = Main.screenPosition;
            Data[Count] = new(new Vector3(a - origin, state), color, new Vector2(u, 0));
            Data[Count+1] = new(new Vector3(b - origin, state), color, new Vector2(u, 1));
            Data[Count+2] = new(new Vector3(c - origin, state), color, new Vector2(v, 0));
            Data[Count+3] = Data[Count+2];
            Data[Count+4] = Data[Count+1];
            Data[Count+5] = new(new Vector3(d - origin, state), color, new Vector2(v, 1));
            Count += 6;
        }
    }

    private static readonly Batch[] Batches = Array.ConvertAll(Enum.GetValues<Layer>(), _ => new Batch());
    private static Effect material;
    private static Texture2D field;

    public override void Load() => On_Main.DrawProjectiles += Render;

    public override void Unload()
    {
        On_Main.DrawProjectiles -= Render;
        var fx = material;
        var texture = field;
        material = null;
        field = null;
        Main.QueueMainThreadAction(() => { fx?.Dispose(); texture?.Dispose(); });
    }

    private void Render(On_Main.orig_DrawProjectiles orig, Main self)
    {
        if (!Main.gameMenu)
        {
            foreach (var batch in Batches) batch.Count = 0;
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.ModProjectile is IEndfieldFx art && Visible(p.Center, 1450))
                    art.DrawEndfieldFx();

            foreach (var batch in Batches)
                if (batch.Count > 0)
                {
                    Flush(self.GraphicsDevice);
                    break;
                }
        }
        orig(self);
    }

    private void Flush(GraphicsDevice device)
    {
        material ??= new Effect(device, Mod.GetFileBytes("Assets/Effects/EndfieldArts.fxc"));
        field ??= CreateField(device);
        var blend = device.BlendState;
        var depth = device.DepthStencilState;
        var raster = device.RasterizerState;
        var sampler = device.SamplerStates[0];
        var texture = device.Textures[0];
        var buffers = device.GetVertexBuffers();
        var indices = device.Indices;
        try
        {
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            device.RasterizerState = RasterizerState.CullNone;
            device.SamplerStates[0] = SamplerState.LinearWrap;
            var view = device.Viewport;
            material.Parameters["Transform"].SetValue(Main.GameViewMatrix.TransformationMatrix *
                Matrix.CreateOrthographicOffCenter(0, view.Width, view.Height, 0, -1, 1));
            material.Parameters["Clock"].SetValue(Main.GlobalTimeWrappedHourly);
            material.Parameters["Field"].SetValue(field);
            for (int i = 0; i < Batches.Length; i++)
            {
                var batch = Batches[i];
                if (batch.Count == 0) continue;
                material.CurrentTechnique.Passes[i].Apply();
                device.DrawUserPrimitives(PrimitiveType.TriangleList, batch.Data, 0, batch.Count / 3);
            }
        }
        finally
        {
            device.SetVertexBuffers(buffers);
            device.Indices = indices;
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            device.Textures[0] = texture;
            device.SamplerStates[0] = sampler;
            device.RasterizerState = raster;
            device.DepthStencilState = depth;
            device.BlendState = blend;
        }
    }

    private static bool Visible(Vector2 center, float pad)
    {
        Vector2 d = center - Main.screenPosition;
        return d.X >= -pad && d.X <= Main.screenWidth + pad && d.Y >= -pad && d.Y <= Main.screenHeight + pad;
    }

    private static Color Ink(Color color, float opacity)
    {
        color.A = (byte)(color.A * Math.Clamp(opacity, 0, 1));
        return color;
    }

    private static void Stamp(Layer layer, Vector2 center, Vector2 size, Color color, float opacity, float angle, float state = 0)
    {
        if (opacity < .004f || size.X <= 0 || size.Y <= 0 || !Visible(center, Math.Max(size.X, size.Y))) return;
        Vector2 axis = angle.ToRotationVector2();
        Vector2 dx = axis * (size.X * .5f), dy = new Vector2(-axis.Y, axis.X) * (size.Y * .5f);
        Batches[(int)layer].Quad(center-dx-dy, center-dx+dy, center+dx-dy, center+dx+dy, Ink(color, opacity), 0, 1, state);
    }

    internal static void Glow(Vector2 center, Vector2 size, Color color, float opacity=1, float angle=0) =>
        Stamp(Layer.Bloom, center, size, color, opacity, angle);
    internal static void Flash(Vector2 center, Vector2 size, Color color, float opacity=1, float angle=0) =>
        Stamp(Layer.Flare, center, size, color, opacity, angle);
    internal static void Frost(Vector2 center, Vector2 size, float progress, Color color, float opacity=1, float angle=0) =>
        Stamp(Layer.Freeze, center, size, color, opacity, angle, progress);
    internal static void Plasma(Vector2 center, Vector2 size, float progress, Color color, float opacity=1, float angle=0) =>
        Stamp(Layer.PlasmaBurst, center, size, color, opacity, angle, progress);
    internal static void Mist(Vector2 center, Vector2 size, float progress, Color color, float opacity=1, float angle=0) =>
        Stamp(Layer.Mist, center, size, color, opacity, angle, progress);
    internal static void Ice(Vector2 start, Vector2 tip, float width, Color color, float opacity=1, float seed=0) =>
        Stamp(Layer.Facet, (start + tip)*.5f, new Vector2(Vector2.Distance(start, tip), width), color, opacity,
            (tip - start).ToRotation(), seed - MathF.Floor(seed));
    internal static void Beam(Vector2 from, Vector2 to, Color color, float width, float opacity=1) =>
        Stamp(Layer.Column, (from + to)*.5f, new Vector2(Vector2.Distance(from, to), width), color, opacity, (to - from).ToRotation());

    internal static void Streak(Vector2 from, Vector2 to, Color color, float width, float opacity=1)
    {
        if (width <= 0 || opacity < .004f) return;
        Vector2 delta = to - from;
        Vector2 side = new Vector2(-delta.Y,delta.X).SafeNormalize(Vector2.UnitY) * (.5f * width);
        int steps=Math.Clamp((int)(delta.Length()/22f),1,12);
        Vector2 point=to, last=side;
        Color tint=Ink(color,opacity);
        for (int i=1;i<=steps;i++)
        {
            float u=i/(float)steps;
            Vector2 next=to-delta*u, tail=side*(1-u*.81f);
            Batches[(int)Layer.Stream].Quad(point-last, point+last, next-tail, next+tail, tint,(i-1f)/steps,u,0);
            point=next;
            last=tail;
        }
    }

    // Old positions are sampled in world space. Parameterise by travel distance, not update count.
    internal static void Trail(Projectile p, Color color, float width, float length, float opacity=1)
    {
        if (length <= 0 || width <= 0 || opacity < .004f) return;
        Span<Vector2> positions = stackalloc Vector2[65];
        Span<float> distance = stackalloc float[65];
        int n=1;
        distance[0]=0;
        positions[0]=p.Center;
        foreach (Vector2 old in p.oldPos)
        {
            if (n == positions.Length || old == Vector2.Zero) break;
            Vector2 next = old + p.Size*.5f;
            float step = Vector2.Distance(positions[n-1],next);
            if (!float.IsFinite(step) || step > 110) break;
            if (step < .45f) continue;
            float take = Math.Min(step, length-distance[n-1]);
            positions[n]=Vector2.Lerp(positions[n-1],next,take/step);
            distance[n]=distance[n-1]+take;
            n++;
            if (distance[n-1]>=length-.01f) break;
        }
        if (n<2) return;
        Ribbon(positions[..n], distance[..n], Layer.Stream, width, Ink(color,opacity), p.identity*.17f);
    }

    internal static void Arc(Vector2 from, Vector2 to, Color color, float width, float chaos, int seed, float opacity=1)
    {
        float len=Vector2.Distance(from,to);
        if (len < .5f || opacity < .004f || width<=0) return;
        int n=Math.Clamp((int)(len/11), 3, 64);
        Span<Vector2> path=stackalloc Vector2[n+1];
        Span<float> distance=stackalloc float[n+1];
        Vector2 normal=new Vector2(from.Y-to.Y,to.X-from.X)/len;
        float wave=Hash(seed)*6.28f;
        distance[0]=0;
        for (int i=0;i<=n;i++)
        {
            float u=i/(float)n;
            float noise=(Hash(seed+i*139)-.5f)*1.2f+.4f*MathF.Sin(9*u+wave);
            path[i]=Vector2.Lerp(from,to,u)+normal*(MathF.Sin(u*MathF.PI)*noise*Math.Min(chaos,len*.25f));
            if (i>0) distance[i]=distance[i-1]+Vector2.Distance(path[i-1],path[i]);
        }
        Ribbon(path,distance,Layer.Spark,width,Ink(color,opacity),Hash(seed));
    }

    internal static void Silk(ReadOnlySpan<Vector2> path, float width, Color color, float opacity, float phase)
    {
        if (path.Length<2 || opacity<.004f) return;
        Span<float> distance=stackalloc float[path.Length];
        distance[0]=0;
        for (int i=1;i<path.Length;i++) distance[i]=distance[i-1]+Vector2.Distance(path[i-1],path[i]);
        Ribbon(path,distance,Layer.Stream,width,Ink(color,opacity),phase,true);
    }

    private static void Ribbon(ReadOnlySpan<Vector2> path, ReadOnlySpan<float> dist, Layer layer, float width, Color color, float phase, bool freeTip=false)
    {
        if (dist[^1]<.1f) return;
        Vector2 a=default,b=default;
        float previous=0;
        for(int i=0;i<path.Length;i++)
        {
            float u=dist[i]/dist[^1];
            Vector2 d=path[Math.Min(i+1,path.Length-1)]-path[Math.Max(i-1,0)];
            Vector2 normal=new Vector2(-d.Y,d.X).SafeNormalize(Vector2.UnitY);
            float w=width*.5f*(layer==Layer.Stream ? MathF.Sqrt(1-u*.99f) : 1);
            // A free ribbon tapers at both ends. A projectile trail retains a full-width nose.
            if (freeTip) w *= MathHelper.SmoothStep(.01f,1f,u*7f);
            Vector2 c=path[i]-normal*w, e=path[i]+normal*w;
            if(i>0) Batches[(int)layer].Quad(a,b,c,e,color,previous,u,phase);
            a=c; b=e; previous=u;
        }
    }
}
