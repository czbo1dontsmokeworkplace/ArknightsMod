using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

internal sealed partial class CrazelyseonOrrery
{
    private const float Camera = 2.34f;
    private const int BatchSize = 4096;
    private int count;
    private FacetVertex[] faces;
    private short[] indices;
    private GraphicsDevice target;

    private readonly struct FacetVertex(Vector3 point, Vector3 normal, Color material, Vector2 uv) : IVertexType
    {
        private readonly Vector3 point = point;
        private readonly Vector3 normal = normal;
        private readonly Color material = material;
        private readonly Vector2 uv = uv;
        private static readonly VertexDeclaration Format = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(28, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));
        VertexDeclaration IVertexType.VertexDeclaration => Format;
    }

    private readonly struct Orbit
    {
        public readonly Vector3 Normal;
        private readonly Vector3 right, up;

        public Orbit(float roll, float tilt)
        {
            (float s, float c) = SinCos(roll);
            (float a, float b) = SinCos(tilt);
            right = new Vector3(c, s, 0);
            up = new Vector3(-s * b, c * b, a);
            Normal = Vector3.Cross(right, up);
        }

        public Vector3 Radial(float angle)
        {
            (float s, float c) = SinCos(angle);
            return right * c + up * s;
        }
    }

    private void DrawMechanism(GraphicsDevice g)
    {
        if (faces == null)
        {
            faces = new FacetVertex[4 * BatchSize];
            indices = new short[6 * BatchSize];
            for (int i = 0, j = 0; i < BatchSize; i++, j += 6)
            {
                indices[j] = indices[j + 3] = (short)(4 * i);
                indices[j + 1] = (short)(4 * i + 1);
                indices[j + 2] = indices[j + 4] = (short)(4 * i + 2);
                indices[j + 5] = (short)(4 * i + 3);
            }
        }
        count = 0;
        target = g;
        g.DepthStencilState = DepthStencilState.Default;
        material.CurrentTechnique.Passes[1].Apply();
        BuildHypercube();
        BuildRings();
        BuildPassage();
        BuildDebris();
        Flush();
    }

    private void Flush()
    {
        if (count == 0) return;
        target.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, faces, 0, count * 4, indices, 0, count * 2);
        count = 0;
    }

    // Every panel has a real front, back and milled edges. Keep the geometry
    // unsorted; the private depth buffer handles intersecting orbital planes.
    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color finish)
    {
        if (count == BatchSize) Flush();
        Vector3 normal = Vector3.Cross(b - a, d - a);
        normal /= Sqrt(Max(normal.LengthSquared(), 1e-18f));
        int v = 4 * count++;
        faces[v] = new(a, normal, finish, Vector2.Zero);
        faces[v + 1] = new(b, normal, finish, Vector2.UnitX);
        faces[v + 2] = new(c, normal, finish, Vector2.One);
        faces[v + 3] = new(d, normal, finish, Vector2.UnitY);
    }

    // Interleaving black-glass vanes. A solid tapered blade changes both
    // depth and width as it fans open. There is no circular wire or rail
    // connecting the tips, even at a nearly edge-on camera angle.
    private void Vanes(Orbit plane, Vector3 center, float radius, float span, float rotation,
        int blades, float hue, float opening)
    {
        if (radius < .01f || span < .003f) return;
        Color enamel = new(.86f, .035f, hue, .14f);
        Color underside = new(.43f, .016f, 1 - hue, .04f);
        Color glass = new(.94f, .095f, hue, .27f);
        Color light = new(1f, .34f, hue, .21f);
        float sector = Tau / blades;
        for (int i = 0; i < blades; i++)
        {
            float angle = rotation + sector * i;
            float beat = .5f + .5f * Sin(angle * 3 - time * .62f);
            float length = span * (.9f + .32f * beat + .33f * opening);
            Vector3 at = plane.Radial(angle);
            Vector3 across = Vector3.Cross(plane.Normal, at);
            Vector3 axis = plane.Normal * length;
            Vector3 root = center + at * radius + axis * ((beat - .5f) * .76f);
            Vector3 left = root - at * (.51f * length) + across * (.21f * length);
            Vector3 right = root + at * (.58f * length) - across * (.12f * length);
            Vector3 ridge = root + axis * (.35f + .36f * opening);
            Vector3 keel = root - axis * .26f;
            Vector3 tip = center + plane.Radial(angle + sector * (.61f + .18f * beat)) *
                (radius - length * (.76f - .65f * opening)) + axis * (.15f + .61f * beat);
            Vector3 heel = center + plane.Radial(angle - sector * .53f) *
                (radius + length * (.76f + .31f * beat)) - axis * (.57f + .42f * opening);
            Face(left, tip, tip, ridge, glass);
            Face(right, ridge, tip, tip, enamel);
            Face(left, ridge, heel, heel, enamel);
            Face(right, heel, heel, ridge, glass);
            Face(left, keel, tip, tip, underside);
            Face(right, tip, tip, keel, underside);
            Face(left, heel, heel, keel, underside);
            Face(right, keel, heel, heel, underside);

            // A narrow polished face on the inside catches travelling light.
            Vector3 bevel = Vector3.Lerp(left, ridge, .14f) + axis * .018f;
            Face(left, bevel, tip, tip, light);
            Face(left, heel, heel, bevel, light);
        }
    }

    // Bipyramids with unequal, offset tips. Each face catches light
    // individually, including when a blade turns edge-on to the camera.
    private void Crystal(Vector3 at, Vector3 tip, Vector3 baseTip, Vector3 span, Vector3 ridge, float hue, float energy)
    {
        Color sharp = new(.90f, energy, hue, .18f);
        Color dark = new(.37f, energy * .29f, hue, .09f);
        Color bevel = new(.88f, energy * .65f, 1 - hue, .56f);
        Vector3 a = at + span, b = at + ridge, c = at - span, d = at - ridge;
        Face(a, b, tip, tip, sharp);
        Face(b, c, tip, tip, dark);
        Face(c, d, tip, tip, bevel);
        Face(d, a, tip, tip, dark);
        Face(a, b, baseTip, baseTip, dark);
        Face(b, c, baseTip, baseTip, bevel);
        Face(c, d, baseTip, baseTip, dark);
        Face(d, a, baseTip, baseTip, sharp);
    }

    private void Crown(Orbit plane, Vector3 center, float r, float rotation, int points, float height, float hue)
    {
        if (height < .006f || r < .01f) return;
        for (int i = 0; i < points; i++)
        {
            float angle = rotation + Tau * i / points;
            Vector3 axis = plane.Radial(angle);
            Vector3 tangent = Vector3.Cross(plane.Normal, axis);
            Vector3 forward = plane.Normal * height;
            Vector3 along = axis * height;
            Vector3 across = tangent * height;
            Vector3 at = center + axis * r;
            float pulse = .5f + .5f * Sin(angle * 3 - time * 2);
            float reach = i % 2 == 0 ? 1.10f : .67f;
            Vector3 blade = along * reach + across * (.23f + .32f * charge);
            Crystal(at, at + blade, at - along * .41f, across * .226f, forward * .20f, hue, .025f);
            Crystal(at + forward * .12f, at + blade * .86f + forward * .17f, at - along * .29f,
                across * .054f, forward * .104f, 1 - hue, .27f + .41f * pulse);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pin = at + across * (.29f * side) + forward * .08f;
                Crystal(pin, pin + blade * .44f, pin - along * .17f, across * .045f, forward * .078f, hue, .11f);
            }
        }
    }

    private void BuildRings()
    {
        if (release > 0) return;
        float scale = (1 - collapse) * (1 - passage * .23f);
        if (scale < .01f) return;
        float third = Ramp(stage, 2, 1), fourth = Ramp(stage, 3, 1), fifth = Ramp(stage, 4, 1);
        float tilt = .94f + .29f * Sin(turn * 1.55f) - .51f * rebirth;
        float opening = .072f + charge * .23f + recoil * .77f + rebirth * .34f;
        float roll = -.40f + .43f * Sin(turn * .89f) + .61f * finale;
        float rotation = turn + .10f * charge + .072f * recoil;
        Orbit ecliptic = new(roll, tilt);
        Vector3 heart = new(0, 0, -passage * .72f);
        float radius = (1.44f - .22f * third + .09f * fifth) * scale;
        Vanes(ecliptic, heart, radius, .30f * scale, rotation, 12, .16f, opening);
        Crown(ecliptic, heart, radius * 1.045f, rotation, 12, (.19f + third * .16f + charge * .08f) * scale, .18f);

        if (third > .01f)
        {
            Orbit meridian = new(roll + 1.17f + .28f * Sin(turn), -.54f - .34f * Cos(turn * 1.17f) - .57f * (1 - third));
            float polar = scale * third;
            float r = (.99f + .22f * Sin(turn * .66f)) * scale + (1 - third) * 1.41f;
            Vanes(meridian, heart, r, .186f * polar, -rotation, 9, .85f, opening);
            Crown(meridian, heart, r, -rotation, 9, (.21f + charge * .16f) * polar, .87f);
        }
        if (fourth > .01f)
        {
            Orbit iris = new(-roll + turn * .44f, .22f + .48f * Sin(turn * 1.18f) + .64f * rebirth);
            float disc = fourth * scale;
            Vector3 offset = heart - Vector3.UnitZ * (.63f + (1 - fourth) * 2.2f);
            float r = (.94f - charge * .17f + recoil * .16f) * scale;
            Vanes(iris, offset, r, .29f * disc, .62f * rotation, 8, .72f, opening * 1.3f);
            Crown(iris, offset, r, .62f * rotation, 16, (.49f + fifth * .38f) * disc, .65f);
            if (fifth > .01f)
            {
                Orbit contra = new(roll - turn * .27f, -.83f + .44f * Sin(turn * 2.1f));
                float arm = fifth * scale;
                Vanes(contra, heart, .79f * scale, .14f * arm, -rotation * 1.35f, 11, .36f, opening);
                Crown(contra, heart, .79f * scale, -rotation * 1.35f, 11, .33f * arm, .37f);
            }
        }
    }

    // A tesseract has sixteen corners. Rotate in two planes involving W,
    // project into 3D, then let the regular camera and Z test do the rest.
    private void BuildHypercube()
    {
        float size = Horizon * 1.86f * Ramp(stage, 2.36f, 1.64f);
        if (size < .03f || release > 0) return;
        Span<Vector3> corners = stackalloc Vector3[16];
        (float s, float c) = SinCos(turn * 1.92f + .42f * charge);
        (float a, float b) = SinCos(.49f * Sin(turn * 1.42f) + .52f * recoil);
        Orbit frame = new(.39f + turn * .71f, .64f + .27f * Cos(turn * .87f));
        Vector3 qx = frame.Radial(0), qy = frame.Radial(PI / 2), qz = frame.Normal;
        float section = (.34f + .055f * Sin(turn * 2) + .15f * recoil) * size;
        for (int i = 0; i < 16; i++)
        {
            float x = (i & 1) == 0 ? -1 : 1;
            float y = (i & 2) == 0 ? -1 : 1;
            float z = (i & 4) == 0 ? -1 : 1;
            float w = (i & 8) == 0 ? -1 : 1;
            (x, w) = (x * c - w * s, x * s + w * c);
            (y, w) = (y * b - w * a, y * a + w * b);
            corners[i] = (qx * x + qy * y + qz * z) * (section / (1 - .308f * w));
        }
        float pin = size * .031f;
        for (int i = 0; i < 16; i++)
        {
            Vector3 from = corners[i];
            Crystal(from, from + qz * pin * 2, from - qz * pin * 2, qx * pin, qy * pin, .43f, .58f);
            for (int j = 1; j <= 8; j *= 2)
            {
                if ((i & j) != 0) continue;
                Vector3 to = corners[i | j];
                Vector3 axis = Vector3.Normalize(to - from);
                Vector3 side = Vector3.Normalize(Vector3.Cross(axis,
                    Abs(axis.Z) > .94f ? Vector3.UnitX : Vector3.UnitZ)) * (pin * .36f);
                Vector3 ridge = Vector3.Cross(side, axis);
                float hue = (i & 8) != 0 ? .19f : .75f;
                Color wire = new(.76f, j == 8 ? .21f : .39f, hue, .38f);
                Color shade = new(.42f, .12f, hue, .14f);
                Face(from - side, to - side, to + ridge, from + ridge, wire);
                Face(from + side, to + side, to + ridge, from + ridge, shade);
                Face(from + side, to + side, to - ridge, from - ridge, wire);
                Face(from - side, to - side, to - ridge, from - ridge, shade);
            }
        }
    }

    private void BuildPassage()
    {
        if (passage < .015f || release > 0) return;
        // A wrapped stack of gates: the next gate appears deep in the throat,
        // grows at an accelerating rate in perspective, then passes the camera.
        const int gates = 7;
        for (int i = 0; i < gates; i++)
        {
            float depth = (travel + i) % gates;
            float strength = Ramp(depth, 0, 1.1f) * (1 - Ramp(depth, gates - .8f, .8f)) * passage;
            if (strength < .01f) continue;
            float z = Camera - (gates - depth) * 1.17f;
            float twist = -turn * .32f + i * Tau / gates;
            Orbit plane = new(twist, .094f + .17f * Cos(i * 3.8f + turn));
            Vector3 axis = new(.13f * Cos(twist), .18f * Sin(twist), z);
            float r = .86f + .11f * Cos(twist * 3) + .34f * (1 - passage);
            Vanes(plane, axis, r, strength * .30f, twist, 8,
                .51f + .46f * Sin(i * 2), .28f + .61f * recoil);
            Crown(plane, axis, r, twist, 8, strength * .38f, .7f);
        }
    }

    private static float Seed(int i)
    {
        uint bits = unchecked((uint)(i + 41) * 2654435761u);
        bits ^= bits >> 16;
        bits = unchecked(bits * 2246822519u);
        return (bits >> 8) * (1f / 16777216f);
    }

    private void BuildDebris()
    {
        // No Main.rand or NPC state writes. Any shard is reconstructible from
        // its index, so pausing or skipping a draw never changes the pattern.
        float launch = Sqrt(release);
        for (int i = 0; i < 112; i++)
        {
            float seed = Seed(i);
            float alpha = Seed(i + 121);
            float theta = Seed(i + 263) * Tau + turn * (.24f + .54f * alpha) + collapse * 1.4f;
            float depth = (travel * (.21f + .21f * seed) + alpha * 5f) % 5f;
            float scale = Ramp(depth, 0, .78f) * (1 - Ramp(depth, 4.42f, .58f));
            float distance = (.84f + 1.06f * seed) * (1 - collapse) + launch * (.7f + 2.4f * alpha);
            float z = (depth - 2.87f) * (1 - collapse) + launch * (3.46f * seed - 1);
            float h = scale * (.009f + .072f * seed * seed) * (.80f + .75f * recoil + launch * 1.76f);
            if (h < .002f) continue;
            Vector3 at = new(Cos(theta) * distance, Sin(theta) * distance, z);
            Orbit spin = new(theta + Seed(i + 480) * Tau + turn, time * (.49f + alpha) + i);
            Vector3 axis = spin.Radial(time + i);
            Vector3 edge = Vector3.Cross(spin.Normal, axis);
            Crystal(at, at + axis * h, at - axis * h * .48f, edge * h * .29f,
                spin.Normal * h * .24f, seed, .046f + .092f * alpha);
        }
    }
}
