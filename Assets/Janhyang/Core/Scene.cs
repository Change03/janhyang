using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Janhyang
{
    struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static V3 Mix(V3 a, V3 b, float t)
        {
            return new V3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }
    }

    struct Face
    {
        public V3 A, B, C;
        public int Color;
        public byte Plane;
        public Face(V3 a, V3 b, V3 c, int color)
        {
            A = a;
            B = b;
            C = c;
            Color = color;
            float ux=b.X-a.X, uy=b.Y-a.Y, uz=b.Z-a.Z, vx=c.X-a.X, vy=c.Y-a.Y, vz=c.Z-a.Z;
            float nx=Math.Abs(uy*vz-uz*vy), ny=Math.Abs(uz*vx-ux*vz), nz=Math.Abs(ux*vy-uy*vx);
            Plane = (byte)(ny>=nx && ny>=nz ? 0 : nx>nz ? 1 : 2);
        }
    }

    sealed partial class Shapes
    {
        public readonly List<Face> Faces = new List<Face>();
        float ox, oy, oz, sn, cs = 1;
        public void Basis(float x, float y, float z, float yaw)
        {
            ox = x;
            oy = y;
            oz = z;
            sn = Room.Sin(yaw);
            cs = Room.Cos(yaw);
        }

        V3 Place(float x, float y, float z)
        {
            return new V3(ox + x * cs + z * sn, oy + y, oz + z * cs - x * sn);
        }

        void Quad(V3 a, V3 b, V3 c, V3 d, int color)
        {
            Faces.Add(new Face(a, b, c, color));
            Faces.Add(new Face(a, c, d, color));
        }

        public static int Shade(int c, float f)
        {
            return ((int)(((c >> 16) & 255) * f) << 16) | ((int)(((c >> 8) & 255) * f) << 8) | (int)((c & 255) * f);
        }

        public void Box(float x, float y, float z, float w, float h, float depth, int color)
        {
            float a = x - w / 2, b = x + w / 2, l = z - depth / 2, r = z + depth / 2, hi = y + h;
            V3 p = Place(a, y, l), q = Place(b, y, l), s = Place(b, y, r), t = Place(a, y, r);
            V3 u = Place(a, hi, l), v = Place(b, hi, l), m = Place(b, hi, r), n = Place(a, hi, r);
            Quad(p, q, v, u, Shade(color, .88f));
            Quad(q, s, m, v, Shade(color, .72f));
            Quad(s, t, n, m, Shade(color, .94f));
            Quad(t, p, u, n, Shade(color, .80f));
            Quad(u, v, m, n, color);
            Quad(p, t, s, q, Shade(color, .76f));
        }

        public void Ring(float x, float y, float z, float inner, float outer, int color, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = Room.Tau * i / sides, b = Room.Tau * (i + 1) / sides;
                Quad(Place(x + Room.Sin(a) * inner, y, z + Room.Cos(a) * inner), Place(x + Room.Sin(a) * outer, y, z + Room.Cos(a) * outer), Place(x + Room.Sin(b) * outer, y, z + Room.Cos(b) * outer), Place(x + Room.Sin(b) * inner, y, z + Room.Cos(b) * inner), color);
            }
        }

        public void Beam(V3 a, V3 b, float width, float depth, int color)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
            float h = Room.Len(dx, dz), len = Room.Len(h, dy);
            if (len < .001f)
                return;
            float ux = h < .001f ? 1 : dz / h, uz = h < .001f ? 0 : -dx / h;
            float vx = dy * uz / len, vy = (dz * ux - dx * uz) / len, vz = -dy * ux / len;
            width *= .5f;
            depth *= .5f;
            V3 firstA = new V3(), firstB = new V3(), lastA = new V3(), lastB = new V3();
            for (int i = 0; i < 4; i++)
            {
                float u = (i == 0 || i == 3) ? -width : width, v = i < 2 ? -depth : depth;
                float ox = ux * u + vx * v, oy = vy * v, oz = uz * u + vz * v;
                V3 ca = Place(a.X + ox, a.Y + oy, a.Z + oz), cb = Place(b.X + ox, b.Y + oy, b.Z + oz);
                if (i == 0) { firstA = ca; firstB = cb; }
                else Quad(lastA, ca, cb, lastB, Shade(color, i == 3 ? 1f : i == 2 ? .80f : .61f));
                lastA = ca;
                lastB = cb;
            }
            Quad(lastA, firstA, firstB, lastB, Shade(color, .70f));
            V3 ac = Place(a.X, a.Y, a.Z), bc = Place(b.X, b.Y, b.Z);
            for (int i = 0; i < 4; i++)
            {
                float u = (i == 0 || i == 3) ? -width : width, v = i < 2 ? -depth : depth;
                float ox = ux * u + vx * v, oy = vy * v, oz = uz * u + vz * v;
                V3 ca = Place(a.X + ox, a.Y + oy, a.Z + oz), cb = Place(b.X + ox, b.Y + oy, b.Z + oz);
                Faces.Add(new Face(ac, lastA, ca, Shade(color, .67f)));
                Faces.Add(new Face(bc, cb, lastB, color));
                lastA = ca;
                lastB = cb;
            }
        }


        public void Wall(float r, float lo, float hi, int n, int color)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i - .5f) * Room.Tau / n, b = (i + .5f) * Room.Tau / n;
                Quad(Place(Room.Sin(a) * r, lo, Room.Cos(a) * r), Place(Room.Sin(b) * r, lo, Room.Cos(b) * r), Place(Room.Sin(b) * r, hi, Room.Cos(b) * r), Place(Room.Sin(a) * r, hi, Room.Cos(a) * r), Shade(color, .87f + .12f * Room.Cos(a + .8f)));
            }
        }

        void Taper(float x, float y, float z, float bw, float bd, float tw, float td, float h, float leanX, float leanZ, int color)
        {
            const int sides = 8;
            for (int i = 0; i < sides; i++)
            {
                float a = (i + .5f) * Room.Tau / sides, b = (i + 1.5f) * Room.Tau / sides;
                V3 l = Place(x + bw * Room.Sin(a), y, z + bd * Room.Cos(a)), r = Place(x + bw * Room.Sin(b), y, z + bd * Room.Cos(b));
                V3 topL = Place(x + leanX + tw * Room.Sin(a), y + h, z + leanZ + td * Room.Cos(a)), topR = Place(x + leanX + tw * Room.Sin(b), y + h, z + leanZ + td * Room.Cos(b));
                Quad(l, r, topR, topL, Shade(color, .80f + .18f * Room.Cos(a + .6f)));
                Faces.Add(new Face(topL, topR, Place(x + leanX, y + h, z + leanZ), color));
            }
        }

        void Digit(float x, float y, int n, int col)
        {
            int[] bits =
            {
                119,
                36,
                93,
                109
            };
            int mask = bits[n];
            if ((mask & 1) != 0)
                Box(x, y + .88f, -.325f, .44f, .085f, .03f, col);
            if ((mask & 2) != 0)
                Box(x - .185f, y + .49f, -.325f, .077f, .40f, .03f, col);
            if ((mask & 4) != 0)
                Box(x + .185f, y + .49f, -.325f, .077f, .40f, .03f, col);
            if ((mask & 8) != 0)
                Box(x, y + .43f, -.325f, .44f, .085f, .03f, col);
            if ((mask & 16) != 0)
                Box(x - .185f, y + .05f, -.325f, .077f, .40f, .03f, col);
            if ((mask & 32) != 0)
                Box(x + .185f, y + .05f, -.325f, .077f, .40f, .03f, col);
            if ((mask & 64) != 0)
                Box(x, y, -.325f, .44f, .085f, .03f, col);
        }

        public static Shapes BuildRoom(int site)
        {
            if(site==Venue.Harbor) return Shipyard();
            if(site==Venue.BellCourt) return BellTerrace();
            var s = new Shapes();
            var venue = Venue.All[site];
            s.Ring(0, -.016f, 0, 0, 11.65f, venue.Floor, 36);
            s.Wall(11.40f, 0, 5.75f, 18, venue.Wall);
            s.Ring(0, 5.72f, 0, 0, 11.7f, 0x516260, 36);
            s.Ring(0, 5.70f, 0, 0, 4.15f, 0xA9B9AC, 48);
            s.Ring(0, 5.68f, 0, 1.62f, 3.25f, 0xEAE8CC, 48);
            s.Wall(11.34f, 0, .21f, 18, 0x666F6B);
            s.Wall(11.32f, 3.66f, 3.75f, 18, 0xA9AFA6);
            s.Wall(11.31f, 4.96f, 5.25f, 18, 0x8C9790);
            for (int i = 0; i < 18; i++)
            {
                float a = Room.Tau * i / 18;
                s.Basis(Room.Sin(a) * 11.18f, 0, Room.Cos(a) * 11.18f, a);
                s.Box(1.90f, .21f, 0, .027f, 4.70f, .022f, 0xA2AAA2);
                s.Box(0, 3.94f, -.05f, 2.45f, .27f, .08f, 0x78847F);
                s.Box(0, 4.02f, -.107f, 2.17f, .10f, .025f, site == 1 ? 0xC7FFDF : 0xFFF3D3);
                if (site==1 && i%6!=0)
                {
                    s.Box(0,.29f,0,3.76f,3.03f,.13f,0x354841);
                    for (int j=-2;j<=2;j++)
                        for (int row=0;row<3;row++)
                        {
                            float lx=j*.70f,ly=.38f+row*.94f;
                            var l=s.Place(lx-.34f,ly,-.12f); var r=s.Place(lx+.34f,ly,-.12f);
                            var tr=s.Place(lx+.34f,ly+.88f,-.12f); var tl=s.Place(lx-.34f,ly+.88f,-.12f);
                            var tip=s.Place(lx-.11f,ly+.48f,-.54f);
                            s.Faces.Add(new Face(l,r,tip,0x324844));
                            s.Faces.Add(new Face(r,tr,tip,0x536B5D));
                            s.Faces.Add(new Face(tr,tl,tip,0x809483));
                            s.Faces.Add(new Face(tl,l,tip,0x485E51));
                        }
                }
                if (site==2 && i%6!=0)
                {
                    s.Box(0,.33f,-.1f,3.72f,1.57f,.11f,0x365650);
                    s.Beam(new V3(-1.92f,2.13f,-.25f),new V3(1.92f,2.13f,-.25f),.15f,.17f,0xAD8258);
                    s.Beam(new V3(-1.92f,2.49f,-.24f),new V3(1.92f,2.49f,-.24f),.085f,.09f,0x687F76);
                    s.Box(-1.15f,.24f,-.20f,.14f,3.15f,.14f,0x435952);
                    s.Box(.99f,.36f,-.22f,.40f,.25f,.10f,0xEEBA71);
                }
                if (site==0 && i % 3 != 0)
                {
                    s.Box(0, 1.48f, -.045f, 3.38f, 1.72f, .082f, 0x354747);
                    for (int j = 0; j < 8; j++)
                    {
                        float px = -1.49f + j * .42f;
                        s.Box(px, 1.53f, -.12f, .16f, 1.62f, .13f, j % 2 == 0 ? 0x697A73 : 0x566962);
                    }
                    s.Box(0, 1.43f, -.16f, 3.49f, .075f, .21f, 0xA9B8A8);
                }
                if (i % 6 == 0)
                {
                    s.Box(0, 0, -.11f, 2.85f, 2.96f, .23f, 0x5A6563);
                    s.Box(-.68f, .04f, -.248f, 1.32f, 2.76f, .07f, 0x7F8C87);
                    s.Box(.68f, .04f, -.248f, 1.32f, 2.76f, .07f, 0x8C9790);
                    s.Box(0, 2.62f, -.31f, 2.40f, .095f, .04f, Room.Colors[i / 6]);
                    s.Box(2.29f, .55f, -.18f, 1.58f, 2.00f, .20f, 0x99A49B);
                    s.Box(2.29f, 2.44f, -.30f, 1.58f, .11f, .02f, Room.Colors[i / 6]);
                    s.Digit(2.60f, 1.10f, 0, 0x43504D);
                    s.Digit(1.99f, 1.10f, 1 + i / 6, 0x43504D);
                    for (int j = 0; j <= i / 6; j++)
                        s.Box(-.33f + j * .21f, 3.14f, -.11f, .11f, .37f, .04f, 0x58625E);
                }
            }

            s.Basis(0, 0, 0, 0);
            s.Ring(0, .002f, 0, Room.Plate - .13f, Room.Plate + .04f, 0x8A6B59, 72);
            s.Ring(0, .001f, 0, 0, Room.Plate, 0x858F88, 64);
            for (int i = -14; i <= 14; i++)
            {
                float x = i * .21f, l = 2 * (float)Math.Sqrt(Math.Max(0, Room.Plate * Room.Plate - x * x));
                s.Box(x, .003f, 0, .025f, .005f, l, 0x525F5B);
            }

            for (int i = -3; i <= 3; i++)
            {
                float z = i * .8f;
                s.Box(0, .008f, z, 2 * (float)Math.Sqrt(Room.Plate * Room.Plate - z * z), .003f, .045f, 0x68766F);
            }

            s.Ring(0, .015f, 0, Room.Goal - .07f, Room.Goal + .05f, 0xDE704E, 64);
            s.Ring(0, .017f, 0, .08f, .18f, 0xC68061, 24);
            s.Ring(0, .002f, 0, 7.79f, 7.83f, 0xA4A99E, 72);
            for (int k = 0; k < 3; k++)
            {
                float a = k * Room.Tau / 3;
                s.Basis(0, 0, 0, a);
                s.Quad(s.Place(-1.85f, -.012f, 10.95f), s.Place(1.85f, -.012f, 10.95f),
                    s.Place(.70f, -.012f, 3.30f), s.Place(-.70f, -.012f, 3.30f), 0xDFDDC8);
                for (int side = -1; side <= 1; side += 2)
                {
                    s.Beam(new V3(side * 1.26f, -.009f, 10.72f), new V3(side * .58f, -.009f, 3.48f), .035f, .002f, 0x8E9A8F);
                    s.Box(side * 1.20f, 5.43f, 7.48f, .12f, .27f, 6.8f, 0x334644);
                }
                for (int tick = 0; tick < 8; tick++)
                    s.Box(-.49f + tick * .14f, .004f, 8.58f, .067f, .006f, .29f, Room.Colors[k]);
                for (int i = 0; i < 7; i++)
                    s.Box(0, .001f, 3.72f + i * .70f, .065f, .004f, .27f, 0xAAA99D);
                s.Box(0, 5.33f, 6.25f, .24f, .19f, 6.0f, 0x4F5A57);
                s.Box(0, 5.30f, 6.25f, .14f, .035f, 5.85f, 0xFFF5D8);
            }

            s.Basis(0, 0, 0, 0);
            if (site==0)
            {
                s.Ring(0, 4.75f, 0, 2.40f, 2.61f, 0x54615D, 54);
                s.Ring(0, 4.735f, 0, 2.47f, 2.54f, 0xFFF2CD, 54);
                s.Wall(2.61f, 4.76f, 4.97f, 48, 0x354A48);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Room.Tau / 6;
                    s.Basis(0, 0, 0, a);
                    s.Box(0, 4.95f, 2.5f, .055f, .76f, .055f, 0x414F4B);
                }
            }
            else if (site==1)
            {
                s.Basis(0,0,0,.34f);
                for(int i=-6;i<=6;i++)
                {
                    float xx=i*1.49f, span=2*(float)Math.Sqrt(111-xx*xx);
                    s.Box(xx,4.88f,0,.20f,.75f,span,0x394F49);
                    s.Box(xx+.13f,5.23f,0,.038f,.11f,span*.98f,0xC8E2C5);
                }
            }
            else
            {
                for(int i=-2;i<=2;i++)
                {
                    s.Beam(new V3(-8.0f,4.95f,i*3),new V3(8.0f,4.95f,i*3),.22f,.29f,0x44534B);
                    s.Box(i*2.8f,4.72f,0,.38f,.18f,3.7f,0x3E514B);
                    s.Box(i*2.8f,4.69f,0,.26f,.035f,3.5f,0xFBE1AA);
                }
            }
            for (int k = 0; k < venue.Cover.Length; k++)
            {
                var p = venue.Cover[k];
                s.Basis(p.X, 0, p.Z, 0);
                if (site != 0)
                {
                    if (site==1) s.Box(0,0,0,2*p.W,.15f,2*p.D,0x344743);
                    else s.Taper(0,0,0,p.W*1.08f,p.D*1.08f,p.W*1.08f,p.D*1.08f,.15f,0,0,0x344743);
                    if (site == 1)
                    {
                        s.Box(0,.15f,0,2*p.W,p.H-.27f,2*p.D,0x718174);
                        s.Box(0,p.H-.12f,0,2*p.W+.04f,.12f,2*p.D+.04f,0xA2B09B);
                        bool wide = p.W > p.D;
                        for (int j = -4; j <= 4; j++)
                        {
                            float off = j * (wide ? p.W : p.D) * .21f;
                            s.Box(wide ? off : 0,.24f,wide ? 0 : off,wide ? .10f : 2*p.W+.08f,p.H-.53f,wide ? 2*p.D+.08f : .10f,0x334A47);
                        }
                        s.Box(0,p.H-.37f,0,2*p.W+.11f,.045f,2*p.D+.11f,venue.Accent);
                    }
                    else
                    {
                        s.Taper(0,.14f,0,p.W*1.05f,p.D*1.05f,p.W*1.12f,p.D*1.12f,.35f,0,0,0xAD9A76);
                        s.Taper(0,.49f,0,p.W*1.12f,p.D*1.12f,p.W*1.12f,p.D*1.12f,p.H-1.08f,0,0,0x82968D);
                        s.Taper(0,p.H-.59f,0,p.W*1.12f,p.D*1.12f,p.W*.56f,p.D*.56f,.48f,0,0,0xA9B2A0);
                        s.Taper(0,p.H-.11f,0,p.W*.58f,p.D*.58f,p.W*.58f,p.D*.58f,.21f,0,0,0x53645B);
                        s.Taper(0,1.06f,0,p.W*1.16f,p.D*1.16f,p.W*1.16f,p.D*1.16f,.15f,0,0,0xBD8D53);
                        for(int rivet=0;rivet<8;rivet++)
                        {
                            float a=rivet*Room.Tau/8;
                            s.Box(Room.Sin(a)*p.W*1.03f,1.11f,Room.Cos(a)*p.D*1.03f,.081f,.079f,.08f,0xD5B27A);
                        }
                        s.Beam(new V3(-p.W*.60f,.23f,-p.D*.8f),new V3(-p.W*.60f,p.H-.5f,-p.D*.8f),.13f,.14f,0xAB845D);
                    }
                    continue;
                }
                s.Ring(.18f, -.008f, .25f, 0, 1.49f, 0xB3B7AC, 22);
                s.Ring(.10f, -.005f, .13f, 0, 1.12f, 0xA4ACA1, 20);
                s.Box(0, 0, 0, 1.47f, .19f, 1.47f, 0x87928C);
                s.Box(0, .19f, 0, 1.40f, 3.66f, 1.40f, 0xB7BEB6);
                s.Box(0, .49f, 0, 1.414f, .07f, 1.414f, 0x717F79);
                s.Box(0, 2.72f, 0, 1.414f, .15f, 1.414f, 0x9DA79F);
                s.Box(0, 3.85f, 0, 1.47f, .19f, 1.47f, 0xC7CDC3);
                s.Box(.41f, 1.49f, -.708f, .09f, .39f, .018f, Room.Colors[k / 2]);
                s.Box(-.56f, .19f, -.709f, .13f, 3.65f, .022f, 0x50615B);
                s.Box(-.56f, 2.92f, -.726f, .072f, .68f, .020f, 0xFFF2CE);
                s.Box(0, 2.91f, .709f, 1.37f, .18f, .022f, Room.Colors[k / 2]);
            }

            s.Basis(0, 0, 0, 0);
            if (site == 2)
                for (int side = 0; side < 4; side++)
                {
                    s.Basis(0,0,0,side*Room.Tau/4);
                    s.Box(0,-.012f,6.54f,2.98f,.008f,6.7f,0x6A796D);
                    for (int t = 0; t < 22; t++)
                        s.Box(0,-.003f,3.32f+t*.31f,2.95f,.006f,.047f,0x374B48);
                    s.Box(-1.48f,.004f,6.54f,.055f,.01f,6.65f,0xD5A362);
                    s.Box(1.48f,.004f,6.54f,.055f,.01f,6.65f,0xD5A362);
                    s.Beam(new V3(-2.1f,5.03f,3.1f),new V3(-2.1f,5.03f,9.3f),.24f,.22f,0xB18C62);
                }
            s.Basis(0,0,0,0);
            return s;
        }
    }

    public partial class Scene
    {
        public readonly int Width, Height;
        public readonly int[] Pixels;
        readonly float[] depth, rx, ry;
        readonly int[] previewPixels;
        readonly byte[] outline;
        readonly byte[] planes;
        byte facePlane;
        bool architecture;
        byte[] material;
        bool drawingGhost;
        readonly Shapes[] rooms = new Shapes[Venue.All.Length];
        readonly Shapes actors = new Shapes(), viewModel = new Shapes();
        Shapes room;
        readonly byte[][] lighting = new byte[Venue.All.Length][];
        readonly List<Cue> pulses = new List<Cue>();
        struct Wavefront
        {
            public float X, Y, Z, Radius, InnerSquared, OuterSquared, Trail, Energy;
            public bool Danger;
        }
        readonly Wavefront[] bands = new Wavefront[8];
        sealed class Trace
        {
            public float X, Z, Yaw, Until, Next, Height;
            public bool Seen, Danger;
        }

        readonly Trace[] traces =
        {
            new Trace(),
            new Trace(),
            new Trace()
        };
        struct DynamicLight
        {
            public float X, Y, Z, InvRadSq;
            public int R, G, B;
        }
        readonly DynamicLight[] lights = new DynamicLight[4];
        int lightCount;
        int match = -1, round = -1, lastCue, previousSight = -1, previousEar = -1;
        float x, y, z, sy, cy, sp, cp, zoom, baseFov = 82, dynamicFovBoost, frustumX = 1.2f, frustumY = .7f;
        float camX, camY, camZ, camSy, camCy, camSp, camCp, camZoom;
        int sight;
        public bool Steady;
        public BladeTheme Theme = BladeTheme.Steel;
        static int RGB(int c)
        {
            return unchecked((int)0xFF000000) | c;
        }

        // 데스크톱에서는 멀티스레드 Parallel.For, 브라우저(WASM)에서는 단일 스레드 루프로 안전 실행
        static void ForRows(int count, Action<int> body)
        {
#if JANHYANG_WEB
            for (int row = 0; row < count; row++)
                body(row);
#else
            Parallel.For(0, count, body);
#endif
        }

        public Scene(int width, int height)
        {
            SelectRoom(0);
            Width = width;
            Height = height;
            Pixels = new int[width * height];
            depth = new float[Pixels.Length];
            previewPixels = new int[Pixels.Length];
            outline = new byte[Pixels.Length];
            planes = new byte[Pixels.Length];
            rx = new float[width];
            ry = new float[height];
            SetFov(82);
        }

        public void SetFov(int degrees)
        {
            baseFov = Room.Clamp(degrees, 72, 102);
            ApplyFov(baseFov + dynamicFovBoost);
        }

        void ApplyFov(float degrees)
        {
            zoom = Width * .5f / (float)Math.Tan(Room.Clamp(degrees, 70, 114) * Math.PI / 360);
            frustumX = Width * .52f / zoom;
            frustumY = Height * .52f / zoom;
            for (int i = 0; i < Width; i++) rx[i] = (i + .5f - Width * .5f) / zoom;
            for (int i = 0; i < Height; i++) ry[i] = (Height * .5f - i - .5f) / zoom;
        }

        // GPU WebGL 렌더러 사용 시 CPU 픽셀 래스터라이징 없이 카메라 투영 행렬만 초고속 갱신
        public void SyncCameraOnly(RoundState s, Fighter me, float yaw, float pitch, out float outX, out float outY, out float outZ, out float outYaw, out float outPitch, out float outFov)
        {
            float targetBoost = Steady ? 0 : (me.AirCutUntil > s.Time || me.DashUntil > s.Time ? 11f : me.UltUntil > s.Time ? 6f : me.WingTier == 3 ? 8f : me.WingTier == 2 ? 5f : me.WingTier == 1 ? 3f : 0f);
            if (Math.Abs(targetBoost - dynamicFovBoost) > .15f)
            {
                dynamicFovBoost += (targetBoost - dynamicFovBoost) * .25f;
                ApplyFov(baseFov + dynamicFovBoost);
            }
            float shake = 0;
            if (!Steady && me.Alive)
            {
                shake += Room.Clamp(1 - (s.Time - me.LastHit) / .24f, 0, 1) * .028f;
                shake += Room.Clamp(1 - (s.Time - me.LastContact) / .14f, 0, 1) * .014f;
                shake += Room.Clamp(1 - (s.Time - me.LastParry) / .18f, 0, 1) * .022f;
            }
            float shakeYaw = shake * Room.Sin(s.Time * 67f);
            float shakePitch = shake * Room.Cos(s.Time * 83f);
            float dip = Steady ? 0 : Room.Clamp((me.DashUntil - s.Time) / Arena.DashWindow, 0, 1);
            float feedback = Steady ? 0 : Room.Clamp(1 - (s.Time - me.LastContact) / .13f, 0, 1) * .016f;
            float landing = Steady ? 0 : Room.Clamp(1 - (s.Time - me.LastLanding) / .20f, 0, 1);
            outX = me.X;
            outY = me.Alive ? me.Altitude + 1.55f - .075f * dip - .062f * Room.Sin(landing * 3.14159f) : 1.03f;
            outZ = me.Z;
            outYaw = yaw + shakeYaw;
            outPitch = Room.Clamp(pitch + feedback + shakePitch, -1.10f, 1.10f);
            outFov = baseFov + dynamicFovBoost;
            Camera(outX, outY, outZ, outYaw, outPitch);
            camX = x; camY = y; camZ = z; camSy = sy; camCy = cy; camSp = sp; camCp = cp; camZoom = zoom;
        }

        // 월드 3D 좌표를 1200x720 가상 HUD 좌표로 투영 (적 체력바 및 플로팅 데미지용)
        public bool ProjectWorld(float wx, float wy, float wz, out float sx, out float syOut, out float dist)
        {
            float dx = wx - camX, dy = wy - camY, dz = wz - camZ;
            float forward = dx * camSy + dz * camCy;
            float ex = dx * camCy - dz * camSy;
            float ey = dy * camCp - forward * camSp;
            float ez = dy * camSp + forward * camCp;
            dist = ez;
            if (ez < .25f)
            {
                sx = syOut = -999;
                return false;
            }
            float inv = 1f / ez;
            sx = (Width * .5f + ex * camZoom * inv) * (1200f / Width);
            syOut = (Height * .5f - ey * camZoom * inv) * (720f / Height);
            return sx >= -80 && sx <= 1280 && syOut >= -60 && syOut <= 780;
        }

        public void SetMaterials(byte[] atlas)
        {
            material = atlas != null && atlas.Length==2*256*256 ? atlas : null;
        }

        void Camera(float cx, float cye, float cz, float yaw, float pitch)
        {
            x = cx;
            y = cye;
            z = cz;
            sy = Room.Sin(yaw);
            cy = Room.Cos(yaw);
            sp = Room.Sin(pitch);
            cp = Room.Cos(pitch);
        }

        V3 Eye(V3 a)
        {
            float dx = a.X - x, dy = a.Y - y, dz = a.Z - z, forward = dx * sy + dz * cy;
            return new V3(dx * cy - dz * sy, dy * cp - forward * sp, dy * sp + forward * cp);
        }

        V3 Project(V3 a)
        {
            float d = 1 / a.Z;
            return new V3(Width * .5f + a.X * zoom * d, Height * .5f - a.Y * zoom * d, d);
        }

        static V3 Clip(V3 a, V3 b)
        {
            return V3.Mix(a, b, (.075f - a.Z) / (b.Z - a.Z));
        }

        void DrawFace(Face f)
        {
            facePlane = architecture ? f.Plane : (byte)3;
            V3 a = Eye(f.A), b = Eye(f.B), c = Eye(f.C);
            bool aa = a.Z >= .075f, bb = b.Z >= .075f, cc = c.Z >= .075f;
            if (!aa && !bb && !cc)
                return;
            if (aa && bb && cc)
            {
                // 시야 프러스텀 외부 삼각형 조기 폐기 (렌더링 성능 향상)
                if ((a.X > a.Z * frustumX && b.X > b.Z * frustumX && c.X > c.Z * frustumX) ||
                    (a.X < -a.Z * frustumX && b.X < -b.Z * frustumX && c.X < -c.Z * frustumX) ||
                    (a.Y > a.Z * frustumY && b.Y > b.Z * frustumY && c.Y > c.Z * frustumY) ||
                    (a.Y < -a.Z * frustumY && b.Y < -b.Z * frustumY && c.Y < -c.Z * frustumY))
                    return;
                RasterTriangle(Project(a), Project(b), Project(c), f.Color);
                return;
            }

            if (aa && !bb && !cc)
            {
                RasterTriangle(Project(a), Project(Clip(a, b)), Project(Clip(a, c)), f.Color);
                return;
            }

            if (!aa && bb && !cc)
            {
                RasterTriangle(Project(b), Project(Clip(b, c)), Project(Clip(b, a)), f.Color);
                return;
            }

            if (!aa && !bb && cc)
            {
                RasterTriangle(Project(c), Project(Clip(c, a)), Project(Clip(c, b)), f.Color);
                return;
            }

            V3 goodA, goodB, bad;
            if (!aa)
            {
                goodA = b;
                goodB = c;
                bad = a;
            }
            else if (!bb)
            {
                goodA = c;
                goodB = a;
                bad = b;
            }
            else
            {
                goodA = a;
                goodB = b;
                bad = c;
            }

            V3 p = Project(goodA), q = Project(goodB), r = Project(Clip(goodB, bad)), t = Project(Clip(goodA, bad));
            RasterTriangle(p, q, r, f.Color);
            RasterTriangle(p, r, t, f.Color);
        }

        static void Swap(ref V3 a, ref V3 b)
        {
            V3 tmp = a;
            a = b;
            b = tmp;
        }

        void RasterTriangle(V3 a, V3 b, V3 c, int color)
        {
            if (a.Y > b.Y)
                Swap(ref a, ref b);
            if (b.Y > c.Y)
                Swap(ref b, ref c);
            if (a.Y > b.Y)
                Swap(ref a, ref b);
            if (a.Y >= Height || c.Y <= 0 || c.Y - a.Y < .01f || (a.X < 0 && b.X < 0 && c.X < 0) || (a.X >= Width && b.X >= Width && c.X >= Width))
                return;
            int from = Math.Max(0, (int)Math.Ceiling(a.Y - .5f)), to = Math.Min(Height, (int)Math.Ceiling(c.Y - .5f));
            float ac = 1 / (c.Y - a.Y), ab = b.Y > a.Y ? 1 / (b.Y - a.Y) : 0, bc = c.Y > b.Y ? 1 / (c.Y - b.Y) : 0;
            int rgb = RGB(color);
            for (int iy = from; iy < to; iy++)
            {
                float yp = iy + .5f, f = (yp - a.Y) * ac, l = a.X + (c.X - a.X) * f, ld = a.Z + (c.Z - a.Z) * f, r, rd;
                if (yp < b.Y)
                {
                    f = (yp - a.Y) * ab;
                    r = a.X + (b.X - a.X) * f;
                    rd = a.Z + (b.Z - a.Z) * f;
                }
                else
                {
                    f = (yp - b.Y) * bc;
                    r = b.X + (c.X - b.X) * f;
                    rd = b.Z + (c.Z - b.Z) * f;
                }

                if (l > r)
                {
                    float tmp = r;
                    r = l;
                    l = tmp;
                    tmp = rd;
                    rd = ld;
                    ld = tmp;
                }

                int xs = Math.Max(0, (int)Math.Ceiling(l - .5f)), xe = Math.Min(Width, (int)Math.Ceiling(r - .5f));
                if (xs >= xe)
                    continue;
                float slope = (rd - ld) / (r - l), iz = ld + (xs + .5f - l) * slope;
                for (int at = iy * Width + xs, end = iy * Width + xe; at < end; at++, iz += slope)
                    if (iz > depth[at])
                    {
                        depth[at] = iz;
                        planes[at] = facePlane;
                        Pixels[at] = rgb;
                        if (drawingGhost)
                            outline[at] = (byte)(rgb >> 8);
                    }
            }
        }

        void Begin(int bg)
        {
            Array.Clear(depth, 0, depth.Length);
            int col = RGB(bg);
            for (int i = 0; i < Pixels.Length; i++)
                Pixels[i] = col;
            actors.Faces.Clear();
        }

        void Draw(Shapes obj)
        {
            architecture = object.ReferenceEquals(obj,room);
            foreach (Face f in obj.Faces)
                DrawFace(f);
        }

        void DrawGhostOutlines()
        {
            if (actors.Faces.Count == 0)
                return;
            Array.Clear(outline, 0, outline.Length);
            drawingGhost = true;
            Draw(actors);
            drawingGhost = false;
            for (int i = Width + 1; i < outline.Length - Width - 1; i++)
            {
                int n = outline[i];
                if (n == 0)
                    continue;
                bool edge = outline[i - 1] == 0 || outline[i + 1] == 0 || outline[i - Width] == 0 || outline[i + Width] == 0;
                bool fold = Math.Abs(n - outline[i + 1]) > 19 || Math.Abs(n - outline[i + Width]) > 19;
                int px = Pixels[i];
                bool danger = ((px >> 16) & 255) > ((px & 255) + 40);
                if (edge || fold)
                {
                    Pixels[i] = RGB(danger ? (edge ? 0xFFE3A1 : 0xF07846) : (edge ? 0xEEFAE6 : 0x92BDAA));
                    continue;
                }
                float distance = 1 / depth[i];
                float height = y + (ry[i / Width] * cp + sp) * distance;
                float contour = height * 8.5f + distance * 1.25f;
                float fraction = contour - (float)Math.Floor(contour);
                float ink = Math.Max(0,1-Math.Abs(fraction-.5f)*8);
                int glow = (int)(ink*ink*(26+n*.14f));
                if (danger)
                    Pixels[i] = RGB((Math.Min(255, 22 + glow * 2) << 16) | (Math.Min(255, 10 + glow) << 8) | (8 + glow / 3));
                else
                    Pixels[i] = RGB(((6+glow)<<16) | ((17+glow*5/4)<<8) | (17+glow));
            }
        }

        public void Preview(float t)
        {
            SelectRoom(0);
            sight = 0;
            float a = 3.19f + .035f * Room.Sin(t * .21f);
            Camera(Room.Sin(a) * 7.65f, 2.25f, Room.Cos(a) * 7.65f, a + (float)Math.PI, -.13f);
            Begin(0xD5D9CF);
            Draw(room);
            actors.Figure(-1.35f, -.90f, 2.55f, Room.Colors[0], 2, 0, .18f, false, 0, .85f);
            actors.Figure(2.08f, -.32f, -2.7f, Room.Colors[1], 0, 2, -.12f, false, 1);
            Draw(actors);
            Array.Copy(Pixels, previewPixels, Pixels.Length);
            Begin(0x050809);
            Draw(room);
            var demo = new RoundState
            {
                Time = t
            };
            var saved = pulses.ToArray();
            pulses.Clear();
            pulses.Add(new Cue { Kind = SoundKind.Shot, X = 2.08f, Y = .18f, Z = -.32f, Time = t - .21f - .045f * Room.Sin(t * 1.9f) });
            pulses.Add(new Cue { Kind = SoundKind.Metal, X = 2.08f, Y = .02f, Z = -.32f, Time = t - .17f - .055f * Room.Sin(t * 1.9f) });
            Echo(demo, 0);
            pulses.Clear();
            pulses.AddRange(saved);
            actors.Figure(2.08f, -.32f, -2.7f, 0, 0, 0, -.12f, true);
            DrawGhostOutlines();
            int split = (int)(Width * .56f);
            for (int row = 0; row < Height; row++)
            {
                int start = row * Width;
                Array.Copy(previewPixels, start, Pixels, start, split);
                Pixels[start + split] = RGB(0x8C9A90);
            }
        }

        public void ResetPerception()
        {
            match = round = -1;
            previousSight = previousEar = -1;
            lastCue = 0;
            pulses.Clear();
            foreach (var t in traces)
            {
                t.Seen = false;
                t.Next = 0;
            }
        }

        void ReadCues(RoundState s, Fighter me, float yaw, int ear)
        {
            if (match != s.Match || round != s.Round)
            {
                ResetPerception();
                match = s.Match;
                round = s.Round;
            }

            if (previousSight != sight || previousEar != ear)
            {
                pulses.Clear();
                foreach (var t in traces)
                {
                    t.Seen = false;
                    t.Next = 0;
                }

                if (s.Events.Count > 0)
                    lastCue = s.Events[s.Events.Count - 1].Id;
                previousSight = sight;
                previousEar = ear;
            }

            pulses.RemoveAll(e => s.Time - e.Time > .49f);
            foreach (var e in s.Events)
            {
                if (e.Id <= lastCue)
                    continue;
                lastCue = e.Id;
                if (sight != 2 || !Perception.Audible(ear, e.Kind, Room.Len(e.X - me.X, e.Z - me.Z)))
                    continue;
                if (s.Time - e.Time < .49f)
                    pulses.Add(e);
            }

            if (sight != 2)
                return;
            foreach (var p in s.Fighters)
                if (p != null && p.Id != me.Id && p.Alive && p.Fast)
                {
                    var q = traces[p.Id];
                    if (s.Time >= q.Next && Perception.InView(me, p.X, p.Z, yaw, 9, s.Site))
                    {
                        q.X = p.X;
                        q.Height=p.Altitude;
                        q.Z = p.Z;
                        q.Yaw = p.Yaw;
                        q.Until = s.Time + .22f;
                        q.Next = s.Time + .44f;
                        q.Seen = true;
                        q.Danger = p.Windup != Strike.None || p.BurnUntil > s.Time;
                    }
                }
        }

        static bool IsDangerCue(SoundKind k)
        {
            return k == SoundKind.Shot || k == SoundKind.Burst || k == SoundKind.FireCast || k == SoundKind.FireImpact ||
                   k == SoundKind.Airburst || k == SoundKind.FlameSlash || k == SoundKind.DrawBlade || k == SoundKind.ChargeShot ||
                   k == SoundKind.DrawBurst || k == SoundKind.Kindle || k == SoundKind.BossPulse || k == SoundKind.Slash || k == SoundKind.Scatter;
        }

        public void Game(RoundState s, Fighter me, float yaw, float pitch, int visual, int ear)
        {
            SelectRoom(s.Site);
            sight = visual;
            ReadCues(s, me, yaw, ear);

            // 비행·대시·급선회 시 역동적 FOV 확장 (속도감·비행감 극대화)
            float targetBoost = Steady ? 0 : (me.AirCutUntil > s.Time || me.DashUntil > s.Time ? 9f : me.WingTier == 3 ? 8f : me.WingTier == 2 ? 5f : me.WingTier == 1 ? 3f : 0f);
            if (Math.Abs(targetBoost - dynamicFovBoost) > .15f)
            {
                dynamicFovBoost += (targetBoost - dynamicFovBoost) * .25f;
                ApplyFov(baseFov + dynamicFovBoost);
            }

            // 트라우마 기반 카메라 흔들림 (피격·타격·패리·폭발·보스 충격파)
            float shake = 0;
            if (!Steady && me.Alive)
            {
                shake += Room.Clamp(1 - (s.Time - me.LastHit) / .24f, 0, 1) * .028f;
                shake += Room.Clamp(1 - (s.Time - me.LastContact) / .14f, 0, 1) * .014f;
                shake += Room.Clamp(1 - (s.Time - me.LastParry) / .18f, 0, 1) * .018f;
                foreach (var ev in s.Events)
                {
                    float age = s.Time - ev.Time;
                    if (age < 0 || age > .30f) continue;
                    if (ev.Kind == SoundKind.FireImpact || ev.Kind == SoundKind.Airburst || ev.Kind == SoundKind.Burst || ev.Kind == SoundKind.BossPulse || ev.Kind == SoundKind.Shatter)
                    {
                        float d = Room.Len(ev.X - me.X, ev.Z - me.Z);
                        float reach = ev.Kind == SoundKind.BossPulse ? 18f : 10f;
                        if (d < reach)
                            shake += (1 - age / .30f) * (1 - d / reach) * .026f;
                    }
                }
            }
            float shakeYaw = shake * Room.Sin(s.Time * 67f);
            float shakePitch = shake * Room.Cos(s.Time * 83f);

            float dip = Steady ? 0 : Room.Clamp((me.DashUntil - s.Time) / Arena.DashWindow, 0, 1);
            float feedback = Steady ? 0 : Room.Clamp(1 - (s.Time - me.LastContact) / .13f, 0, 1) * .016f;
            float landing = Steady ? 0 : Room.Clamp(1 - (s.Time - me.LastLanding) / .20f, 0, 1);
            Camera(me.X, me.Alive ? me.Altitude + 1.55f - .075f * dip - .062f * Room.Sin(landing * 3.14159f) : 1.03f, me.Z, yaw + shakeYaw, Room.Clamp(pitch + feedback + shakePitch, -1.10f, 1.10f));
            camX = x; camY = y; camZ = z; camSy = sy; camCy = cy; camSp = sp; camCp = cp; camZoom = zoom;

            if (sight == 3)
            {
                Begin(0);
                return;
            }

            Begin(sight == 2 ? 0x050809 : 0xCDD1C9);
            Draw(room);
            if (sight == 2)
            {
                Echo(s, ear);
                foreach (var q in traces)
                    if (q.Seen && q.Until > s.Time)
                        actors.Figure(q.X,q.Z,q.Yaw,q.Danger ? 0xFF7744 : 0,0,0,0,true,0,0,0,false,q.Height);
                if (ear == 0)
                    foreach (var e in pulses)
                        if (s.Time - e.Time < .34f && me.Id != e.Actor && Perception.RevealsBody(e.Kind) && Room.Visible(me.X, me.Z, e.X, e.Z, s.Site))
                            actors.Figure(e.X,e.Z,e.Yaw,IsDangerCue(e.Kind) ? 0xFF7744 : 0,0,0,0,true,0,0,0,false,Math.Max(0,e.Y-1.36f));
            }
            else
            {
                if(s.Site==Venue.BellCourt) CourtBanners(s.Time);
                DrawObjects(s, me);
                if(s.Rule==Rule.Survival) Provisions(s,me);
                if (s.Rule != Rule.Courier && s.Rule != Rule.Gauntlet && s.Rule != Rule.Endless && s.Controller >= 0)
                {
                    actors.Basis(0, 0, 0, 0);
                    int ticks = (int)Math.Ceiling(Room.Clamp(s.Control / 3, 0, 1) * 24);
                    for (int i = 0; i < ticks; i++)
                    {
                        float a = Room.Tau * i / 24;
                        actors.Basis(Room.Sin(a) * Room.Goal, 0, Room.Cos(a) * Room.Goal, a);
                        actors.Box(0, .024f, 0, .24f, .012f, .10f, Room.Colors[s.Controller]);
                    }
                }
                foreach (var p in s.Fighters)
                    if (p != null && p.Id != me.Id && p.Alive)
                    {
                        actors.Basis(p.X, Room.Support(p.X,p.Z,0,s.Site), p.Z, 0);
                        bool isBossFig = Campaign.IsBoss(p.Archetype);
                        actors.Ring(.055f, .021f, .065f, 0, isBossFig ? .44f : .31f, isBossFig ? 0x8F6B43 : 0x707D71, 14);
                        bool tells = p.Windup != Strike.None;
                        float follow=p.LastStrike==Strike.Flame ? Room.Clamp(1-(s.Time-p.LastAttack)/.57f,0,1) : 0;
                        float recoil=Room.Clamp(1-(s.Time-p.LastHit)/.32f,0,1);
                        int tint = p.Archetype > 0 ? Campaign.ArchetypeColor((Archetype)p.Archetype, p.Id) : Room.Colors[p.Id];
                        actors.Figure(p.X, p.Z, tells ? p.StrikeYaw : p.Yaw, tint, p.Sight, p.Ear,
                            Math.Min(1f,Room.Len(p.VelX,p.VelZ)/5.55f)*.245f*Room.Sin(p.TravelPhase), false, p.Weapon, Wind(s, p), Swing(s, p), p.Blocking || p.GuardUntil > s.Time,p.Altitude,s.Time,p.Windup==Strike.Flame,p.Combo,p.Pitch,follow,recoil,p.Windup==Strike.Dive ? Wind(s,p) : 0,p.Altitude-Room.Support(p.X,p.Z,.31f,s.Site),Room.Clamp((p.VelX*Room.Cos(p.Yaw)-p.VelZ*Room.Sin(p.Yaw))/7,-1,1),p.DashUntil>s.Time || p.AirCutUntil>s.Time ? 1f : 0, p.Archetype, p.BossPhase);
                    }
                CombatEffects(s, me);
                PowerEffects(s,me);
                FieldEffects(s);
                AmbientMotes(s);
            }

            if (sight == 2)
                DrawGhostOutlines();
            else
            {
                Draw(actors);
                Illuminate(s.Site,s.Time,s);
                if(s.Site>=Venue.BellCourt) BellHorizon();
                Firelight(s, me.Id);
            }
            if (sight == 1)
            {
                // 시각 1단(잔불): 깊은 청먹색 근시 안개 + 가장자리 따뜻한 화염 열기 글로우
                float invW = 2f / Width, invH = 2f / Height;
                ForRows(Height, row =>
                {
                    float ny = row * invH - 1f;
                    float ny2 = ny * ny;
                    int baseIdx = row * Width;
                    for (int col = 0; col < Width; col++)
                    {
                        int i = baseIdx + col;
                        float d = depth[i] > 0 ? 1 / depth[i] : 25;
                        float f = Room.Clamp((9.2f - d) / 3.8f, 0, 1);
                        int colVal = Pixels[i];
                        int r = (colVal >> 16) & 255, g = (colVal >> 8) & 255, b = colVal & 255;
                        // 밝은 화염/스파크는 안개를 뚫고 더 잘 보이게 유지
                        if (r > 215 && r > b + 75) f = Math.Max(f, .72f);
                        float nx = col * invW - 1f;
                        float edge = Room.Clamp((nx * nx + ny2 - .55f) * .45f, 0, .38f);
                        int nr = Math.Min(255, (int)(16 + (r - 16) * f + edge * 145));
                        int ng = Math.Min(255, (int)(22 + (g - 22) * f + edge * 42));
                        int nb = Math.Min(255, (int)(24 + (b - 24) * f));
                        Pixels[i] = RGB((nr << 16) | (ng << 8) | nb);
                    }
                });
            }

            if (sight < 2 && me.Alive)
            {
                // 비행/질풍 급선회/회피 중 화면 외곽 바람결 스피드라인 연출
                if (me.WingTier > 0 || me.AirCutUntil > s.Time || me.DashUntil > s.Time)
                    DrawWindLines(s.Time, me.AirCutUntil > s.Time || me.DashUntil > s.Time ? 1f : .45f + .20f * me.WingTier);
                HeldWeapon(s, me);
            }
        }

        void DrawWindLines(float t, float intensity)
        {
            int cx = Width / 2, cyPx = Height / 2;
            int count = (int)(18 * intensity);
            for (int k = 0; k < count; k++)
            {
                float a = k * (Room.Tau / count) + (float)Math.Floor(t * 18) * .37f;
                float cs = Room.Cos(a), sn = Room.Sin(a);
                float phase = ((t * 4.5f + k * .37f) % 1f);
                float r0 = Math.Min(Width, Height) * (.32f + .16f * phase);
                float r1 = r0 + Math.Min(Width, Height) * (.14f + .10f * intensity);
                int steps = 14;
                for (int s = 0; s < steps; s++)
                {
                    float r = r0 + (r1 - r0) * s / steps;
                    int px = (int)(cx + cs * r), py = (int)(cyPx + sn * r * .72f);
                    if (px < 0 || px >= Width || py < 0 || py >= Height) continue;
                    int idx = py * Width + px;
                    int old = Pixels[idx];
                    int blend = (int)(120 * intensity * (1f - Math.Abs(s / (float)steps - .5f) * 1.8f));
                    int rr = (((old >> 16) & 255) * (255 - blend) + 185 * blend) >> 8;
                    int gg = (((old >> 8) & 255) * (255 - blend) + 245 * blend) >> 8;
                    int bb = ((old & 255) * (255 - blend) + 236 * blend) >> 8;
                    Pixels[idx] = RGB((rr << 16) | (gg << 8) | bb);
                }
            }
        }

        const int LightSize = 144;

        void SelectRoom(int site)
        {
            if (rooms[site] == null)
            {
                rooms[site] = Shapes.BuildRoom(site);
                var map = new byte[LightSize * LightSize];
                var cover = Venue.All[site].Cover;
                float lightSpan=site==Venue.Harbor ? 64f : 12f;
                for (int iz = 0; iz < LightSize; iz++)
                    for (int ix = 0; ix < LightSize; ix++)
                    {
                        float wx=(ix+.5f)*2*lightSpan/LightSize-lightSpan, wz=(iz+.5f)*2*lightSpan/LightSize-lightSpan;
                        float beam = Room.Clamp((Room.Cos(wx*.64f+wz*.89f)+.09f)*1.65f,0,1);
                        bool sunset = site >= Venue.BellCourt;
                        float shade = sunset ? .97f - Room.Clamp((wx*.37f-wz*.61f+4)/25,0,.16f) : .76f + beam*.25f - .12f * Room.Clamp((Room.Len(wx,wz)-6)/5,0,1);
                        foreach (var b in cover)
                        {
                            float strongest = 0;
                            int steps = sunset ? 10 : 5;
                            for (int k = 0; k < steps; k++)
                            {
                                float travel = k * b.H * (sunset ? .26f : .17f);
                                float outside = Math.Max(Math.Abs(wx-b.X-travel*(sunset ? .70f : .85f))-b.W, Math.Abs(wz-b.Z-travel*(sunset ? -.86f : .55f))-b.D);
                                strongest = Math.Max(strongest, Room.Clamp(1-outside/(sunset ? .09f+.026f*k : .27f+.15f*k),0,1) * (1-k*(sunset ? .029f : .075f)));
                            }
                            shade -= (sunset ? .39f : .27f) * strongest;
                        }
                        map[iz*LightSize+ix] = (byte)(Room.Clamp(shade,.45f,1)*246);
                    }
                lighting[site] = map;
            }
            room = rooms[site];
        }

        void CollectLights(RoundState s)
        {
            lightCount = 0;
            if (s == null) return;
            // 날아가는 화염탄 / 반사탄 동적 광원
            for (int i = 0; i < s.Flames.Count && lightCount < 4; i++)
            {
                var b = s.Flames[i];
                float rad = b.Tier == 3 ? 6.5f : 4.8f;
                lights[lightCount++] = new DynamicLight
                {
                    X = b.X, Y = b.Y, Z = b.Z,
                    InvRadSq = 1f / (rad * rad),
                    R = b.Returned ? 55 : 135,
                    G = b.Returned ? 130 : 68,
                    B = b.Returned ? 135 : 22
                };
            }
            // 폭발 / 화염 검기 / 보스 충격파 광원
            for (int i = s.Events.Count - 1; i >= 0 && lightCount < 4; i--)
            {
                var e = s.Events[i];
                float age = s.Time - e.Time;
                if (age < 0 || age > .38f) continue;
                if (e.Kind == SoundKind.FireImpact || e.Kind == SoundKind.Airburst || e.Kind == SoundKind.BossPulse || e.Kind == SoundKind.FlameSlash)
                {
                    float fade = 1f - age / .38f;
                    float rad = e.Kind == SoundKind.Airburst || e.Kind == SoundKind.BossPulse ? 8.5f : 5.5f;
                    lights[lightCount++] = new DynamicLight
                    {
                        X = e.X, Y = e.Y + .3f, Z = e.Z,
                        InvRadSq = 1f / (rad * rad),
                        R = (int)(155 * fade), G = (int)(78 * fade), B = (int)(26 * fade)
                    };
                }
            }
            // 시각 차단 시전 / 보스 각성 광원
            for (int i = 0; i < s.Fighters.Length && lightCount < 4; i++)
            {
                var f = s.Fighters[i];
                if (f == null || !f.Alive) continue;
                if (f.SightPower >= 1 || f.BurnUntil > s.Time || (Campaign.IsBoss(f.Archetype) && f.BossPhase > 0))
                {
                    float rad = 4.2f;
                    float str = f.SightPower >= 2 ? .85f : .52f;
                    lights[lightCount++] = new DynamicLight
                    {
                        X = f.X, Y = f.Altitude + 1.25f, Z = f.Z,
                        InvRadSq = 1f / (rad * rad),
                        R = (int)(110 * str), G = (int)(52 * str), B = (int)(18 * str)
                    };
                }
            }
        }

        void Illuminate(int site, float time, RoundState state = null)
        {
            CollectLights(state);
            int dlCount = lightCount;
            byte[] map = lighting[site];
            int waterPhase=(int)(time*9)&255;
            float lightSpan=site==Venue.Harbor ? 64f : 12f, lightScale=LightSize/(2*lightSpan);
            float lx = x, ly = y, lz = z, lsy = sy, lcy = cy, lsp = sp, lcp = cp;
            byte[] mat = material;
            int w = Width;
            // 전장별 대기 원근 안개 색상과 거리 (상용 3D 깊이감)
            int fogR = site == Venue.BellCourt ? 116 : site == Venue.Harbor ? 102 : 42;
            int fogG = site == Venue.BellCourt ? 78 : site == Venue.Harbor ? 120 : 58;
            int fogB = site == Venue.BellCourt ? 84 : site == Venue.Harbor ? 124 : 60;
            float fogStart = site == Venue.Harbor ? 18f : site == Venue.BellCourt ? 11f : 9.5f;
            float fogInvRange = site == Venue.Harbor ? 1f / 54f : site == Venue.BellCourt ? 1f / 26f : 1f / 22f;
            float fogMax = site == Venue.Harbor ? .42f : site == Venue.BellCourt ? .34f : .26f;

            ForRows(Height, row =>
            {
                float slope = ry[row], ground = lcp - slope*lsp, rise = lsp + slope*lcp;
                for (int col = 0, at = row*w; col < w; col++, at++)
                {
                    if (depth[at] <= .002f) continue;
                    float dist = 1/depth[at], side = rx[col]*dist, fwd = dist*ground;
                    float wx = lx + side*lcy + fwd*lsy, wz = lz - side*lsy + fwd*lcy, wy = ly + dist*rise;
                    int ix = Math.Max(0,Math.Min(LightSize-1,(int)((wx+lightSpan)*lightScale))), iz = Math.Max(0,Math.Min(LightSize-1,(int)((wz+lightSpan)*lightScale)));
                    int lamp = map[iz*LightSize+ix];
                    float high = Room.Clamp(wy*.27f, 0, 1);
                    int hash = unchecked((int)((wx+40)*32)*73856093 ^ (int)((wz+40)*32)*19349663 ^ (int)((wy+10)*32)*83492791);
                    int gain = (int)(lamp + (212-lamp)*high) + ((hash >> 10)&7)-3;
                    int color = Pixels[at];
                    int r = (color >> 16)&255, g = (color >> 8)&255, b = color&255;
                    int plane=planes[at];
                    if (mat!=null && plane<3)
                    {
                        float u=plane==1 ? wz : wx, v=plane==0 ? wz : wy;
                        int tx=(int)((u+24)*59), ty=(int)((v+24)*63);
                        if ((tx&256)!=0) tx=~tx;
                        if ((ty&256)!=0) ty=~ty;
                        bool steel=site==2 || (r<133 && g<148);
                        int offset=steel ? 65536 : 0;
                        int grain=mat[offset+((ty&255)<<8)+(tx&255)]-128;
                        gain+=grain*(dist>11 ? 2 : 3)/4;
                        if (site==2 && plane==0 && wy<.02f && Math.Abs(wx)>1.51f && Math.Abs(wz)>1.51f)
                        {
                            int wave=mat[65536+(((ty+waterPhase)&255)<<8)+(tx&255)];
                            gain+=Math.Max(0,wave-145)/2;
                        }
                        gain=Math.Max(75,Math.Min(254,gain));
                    }
                    if (r > 232 && g > 223) gain = Math.Max(gain,245);
                    int shadow = (255-gain)>>3;
                    int outR, outG, outB;
                    if (site == Venue.BellCourt)
                    {
                        int sun = Math.Max(0,gain-150);
                        outR = (r*(gain+16)>>8)+sun/8+shadow/2;
                        outG = (g*(gain+1)>>8)+shadow/2;
                        outB = (b*(gain-7)>>8)+shadow*2+1;
                    }
                    else
                    {
                        outR = (r*(gain+5)>>8)+shadow/3;
                        outG = (g*gain>>8)+shadow;
                        outB = (b*gain>>8)+shadow+2;
                    }
                    // 실시간 동적 포인트 라이트 (화염탄·폭발·역풍의 주변 반사광)
                    for (int li = 0; li < dlCount; li++)
                    {
                        float ddx = wx - lights[li].X, ddy = wy - lights[li].Y, ddz = wz - lights[li].Z;
                        float d2 = (ddx * ddx + ddy * ddy + ddz * ddz) * lights[li].InvRadSq;
                        if (d2 >= 1f) continue;
                        float att = (1f - d2) * (1f - d2);
                        outR += (int)(lights[li].R * att);
                        outG += (int)(lights[li].G * att);
                        outB += (int)(lights[li].B * att);
                    }
                    // 대기 원근 안개 (원경 대비와 공간 깊이 향상)
                    if (dist > fogStart)
                    {
                        float ff = Math.Min(fogMax, (dist - fogStart) * fogInvRange);
                        int fi = (int)(ff * 256);
                        int inv = 256 - fi;
                        outR = (outR * inv + fogR * fi) >> 8;
                        outG = (outG * inv + fogG * fi) >> 8;
                        outB = (outB * inv + fogB * fi) >> 8;
                    }
                    Pixels[at] = RGB((Math.Min(255, outR) << 16) | (Math.Min(255, outG) << 8) | Math.Min(255, outB));
                }
            });
        }

        public void Tour(int site, float time, bool title = false)
        {
            SelectRoom(site);
            sight = 0;
            float a = (site==2 ? 3.17f : 3.72f) + .085f*Room.Sin(time*.32f);
            if(site==Venue.Harbor) Camera(-17.8f+1.2f*Room.Sin(time*.12f),11.3f,-39.9f,.52f+.065f*Room.Sin(time*.095f),-.21f);
            else if (site==Venue.BellCourt)
                Camera(-2.2f+.6f*Room.Sin(time*.19f),2.05f,-6.05f,.26f+.043f*Room.Sin(time*.17f),.012f);
            else Camera(Room.Sin(a)*8.4f,site==2 ? 4.15f : 3.35f,Room.Cos(a)*8.4f,a+(float)Math.PI,site==2 ? -.36f : -.25f);
            Begin(0x6D7B73);
            Draw(room);
            if(site==Venue.BellCourt) CourtBanners(time);
            if (site==Venue.BellCourt)
            {
                actors.Figure(-1.3f,-2.37f,1.1f,Room.Colors[0],0,2,.105f,false,0,0,0,true,0,time);
                actors.Figure(.50f,-1.85f,-2.04f,Room.Colors[1],2,0,-.115f,false,0,.65f,0,false,0,time,true);
            }
            else if(site!=Venue.Harbor)
            {
                actors.Figure(-.67f,-.6f,2.7f,Room.Colors[0],1,0,.15f,false);
                actors.Figure(1.35f,1.92f,-.9f,Room.Colors[1],0,1,-.08f,false,1);
            }
            Draw(actors);
            Illuminate(site,time);
            if(site>=Venue.BellCourt) BellHorizon();
            if(title)
            {
                int span=Width*56/100;
                for(int col=0;col<span;col++)
                {
                    float t=(float)col/span;
                    int keep=(int)(51+204*t*t*(3-2*t)), dim=255-keep;
                    for(int at=col;at<Pixels.Length;at+=Width)
                    {
                        int color=Pixels[at];
                        int r=(((color>>16)&255)*keep+17*dim)/255, g=(((color>>8)&255)*keep+29*dim)/255, b=((color&255)*keep+36*dim)/255;
                        Pixels[at]=RGB((r<<16)|(g<<8)|b);
                    }
                }
            }
        }

        void DrawObjects(RoundState s, Fighter me)
        {
            foreach (var f in s.Fighters)
            {
                if (f != null && !f.Alive && f.Id != me.Id && s.Time - f.LastHit < .60f)
                {
                    float age = Room.Clamp((s.Time - f.LastHit) / .60f, 0, 1);
                    actors.Basis(f.X,0,f.Z,f.Yaw);
                    for (int i=0;i<10;i++)
                    {
                        float angle = i*2.39f + f.Id;
                        float reach = .10f + age*(.34f + .17f*(i%3));
                        float y = .32f + .14f*i + age*.16f - age*age*.92f;
                        float size = (.13f - age*.105f)*(i%2==0 ? 1 : .77f);
                        actors.Box(reach*Room.Sin(angle),Math.Max(.025f,y),reach*Room.Cos(angle),size,size*2.5f,size,i%3==0 ? Room.Colors[f.Id] : 0xE0D8B7);
                    }
                }
                if (f != null && f.DecoyUntil > s.Time)
                {
                    actors.Basis(f.DecoyX,0,f.DecoyZ,0);
                    actors.Box(0,.023f,0,.21f,.070f,.21f,0x304541);
                    actors.Ring(0,.105f,0,.045f,.093f,0xEBAE65,12);
                }
            }
            if (s.Rule != Rule.Courier) return;
            Point2 gate = Venue.Gate(s.Gate);
            actors.Basis(gate.X,0,gate.Z,s.Gate*Room.Tau/3);
            actors.Ring(0,.025f,0,1.06f,1.25f,0xFFB861,48);
            for (int side = -1; side <= 1; side += 2)
            {
                actors.Box(side*1.12f,.04f,0,.087f,2.1f,.087f,0xBD9559);
                actors.Box(side*1.12f,1.92f,0,.15f,.31f,.15f,0xFFEDAD);
            }
            actors.Box(0,2.16f,0,2.31f,.079f,.09f,0xE6AE6C);
            for (int lamp=0;lamp<=s.Gate;lamp++)
                actors.Box((lamp-s.Gate*.5f)*.18f,2.28f,0,.1f,.20f,.095f,0xFFE1A1);
            if (s.Carrier == me.Id) return;
            float px = s.CoreX, pz = s.CoreZ, height = .78f;
            if (s.Carrier >= 0 && s.Fighters[s.Carrier] != null)
            {
                px = s.Fighters[s.Carrier].X; pz = s.Fighters[s.Carrier].Z; height = s.Fighters[s.Carrier].Altitude + 1.98f;
            }
            height += .062f*Room.Sin(s.Time*3.2f);
            actors.Basis(px,height,pz,s.Time*1.55f);
            actors.Beam(new V3(-.19f,0,0),new V3(0,.24f,0),.052f,.065f,0xFFE1A3);
            actors.Beam(new V3(0,.24f,0),new V3(.19f,0,0),.052f,.065f,0xFFE1A3);
            actors.Beam(new V3(.19f,0,0),new V3(0,-.24f,0),.052f,.065f,0xDB9464);
            actors.Beam(new V3(0,-.24f,0),new V3(-.19f,0,0),.052f,.065f,0xDB9464);
            actors.Box(0,-.053f,0,.109f,.106f,.109f,0xFFF3C8);
        }

        void CombatEffects(RoundState s, Fighter me)
        {
            actors.Basis(0, 0, 0, 0);
            foreach (var e in s.Events)
            {
                float age = s.Time - e.Time;
                if (age < 0 || age > .23f)
                    continue;
                if (e.Kind == SoundKind.Shot && age < .095f)
                {
                    float reach = Room.Len(e.EndX - e.X, e.EndZ - e.Z);
                    if (reach < .25f)
                        continue;
                    V3 tail = V3.Mix(new V3(e.X, e.Y - .12f, e.Z), new V3(e.EndX, e.EndY, e.EndZ), Math.Min(.90f, .60f / reach));
                    actors.Beam(tail, new V3(e.EndX, e.EndY, e.EndZ), .018f, .018f, 0xFFE7AA);
                }
                else if (e.Kind == SoundKind.Parry || e.Kind == SoundKind.Impact || e.Kind == SoundKind.Hit)
                {
                    if (e.Actor == me.Id && e.Kind != SoundKind.Impact)
                        continue;
                    int color = e.Kind == SoundKind.Hit ? 0xE19570 : 0xF6E7A1;
                    float t = age / .23f, size = e.Kind == SoundKind.Parry ? .56f : .31f;
                    for (int i = 0; i < 6; i++)
                    {
                        float a = e.Id + i * 2.39f, dx = Room.Sin(a) * size, dz = Room.Cos(a) * size;
                        float dy = size * (.27f + .18f * (i % 3));
                        V3 head = new V3(e.X + dx * t, e.Y + dy * t - .1f * t * t, e.Z + dz * t);
                        actors.Beam(head, new V3(head.X + dx * .30f, head.Y + dy * .30f, head.Z + dz * .30f), .020f, .020f, color);
                    }
                }
            }
        }

        void HeldWeapon(RoundState s, Fighter p)
        {
            bool gun = p.Weapon > 0;
            float wind = Wind(s, p), swing = Swing(s, p);
            float guard = Math.Max(p.Blocking ? .85f : 0,Room.Clamp((p.GuardUntil-s.Time)/.055f,0,1));
            float dash = Room.Clamp((p.DashUntil - s.Time) / Arena.DashWindow, 0, 1);
            float bob = p.Moving && !Steady ? Room.Sin(p.TravelPhase) * .010f : 0;
            float bank=Steady ? 0 : Room.Clamp((p.VelX*Room.Cos(p.Yaw)-p.VelZ*Room.Sin(p.Yaw))/8,-1,1)*.023f;
            float knock = Room.Clamp(1 - (s.Time - p.LastHit) / .18f, 0, 1);
            float swap = gun ? 0 : 1;
            V3 hand = new V3(.193f - bank + .045f * wind * swap - .15f * swing * swap - .13f * guard,
                -.171f + bob + .023f * wind - .026f * dash - .013f * knock, .48f - .035f * swing);
            var h = viewModel;
            h.Faces.Clear();
            h.Basis(0, 0, 0, 0);
            V3 wrist = new V3(hand.X + .065f, hand.Y - .080f, hand.Z - .093f);
            h.WristGuard(hand,wrist);
            if (gun)
            {
                float reload = Room.Clamp((p.NextAttack - s.Time) / 1.23f, 0, 1);
                float dip = .089f * Room.Sin(reload * (float)Math.PI);
                V3 breech = new V3(hand.X, hand.Y + .052f, hand.Z);
                V3 muzzle = new V3(hand.X - .040f, hand.Y + .087f - dip + .076f * swing, hand.Z + .265f);
                h.Beam(hand, breech, .066f, .086f, 0x544D40);
                h.Beam(breech, muzzle, .076f, .065f, 0x354545);
                h.Beam(new V3(breech.X, breech.Y + .029f, breech.Z), new V3(muzzle.X, muzzle.Y + .030f, muzzle.Z), .053f, .022f, 0x94A49A);
                h.Beam(V3.Mix(breech, muzzle, .70f), V3.Mix(breech, muzzle, .78f), .080f, .072f, wind > .08f ? 0xFFDF91 : 0xC17D50);
                h.Box(breech.X, breech.Y + .034f, breech.Z, .041f, .014f, .021f, 0x34423D);
                if(p.Weapon==2) {h.Beam(new V3(breech.X+.052f,breech.Y,breech.Z),new V3(muzzle.X+.055f,muzzle.Y,muzzle.Z-.035f),.063f,.063f,0x596C68);h.Box(breech.X,breech.Y-.02f,breech.Z+.11f,.14f,.048f,.11f,0xB5865D);}
                if (p.LastStrike == Strike.Shot && s.Time - p.LastAttack < .085f)
                    h.Beam(muzzle, new V3(muzzle.X - .025f, muzzle.Y + .017f, muzzle.Z + .24f), .044f, .042f, 0xFFF0A7);
            }
            else
            {
                // 3연계 검 고유 1인칭 모션: 1타 우→좌 가로 베기 / 2타 좌→우 역손 올려베기 / 3타 상단 대각 강베기!
                int combo = p.Combo;
                float flip = combo == 2 ? -1f : 1f;
                float yLift = combo == 3 ? .28f * wind - .34f * swing : combo == 2 ? -.10f * wind + .22f * swing : .17f * wind - .040f * swing;
                float xSweep = combo == 3 ? .14f * wind - .24f * swing : .34f * wind * flip - .62f * swing * flip;
                V3 tip = new V3(.065f + xSweep - .39f * guard,
                    .038f + yLift + .115f * guard, 1.01f - .41f * wind - .12f * guard + (combo == 3 ? .08f * swing : 0));
                h.Blade(hand, tip, .035f, .014f, p.SightPower, Theme);
                // 시각 차단 단계별 검날 불꽃 연출 (시각을 포기할수록 검이 뜨겁게 타오름!)
                if (p.SightPower >= 1)
                {
                    int emberCount = p.SightPower == 1 ? 4 : p.SightPower == 2 ? 7 : 10;
                    int sparkOut = Theme == BladeTheme.Eclipse ? 0xD452FF : Theme == BladeTheme.Jade ? 0x5CEBD6 : (p.SightPower >= 2 ? 0xFF5D29 : 0xF07B3C);
                    int sparkIn = Theme == BladeTheme.Eclipse ? 0xFFE3FF : 0xFFF2AA;
                    for (int k = 0; k < emberCount; k++)
                    {
                        float along = .22f + .74f * ((k + (s.Time * 3.2f) % 1f) / emberCount);
                        var pt = V3.Mix(hand, tip, Math.Min(1f, along));
                        float sway = .012f * Room.Sin(s.Time * 15f + k * 2.1f);
                        float hgt = .024f + .018f * p.SightPower;
                        h.Spark(new V3(pt.X + sway, pt.Y, pt.Z), new V3(pt.X - sway * .6f, pt.Y + hgt, pt.Z + .015f),
                            .007f + .004f * p.SightPower, sparkOut, sparkIn);
                    }
                }
                if(swing>.1f && p.LastStrike!=Strike.Flame)
                {
                    int trailCol = Theme == BladeTheme.Eclipse ? 0xD682FF : Theme == BladeTheme.Jade ? 0x7FF5DC : (p.SightPower>=2 ? 0xFF8B47 : p.SightPower==1 ? 0xF5B87B : 0xB4D8C6);
                    h.Ribbon(new V3(hand.X,hand.Y,hand.Z+.10f),tip,new V3(tip.X+.15f*flip*swing,tip.Y+(combo==3 ? .18f : .07f)*swing,tip.Z-.095f),trailCol);
                }
            }
            if (p.Windup==Strike.Flame || p.LastStrike==Strike.Flame && s.Time-p.LastAttack<.34f)
                CastingHand(h,s,p);
            else if (p.EarPower > 0)
                WindHand(h, s, p);
            Array.Clear(depth, 0, depth.Length);
            Camera(0, 0, 0, 0, 0);
            Draw(h);
        }

        static float Wind(RoundState s, Fighter p)
        {
            return p.Windup == Strike.None ? 0 : Room.Clamp(1 - (p.StrikeAt - s.Time) / (p.Windup==Strike.Flame ? Powers.Charge(p.CastTier) : Arena.WindupTime(p.Windup, p.Bot)), 0, 1);
        }

        static float Swing(RoundState s, Fighter p)
        {
            float t = (s.Time - p.LastAttack) / .28f;
            return t < 0 || t >= 1 ? 0 : (1 - t) * Room.Sin(Math.Min(1, t * 5) * 1.57f);
        }

        void Echo(RoundState state, int ear)
        {
            int n = Math.Min(pulses.Count, 8);
            if (n == 0 || ear != 0)
            {
                int shade = (ear > 0 && n > 0) ? (int)(10 * Room.Clamp(1 - (state.Time - pulses[pulses.Count - 1].Time) / .3f, 0, 1)) : 0;
                int col = RGB(((4 + shade) << 16) | ((8 + shade) << 8) | (9 + shade));
                for (int i = 0; i < Pixels.Length; i++)
                    Pixels[i] = col;
                return;
            }

            for (int j = 0; j < n; j++)
            {
                var e = pulses[pulses.Count - n + j];
                float age = Math.Max(0,state.Time-e.Time);
                bool impact = e.Kind == SoundKind.Shot || e.Kind == SoundKind.Burst || e.Kind == SoundKind.Impact || e.Kind==SoundKind.FireImpact || e.Kind==SoundKind.FireCast || e.Kind==SoundKind.FlameSlash || e.Kind==SoundKind.BossPulse;
                float radius = .12f + age * (impact ? 24 : 13);
                float trail = impact ? 2.25f : 1.45f;
                float inner = Math.Max(0,radius-trail), outer = radius+.16f;
                bands[j] = new Wavefront { X=e.X, Y=e.Y, Z=e.Z, Radius=radius, InnerSquared=inner*inner,
                    OuterSquared=outer*outer, Trail=trail, Energy=1-age/.54f, Danger=IsDangerCue(e.Kind) };
            }

            float lx = x, ly = y, lz = z, lsy = sy, lcy = cy, lsp = sp, lcp = cp;
            int w = Width, h = Height;
            Array.Copy(Pixels, previewPixels, Pixels.Length);
            ForRows(h, yy =>
            {
                float ydir = ry[yy] * lcp + lsp, forward = lcp - ry[yy] * lsp;
                for (int xx = 0; xx < w; xx++)
                {
                    int i = yy * w + xx, original = previewPixels[i];
                    float strength = 0, dangerStrength = 0;
                    if (depth[i] > .05f)
                    {
                        float d = 1 / depth[i], wx = lx + (rx[xx] * lcy + forward * lsy) * d, wz = lz + (forward * lcy - rx[xx] * lsy) * d, wy = ly + ydir * d;
                        for (int j = 0; j < n; j++)
                        {
                            Wavefront band = bands[j];
                            float dx = wx-band.X, dy=wy-band.Y, dz=wz-band.Z;
                            float squared = dx*dx+dy*dy+dz*dz;
                            if (squared < band.InnerSquared || squared > band.OuterSquared) continue;
                            float behind = band.Radius-(float)Math.Sqrt(squared);
                            float crest = Math.Max(0,1-Math.Abs(behind)*8.2f);
                            float after = Math.Max(0,1-Math.Abs(behind-.32f)*11)*.48f;
                            after += Math.Max(0,1-Math.Abs(behind-.69f)*12)*.24f;
                            float detail = .10f;
                            if (xx+1<w && yy+1<h)
                            {
                                bool edge = planes[i]!=planes[i+1] || planes[i]!=planes[i+w] ||
                                    Math.Abs(depth[i]-depth[i+1])>depth[i]*.045f || Math.Abs(depth[i]-depth[i+w])>depth[i]*.045f;
                                bool seam = Math.Abs(((original>>8)&255)-((previewPixels[i+1]>>8)&255))>22 ||
                                    Math.Abs(((original>>8)&255)-((previewPixels[i+w]>>8)&255))>22;
                                detail = edge ? .88f : seam ? .46f : .10f;
                            }
                            float decay = Room.Clamp(1-behind/band.Trail,0,1);
                            float val = band.Energy*Math.Max(crest+after,detail*decay*decay);
                            if (band.Danger) dangerStrength = Math.Max(dangerStrength, val);
                            else strength = Math.Max(strength, val);
                        }
                    }

                    // 듀얼 컬러 에코 비전: 일반 파동은 비취·청록, 위험·화염 파동은 강렬한 주홍·금빛!
                    float glow = Math.Min(1, strength * 1.32f);
                    float dGlow = Math.Min(1, dangerStrength * 1.42f);
                    int red = Math.Min(255, 4 + (int)(226 * glow * glow) + (int)(248 * dGlow));
                    int green = Math.Min(255, 8 + (int)(238 * glow) + (int)(138 * dGlow * dGlow + 70 * dGlow));
                    int blue = Math.Min(255, 9 + (int)(218 * glow) + (int)(45 * dGlow));
                    Pixels[i] = RGB((red << 16) | (green << 8) | blue);
                }
            });
        }
    }
}
