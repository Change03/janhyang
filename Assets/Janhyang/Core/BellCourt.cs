using System;
using System.Threading.Tasks;

namespace Janhyang
{
    sealed partial class Shapes
    {
        void Tile(float a, float b, float r0, float r1, float y, int color)
        {
            Quad(Place(Room.Sin(a) * r0, y, Room.Cos(a) * r0), Place(Room.Sin(b) * r0, y, Room.Cos(b) * r0), Place(Room.Sin(b) * r1, y, Room.Cos(b) * r1), Place(Room.Sin(a) * r1, y, Room.Cos(a) * r1), color);
        }

        void Bell(float scale)
        {
            float[] rad =
            {
                1.22f,
                1.28f,
                1.23f,
                1.11f,
                .94f,
                .83f,
                .70f,
                .48f,
                .34f
            };
            float[] elev =
            {
                1.87f,
                1.98f,
                2.13f,
                2.24f,
                3.18f,
                3.43f,
                3.53f,
                3.63f,
                3.73f
            };
            int[] colors =
            {
                0xA87446,
                0x756549,
                0xC49A61,
                0x7A8067,
                0xAE8D57,
                0x676951,
                0xC1A572,
                0x5C6355
            };
            for (int i = 0; i < colors.Length; i++)
                Taper(0, elev[i] * scale, 0, rad[i] * scale, rad[i] * scale, rad[i + 1] * scale, rad[i + 1] * scale, (elev[i + 1] - elev[i]) * scale, 0, 0, colors[i]);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Room.Tau / 16;
                for (int row = 0; row < 3; row++)
                {
                    float radius = (1.06f - row * .043f) * scale;
                    Taper(Room.Sin(a) * radius, (2.51f + row * .16f) * scale, Room.Cos(a) * radius, .056f * scale, .056f * scale, .032f * scale, .032f * scale, .055f * scale, 0, 0, 0xC4A36B);
                }
            }

            Beam(new V3(0, 3.72f * scale, 0), new V3(0, 4.55f * scale, 0), .11f * scale, .13f * scale, 0x483C37);
        }

        void Pavilion(float width, float height, bool withBell)
        {
            const int wood = 0x693F37, brass = 0xD1A46D, roof = 0x384955, trim = 0x71908F;
            for (int side = -1; side <= 1; side += 2)
                for (int back = -1; back <= 1; back += 2)
                {
                    float x = side * (width - .42f), z = back * .99f;
                    Taper(x, 0, z, .31f, .32f, .27f, .28f, .38f, 0, 0, 0x7A796F);
                    Taper(x, .38f, z, .202f, .202f, .17f, .17f, height - .38f, 0, 0, wood);
                    Taper(x, .58f, z, .212f, .212f, .212f, .212f, .07f, 0, 0, brass);
                    Box(x, height - .34f, z, .63f, .12f, .61f, 0x426962);
                    Box(x, height - .22f, z, .85f, .18f, .72f, wood);
                    Box(x, height - .07f, z, 1.02f, .15f, .84f, brass);
                    Beam(new V3(x, height - .78f, z), new V3(x - side * .79f, height - .12f, z), .115f, .13f, wood);
                }

            Box(0, height + .06f, 0, width * 2, .20f, 2.58f, 0x49645C);
            Box(0, height + .28f, 0, width * 2 + .32f, .14f, 2.76f, 0xA87553);
            for (int face = -1; face <= 1; face += 2)
            {
                for (int part = 0; part < 16; part++)
                {
                    float x0 = width * (part / 8f - 1) * 1.18f, x1 = width * ((part + 1) / 8f - 1) * 1.18f;
                    float bend0 = (float)Math.Pow(Math.Abs(part / 8f - 1), 3), bend1 = (float)Math.Pow(Math.Abs((part + 1) / 8f - 1), 3);
                    var edge0 = new V3(x0, height + .45f + .66f * bend0, face * (1.83f + .26f * bend0));
                    var edge1 = new V3(x1, height + .45f + .66f * bend1, face * (1.83f + .26f * bend1));
                    var mid0 = new V3(x0 * .93f, height + .78f + .36f * bend0, face * 1.12f);
                    var mid1 = new V3(x1 * .93f, height + .78f + .36f * bend1, face * 1.12f);
                    var ridge0 = new V3(x0 * .82f, height + 1.5f + .20f * bend0, 0);
                    var ridge1 = new V3(x1 * .82f, height + 1.5f + .20f * bend1, 0);
                    int tile = part % 2 == 0 ? roof : 0x415662;
                    Ribbon(edge0, edge1, mid0, tile);
                    Ribbon(edge1, mid1, mid0, tile);
                    Ribbon(mid0, mid1, ridge0, 0x526B72);
                    Ribbon(mid1, ridge1, ridge0, 0x526B72);
                    Beam(edge0, edge1, .085f, .085f, trim);
                    if (part % 2 == 0)
                        Beam(edge0, mid0, .038f, .047f, 0x7B8B87);
                }
            }

            Box(0, height + 1.48f, 0, width * 1.86f, .13f, .13f, trim);
            if (withBell)
                Bell(height / 4.55f);
            else
                for (int i = -1; i <= 1; i += 2)
                    Lantern(i * (width - .66f), height - .07f, -1.17f);
        }

