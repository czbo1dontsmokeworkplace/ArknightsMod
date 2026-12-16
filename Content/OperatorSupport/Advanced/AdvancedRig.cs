using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.OperatorSupport;

// A clip stores only deformed XY and opacity. Atlas UVs and draw order are shared by
// every frame with the same visible attachments. Vertices are in 1/4 source pixels.
public sealed partial class AdvancedRig
{
    internal sealed record Shape(Vector2[] UV, short[] Indices);
    internal readonly record struct Frame(Shape Shape, int Offset, Vector2 Socket);
    internal sealed record Clip(Frame[] Frames, float Strike)
    {
        internal Vector2 Anchor(float frame)
        {
            float t = Math.Clamp(frame, 0f, Frames.Length - 1);
            int i = (int)t;
            return Vector2.Lerp(Frames[i].Socket, Frames[Math.Min(i + 1, Frames.Length - 1)].Socket, t - i);
        }
    }
    private readonly Dictionary<string, Clip> clips = new();
    private readonly byte[] data;
    private readonly Texture2D atlas;
    private readonly VertexPositionColorTexture[] buffer;
    private static readonly Dictionary<int, AdvancedRig> rigs = new();
    private static BasicEffect shader;
    internal static AdvancedRig Get(int id)
    {
        if (!rigs.TryGetValue(id, out var rig))
            rigs[id] = rig = new AdvancedRig(AdvancedOperatorDispatcher.ArtName(id));
        return rig;
    }

    internal static void Clear()
    {
        rigs.Clear();
        var large = samples;
        var small = resolved;
        samples = resolved = null;
        Main.QueueMainThreadAction(() => { large?.Dispose(); small?.Dispose(); });
        var effect = shader;
        shader = null;
        if (effect != null) Main.QueueMainThreadAction(effect.Dispose);
    }

    // Bosses own their pose and render cell even when the same operator is summoned.
    internal AdvancedRig(string name) : this(ModContent.GetInstance<OperatorNativeCombatSystem>().Mod, name) { }

    public AdvancedRig(Mod mod, string name)
    {
        atlas = ModContent.Request<Texture2D>($"{mod.Name}/Assets/Advanced/{name}", AssetRequestMode.ImmediateLoad).Value;
        data = mod.GetFileBytes("Assets/Advanced/" + name + ".mesh");
        using var stream = new MemoryStream(data, writable:false);
        using var reader = new BinaryReader(stream);
        var shapes = new Shape[reader.ReadUInt16()];
        int max = 0;
        for (int i = 0; i < shapes.Length; i++)
        {
            var uv = new Vector2[reader.ReadUInt16()];
            var indices = new short[reader.ReadUInt16()];
            max = Math.Max(max, uv.Length);
            for (int j = 0; j < uv.Length; j++) uv[j] = new(reader.ReadSingle(), reader.ReadSingle());
            for (int j = 0; j < indices.Length; j++) indices[j] = reader.ReadInt16();
            shapes[i] = new(uv, indices);
        }
        buffer = new VertexPositionColorTexture[max];
        int count = reader.ReadUInt16();
        for (int i = 0; i < count; i++)
        {
            string label = reader.ReadString();
            var frames = new Frame[reader.ReadUInt16()];
            float strike = reader.ReadSingle() * 30f;
            for (int j = 0; j < frames.Length; j++)
            {
                var shape = shapes[reader.ReadUInt16()];
                var socket = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                frames[j] = new(shape, (int)stream.Position, socket);
                stream.Position += shape.UV.Length * 5;
            }
            clips.Add(label, new(frames, strike));
        }
        if (stream.Position != stream.Length) throw new InvalidDataException(name);
    }

    internal Clip Find(string name) => clips.GetValueOrDefault(name);
    private Vector2 Point(int i) => new(BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i)),
        BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i + 2)));

}