        void Lantern(float x, float top, float z)
        {
            Beam(new V3(x, top, z), new V3(x, top - .30f, z), .031f, .031f, 0x51453D);
            Taper(x, top - .87f, z, .16f, .16f, .25f, .25f, .19f, 0, 0, 0xD89954);
            Taper(x, top - .68f, z, .25f, .25f, .225f, .225f, .32f, 0, 0, 0xFFD996);
            Taper(x, top - .36f, z, .225f, .225f, .14f, .14f, .08f, 0, 0, 0xA97146);
            Box(x, top - .95f, z, .055f, .12f, .055f, 0xAC5E42);
        }

        void Needles(float x, float y, float z, float span, float phase)
        {
            for (int tier = 0; tier < 2; tier++)
            {
                float r = span * (1 - tier * .28f);
                var crown = new V3(x, y + r * .30f + tier * r * .14f, z);
                for (int i = 0; i < 14; i++)
                {
                    float a = Room.Tau * i / 14 + phase, b = Room.Tau * (i + 1) / 14 + phase;
                    float ra = r * (.88f + .14f * Room.Sin(a * 3 + phase)), rb = r * (.88f + .14f * Room.Sin(b * 3 + phase));
                    var edge = new V3(x + Room.Cos(a) * ra, y - .08f * ra + tier * .22f, z + Room.Sin(a) * ra * .76f);
                    var next = new V3(x + Room.Cos(b) * rb, y - .08f * rb + tier * .22f, z + Room.Sin(b) * rb * .76f);
                    int shade = (i + tier) % 3 == 0 ? 0x475D54 : tier == 1 ? 0x415950 : 0x334A46;
                    Ribbon(crown, edge, next, shade);
                    var fingers = new V3((edge.X + next.X) * .5f + Room.Cos(a) * r * .12f, (edge.Y + next.Y) * .5f - r * .08f, (edge.Z + next.Z) * .5f + Room.Sin(a) * r * .09f);
                    Ribbon(edge, fingers, next, Shade(shade, .83f));
                }
            }
        }

        void CliffPine(float scale, float seed)
        {
            var basePoint = new V3(0, -.25f, 0);
            var elbow = new V3(.41f * scale, 1.42f * scale, -.13f);
            var tip = new V3(.18f * scale, 3.72f * scale, .17f);
            Limb(basePoint, elbow, .22f * scale, .137f * scale, 0x5F4943);
            Limb(elbow, tip, .14f * scale, .062f * scale, 0x624F47);
            for (int i = 0; i < 6; i++)
            {
                float h = i / 6f, a = seed + i * 2.4f, reach = (1.72f - h * .95f) * scale;
                var fork = V3.Mix(elbow, tip, .12f + .81f * h);
                var end = new V3(fork.X + Room.Cos(a) * reach, fork.Y + (.20f + h * .28f) * scale, fork.Z + Room.Sin(a) * reach);
                Limb(fork, end, .078f * scale, .037f * scale, 0x604E44);
                Needles(end.X, end.Y, end.Z, reach * .81f + .23f * scale, a);
            }

            Needles(tip.X, tip.Y, tip.Z, .84f * scale, seed);
        }

        static Shapes BellTerrace()
        {
            var s = new Shapes();
            const int basalt = 0x525F69, slate = 0x75808A, brass = 0xBD975D;
            s.Wall(10.92f, -2.8f, 0, 72, basalt);
            s.Ring(0, -.016f, 0, 0, 11.00f, 0x444F5A, 96);
            int[] stones =
            {
                0x96A1A2,
                0xA1A9A7,
                0x8D9CA1,
                0xA3A8A1,
                0x929C9B
            };
            for (int row = 0; row < 8; row++)
            {
                float inner = .05f + row * 1.36f;
                int count = 12 + row * 4;
                for (int k = 0; k < count; k++)
                {
                    float offset = (row % 2) * .46f;
                    s.Tile((k + offset + .014f) * Room.Tau / count, (k + 1 + offset - .014f) * Room.Tau / count, inner + .018f, inner + 1.342f, -.008f, stones[(k * 17 + 3 * row) % stones.Length]);
                }
            }

            s.Ring(0, .001f, 0, 8.50f, 8.64f, brass, 96);
            s.Ring(0, .006f, 0, 3.13f, 3.22f, 0xCBA679, 64);
            s.Ring(0, .008f, 0, 1.45f, 1.53f, 0xCF9D64, 48);
            for (int i = 0; i < 64; i++)
            {
                float a = i * Room.Tau / 64;
                s.Tile(a - .009f, a + .009f, 8.34f, 8.47f, .003f, i % 4 == 0 ? 0xECD6A6 : 0x586A70);
                if (i % 4 == 0)
                    s.Tile(a - .013f, a + .013f, 2.87f, 3.11f, .004f, brass);
            }

            for (int i = 0; i < 3; i++)
            {
                Point2 gate = Venue.Gate(i);
                float a = i * Room.Tau / 3;
                s.Basis(gate.X, 0, gate.Z, a);
                s.Box(0, .009f, 0, 1.68f, .011f, .14f, Room.Colors[i]);
                for (int j = 0; j <= i; j++)
                    s.Box((j - i * .5f) * .23f, .013f, -.19f, .12f, .01f, .18f, 0xE9CC92);
            }

            foreach (var b in Venue.All[Venue.BellCourt].Cover)
            {
                s.Basis(b.X, 0, b.Z, 0);
                s.Box(0, 0, 0, 2 * b.W, .14f, 2 * b.D, basalt);
                s.Box(0, .14f, 0, 2 * b.W - .06f, b.H - .35f, 2 * b.D - .06f, slate);
                s.Box(0, b.H - .36f, 0, 2 * b.W, .075f, 2 * b.D, 0xA28557);
                s.Box(0, b.H - .21f, 0, 2 * b.W, .21f, 2 * b.D, 0xB5B4A6);
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int j = -2; j <= 2; j++)
                    {
                        float px = j * b.W * .32f;
                        s.Beam(new V3(px - .095f, b.H * .46f, sign * (b.D - .024f)), new V3(px + .095f, b.H * .46f + .13f, sign * (b.D - .024f)), .049f, .055f, 0x4E6970);
                    }
            }

            for (int k = 0; k < 42; k++)
            {
                float a = k * Room.Tau / 42, b = (k + 1) * Room.Tau / 42;
                s.Basis(0, 0, 0, 0);
                var left = new V3(Room.Sin(a) * 10.94f, .54f, Room.Cos(a) * 10.94f);
                var right = new V3(Room.Sin(b) * 10.94f, .54f, Room.Cos(b) * 10.94f);
                s.Beam(left, right, .10f, .13f, 0x72584B);
                left.Y = right.Y = .24f;
                s.Beam(left, right, .065f, .065f, 0x8A7964);
                s.Basis(left.X, 0, left.Z, a);
                s.Taper(0, 0, 0, .125f, .125f, .10f, .10f, .72f, 0, 0, 0x6B6F70);
                s.Taper(0, .72f, 0, .116f, .116f, .055f, .055f, .09f, 0, 0, brass);
            }

            for (int i = 0; i < 3; i++)
            {
                float yaw = .22f + i * Room.Tau / 3;
                s.Basis(Room.Sin(yaw) * 14.3f, 0, Room.Cos(yaw) * 14.3f, yaw);
                s.Box(0, -1.6f, 0, 7.8f, 1.6f, 3.95f, basalt);
                s.Pavilion(i == 0 ? 3.55f : 2.8f, i == 0 ? 5.05f : 3.55f, i == 0);
            }

            for (int i = 0; i < 5; i++)
            {
                float a = .96f + i * Room.Tau / 5;
                s.Basis(Room.Sin(a) * 12.45f, -.35f, Room.Cos(a) * 12.45f, a);
                s.Taper(0, -1.9f, 0, 2.0f, 1.9f, 1.63f, 1.59f, 1.92f, .14f, -.10f, 0x686C6E);
                s.CliffPine(i % 2 == 0 ? 1.38f : 1.13f, .73f * i);
            }

            s.Basis(0, 0, 0, 0);
            return s;
        }
    }

    public partial class Scene
    {
        const int SkyWidth = 1536, SkyHeight = 512;
        int[] bellSky;
        public void SetBellSky(byte[] colors)
        {
            if (colors == null || colors.Length != SkyWidth * SkyHeight * 3)
                return;
            bellSky = new int[SkyWidth * SkyHeight];
            for (int i = 0, n = 0; i < bellSky.Length; i++, n += 3)
                bellSky[i] = RGB((colors[n] << 16) | (colors[n + 1] << 8) | colors[n + 2]);
            const int feather = 52;
            for (int row = 0; row < SkyHeight; row++)
                for (int offset = 0; offset < feather; offset++)
                {
                    int left = row * SkyWidth + offset, right = (row + 1) * SkyWidth - offset - 1;
                    float w = (1 - (float)offset / feather) * .5f;
                    int first = bellSky[left], last = bellSky[right];
                    bellSky[left] = BlendSky(first, last, w);
                    bellSky[right] = BlendSky(last, first, w);
                }
        }

        static int BlendSky(int a, int b, float weight)
        {
            float keep = 1 - weight;
            int red = (int)(((a >> 16) & 255) * keep + ((b >> 16) & 255) * weight);
            int green = (int)(((a >> 8) & 255) * keep + ((b >> 8) & 255) * weight);
            int blue = (int)((a & 255) * keep + (b & 255) * weight);
            return RGB((red << 16) | (green << 8) | blue);
        }

        void SkyUV(float side, float rise, float forward, float bearing, out float u, out float v)
        {
            u = SkyWidth * (.59f + (bearing + (float)Math.Atan2(side, forward)) / Room.Tau);
            v = SkyHeight * (.525f - (float)Math.Atan2(rise, Math.Sqrt(forward * forward + side * side)) / 2.12f);
        }

        void BellHorizon()
        {
            float bearing = (float)Math.Atan2(sy, cy);
            float lsp = sp, lcp = cp;
            int w = Width;
            int[] sky = bellSky;
            Parallel.For(0, Height, row =>
            {
                float rise = lsp + ry[row] * lcp, forward = lcp - ry[row] * lsp;
                for (int col = 0; col < w; col += 12)
                {
                    int end = Math.Min(w, col + 12), start = row * w + col;
                    if (depth[start] > 0 && depth[row * w + end - 1] > 0 && end - col > 2 && depth[start + (end - col) / 2] > 0)
                    {
                        bool solid = true;
                        for (int k = 1; k < end - col - 1; k++)
                            if (depth[start + k] <= 0)
                            {
                                solid = false;
                                break;
                            }

                        if (solid)
                            continue;
                    }

                    float u, v, u2, v2;
                    SkyUV(rx[col], rise, forward, bearing, out u, out v);
                    SkyUV(rx[end - 1], rise, forward, bearing, out u2, out v2);
                    float step = Math.Max(1, end - col - 1), du = u2 - u;
                    if (du > SkyWidth * .5f)
                        du -= SkyWidth;
                    if (du < -SkyWidth * .5f)
                        du += SkyWidth;
                    du /= step;
                    float dv = (v2 - v) / step;
                    for (int at = col; at < end; at++, u += du, v += dv)
                    {
                        int idx = row * w + at;
                        if (depth[idx] > 0)
                            continue;
                        int tx = ((int)u % SkyWidth + SkyWidth) % SkyWidth, ty = (int)Room.Clamp(v, 0, SkyHeight - 1);
                        if (sky != null)
                            Pixels[idx] = sky[ty * SkyWidth + tx];
                        else
                        {
                            float warm = 1 - Math.Min(1, Math.Abs(ty / (float)SkyHeight - .55f) * 2.1f);
                            Pixels[idx] = RGB(((int)(80 + 150 * warm) << 16) | ((int)(109 + 63 * warm) << 8) | (int)(152 + 6 * warm));
                        }
                    }
                }
            });
        }

        void CourtBanners(float time)
        {
            for (int k = 0; k < 6; k++)
            {
                float yaw = (k + .54f) * Room.Tau / 6;
                actors.Basis(Room.Sin(yaw) * 11.25f, 0, Room.Cos(yaw) * 11.25f, yaw);
                actors.Beam(new V3(0, 0, 0), new V3(0, 3.0f, 0), .055f, .06f, 0x795E45);
                actors.Beam(new V3(-.05f, 2.9f, 0), new V3(.82f, 2.9f, 0), .055f, .065f, 0xC29D66);
                int tint = k % 2 == 0 ? 0x497F82 : 0xAF694F;
                for (int strip = 0; strip < 6; strip++)
                {
                    float t = strip / 6f, nt = (strip + 1) / 6f;
                    float w = t * .28f * Room.Sin(time * 2.4f + k + strip * .64f), nw = nt * .28f * Room.Sin(time * 2.4f + k + (strip + 1) * .64f);
                    var a = new V3(.09f + t * .11f, 2.84f - t * 1.45f, w);
                    var b = new V3(.73f + t * .05f, 2.84f - t * 1.43f, w + .035f);
                    var c = new V3(.73f + nt * .05f, 2.84f - nt * 1.43f, nw + .035f);
                    var d = new V3(.09f + nt * .11f, 2.84f - nt * 1.45f, nw);
                    int color = strip == 1 || strip == 5 ? 0xD7B17A : tint;
                    actors.Ribbon(a, b, c, color);
                    actors.Ribbon(a, c, d, color);
                }
            }

            actors.Basis(0, 0, 0, 0);
        }
    }
}
