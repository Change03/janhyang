using System;

namespace Janhyang
{
    sealed partial class Shapes
    {
        public static readonly int[] HarborPaint =
        {
            0x73968D,
            0xA6604D,
            0x567E91
        };
        public static Shapes Shipyard()
        {
            var s = new Shapes();
            s.Ring(0, -1.22f, 0, 0, 145, 0x517C83, 80);
            s.Ring(0, -.036f, 0, 0, 63.2f, 0xA1AAA0, 88);
            s.Ring(0, -.020f, 0, 52, 60.9f, 0x878B80, 84);
            s.Ring(0, -.012f, 0, 26, 29.5f, 0x748982, 80);
            s.Ring(0, -.011f, 0, 27.55f, 27.69f, 0xCDC5A6, 80);
            s.Ring(0, -.008f, 0, 60.82f, 61.35f, 0xDFBA70, 84);
            s.Wall(62.85f, -1.21f, -.03f, 80, 0x566866);
            for (int n = 0; n < 6; n++)
            {
                var radial = Field.Point(n, 0, 0);
                s.Basis(radial.X, 0, radial.Z, n * Room.Tau / 6);
                for (int k = 0; k < 10; k++)
                    s.Box(-.05f, .002f, 12 + 4.7f * k, .12f, .008f, 1.45f, 0xC9C3A6);
                for (int k = 0; k < 3; k++)
                    s.Box(-3 + k * .60f, .003f, 44.5f, .28f, .007f, 2.7f, 0xCCB98A);
                s.Box(0, 0, 62.5f, 9.3f, .43f, .48f, 0x606E70);
                s.Box(0, .42f, 62.5f, 9.5f, .08f, .50f, 0xCCD0AC);
                for (int k = -1; k <= 1; k += 2)
                {
                    s.Box(k * 5.5f, -1, 63.75f, .36f, 1.85f, .39f, 0x635E52);
                    s.Box(k * 5.5f, .44f, 63.75f, .39f, .23f, .42f, 0xF0CE81);
                }

                if (n % 2 == 0)
                    HarborCrane(s, n);
                else
                {
                    var hull = Field.Point(n, 82, 2);
                    s.Basis(hull.X, -1.15f, hull.Z, n * Room.Tau / 6);
                    s.Taper(0, 0, 0, 3.5f, 6.1f, 4.0f, 7.5f, 2.0f, 0, 0, 0x51666C);
                    s.Box(0, 2.0f, -1.0f, 5.2f, 1.4f, 6.5f, 0x9CA79F);
                    s.Box(0, 3.4f, -1.5f, 3.4f, 1.35f, 4.0f, 0xCDD1BC);
                    s.Box(0, 3.8f, .52f, 3.0f, .48f, .05f, 0x536C73);
                    s.Box(0, 4.75f, -2.7f, .6f, 1.5f, .65f, 0xAD6A4D);
                }
            }

            s.Basis(-13, -.65f, 68.25f, 0);
            s.Taper(0, 0, 0, 2.60f, 2.60f, 2.12f, 2.12f, 4.3f, 0, 0, 0xDED1AC);
            s.Taper(0, 4.3f, 0, 2.12f, 2.12f, 1.75f, 1.75f, 4.0f, 0, 0, 0xA45648);
            s.Taper(0, 8.3f, 0, 1.75f, 1.75f, 1.38f, 1.38f, 4.0f, 0, 0, 0xD7CAB0);
            s.Taper(0, 12.3f, 0, 1.86f, 1.86f, 1.86f, 1.86f, .4f, 0, 0, 0x49696F);
            s.Taper(0, 12.7f, 0, 1.18f, 1.18f, 1.18f, 1.18f, 1.55f, 0, 0, 0xF7D99C);
            s.Taper(0, 14.25f, 0, 1.60f, 1.60f, .06f, .06f, 1.7f, 0, 0, 0x984C40);
            for (int i = 0; i < 8; i++)
                s.Box(Room.Sin(i * Room.Tau / 8) * 1.08f, 12.68f, Room.Cos(i * Room.Tau / 8) * 1.08f, .12f, 1.6f, .12f, 0x586B67);
            var covers = Venue.All[Venue.Harbor].Cover;
            for (int i = 0; i < covers.Length; i++)
            {
                var b = covers[i];
                if(i>=36)
                {
                    s.Basis(b.X,0,b.Z,0);
                    s.Box(0,0,0,b.W*2,b.H-.16f,b.D*2,0x748D8A);
                    s.Box(0,b.H-.16f,0,b.W*2+.02f,.16f,b.D*2+.02f,0xBEC4AC);
                    for(int side=-1;side<=1;side+=2)
                    {
                        s.Box(0,b.H*.46f,side*(b.D+.02f),b.W*2,.17f,.04f,0xE4B772);
                        for(float xx=-b.W+.33f;xx<b.W;xx+=.98f)
                            s.Box(xx,.07f,side*(b.D+.018f),.10f,b.H-.27f,.06f,0x586F70);
                    }
                    continue;
                }
                int district = i / 6, part = i % 6, color = HarborPaint[district % 3];
                s.Basis(b.X, 0, b.Z, 0);
                s.Box(0, 0, 0, 2 * b.W, b.H - .118f, 2 * b.D, part == 0 ? color : part == 5 ? Shade(color, .95f) : 0x939C8E);
                s.Box(0, b.H - .12f, 0, b.W * 2 + .035f, .12f, b.D * 2 + .035f, part == 0 ? 0xD4C9A8 : 0xC6BA98);
                if (part == 0 || part == 5)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float wall = side * (b.D + .012f);
                        for (float j = -b.W + .3f; j < b.W - .12f; j += .65f)
                            s.Box(j, .11f, wall, .052f, b.H - .38f, .045f, Shade(color, .78f));
                        s.Box(0, b.H * .25f, wall, b.W * 2, .12f, .08f, 0xCFB486);
                        s.Box(0, .06f, wall + side * .045f, Math.Min(2.3f, b.W * 1.5f), b.H * .68f, .06f, 0x465C60);
                        for (float y = .22f; y < b.H * .62f; y += .27f)
                            s.Box(0, y, wall + side * .085f, Math.Min(2.18f, b.W * 1.45f), .036f, .038f, 0x748383);
                        s.Box(0, b.H * .56f, wall + side * .115f, Math.Min(2.0f, b.W * 1.4f), .13f, .045f, 0xE4B66D);
                        s.Box(.74f, .80f, wall + side * .123f, .22f, .06f, .038f, 0xC7C4A8);
                        if (part == 0)
                        {
                            float xx = b.W * .67f;
                            s.Box(xx, b.H * .44f, wall + side * .075f, 1.02f, .54f, .04f, 0x405961);
                            for (int tick = 0; tick <= district % 3; tick++)
                                s.Box(xx - .27f + tick * .24f, b.H * .44f + .105f, wall + side * .108f, .105f, .34f, .04f, 0xE5C69A);
                        }

                        for (int q = -1; q <= 1; q++)
                            s.Box(q * .42f, b.H * .80f, wall + side * .035f, .36f, .26f, .055f, 0xBCD7D1);
                        s.Box(side * (b.W + .022f), b.H * .50f, 0, .06f, .34f, b.D * 1.45f, 0xCAD4C1);
                    }
                }
                else
                {
                    s.Box(0, b.H - .22f, b.D + .014f, b.W * 2 - .1f, .085f, .042f, color);
                    if (part >= 1 && part <= 3)
                        for (int k = -1; k <= 1; k++)
                            s.Box(b.W - .17f, b.H + .002f, k * .51f, .20f, .009f, .28f, 0xF2C983);
                    for (int k = -1; k <= 1; k += 2)
                        s.Box(k * (b.W - .20f), .055f, b.D + .018f, .11f, Math.Max(.16f, b.H - .25f), .05f, 0x566B6B);
                }
            }

            return s;
        }

        static void HarborCrane(Shapes s, int n)
        {
            var q = Field.Point(n, 70, -9);
            s.Basis(q.X, 0, q.Z, n * Room.Tau / 6);
            const int paint = 0xC18B5D, edge = 0xDBB17D, iron = 0x526C70;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Beam(new V3(side * 2, 0, -1.65f), new V3(side * .65f, 8, 0), .34f, .38f, paint);
                s.Beam(new V3(side * 2, 0, 2), new V3(side * .65f, 8, 0), .34f, .38f, paint);
                s.Beam(new V3(side * 1.7f, 1, 1.65f), new V3(-side, 5.8f, 0), .15f, .17f, edge);
            }

            s.Box(0, 7.4f, 0, 3.3f, 1.1f, 2.4f, iron);
            s.Box(-1, 8.4f, 0, 1.35f, 1.35f, 1.7f, 0xC7CCB1);
            s.Box(0, 8.25f, -2.3f, 2.4f, 1.05f, 2.5f, paint);
            s.Beam(new V3(0, 8.9f, -2), new V3(0, 12.7f, 10), .36f, .42f, edge);
            s.Beam(new V3(0, 10.3f, -2), new V3(0, 13.6f, 10), .22f, .28f, paint);
            for (int k = 0; k < 6; k++)
            {
                var a = new V3(0, 9.1f + k * .60f, -2 + k * 2);
                s.Beam(a, new V3(0, a.Y + 1.6f, a.Z + 1.87f), .12f, .14f, paint);
            }

            s.Beam(new V3(0, 12.7f, 9.8f), new V3(0, 5.6f, 9.8f), .068f, .068f, iron);
            s.Box(0, 5.35f, 9.8f, .52f, .35f, .46f, edge);
        }

        public void Parcel(Supply kind, float clock)
        {
            int c = Field.Colors[(int)kind];
            float bob = .06f * Room.Sin(clock * 2.9f);
            Box(0, .025f, 0, .91f, .19f, .73f, 0x394F50);
            Box(0, .20f, 0, .93f, .09f, .75f, c);
            if (kind == Supply.Medicine)
            {
                Box(0, .34f + bob, 0, .60f, .40f, .32f, 0xD3DDC1);
                for (int j = -1; j <= 1; j += 2)
                {
                    Box(0, .42f + bob, j * .167f, .095f, .24f, .025f, 0x3E8D6D);
                    Box(0, .49f + bob, j * .171f, .26f, .085f, .026f, 0x3E8D6D);
                }
            }
            else if (kind == Supply.Rifle || kind == Supply.Scatter)
            {
                Box(-.25f, .39f + bob, 0, .26f, .16f, .14f, 0x9C7258);
                Box(.02f, .48f + bob, 0, .40f, .18f, .18f, 0x4C6264);
                Box(.32f, .53f + bob, 0, kind == Supply.Rifle ? .49f : .34f, .09f, kind == Supply.Rifle ? .09f : .23f, c);
                Box(.03f, .68f + bob, 0, .21f, .06f, .07f, c);
            }
            else
            {
                Taper(0, .32f + bob, 0, .055f, .055f, .25f, .25f, .30f, 0, 0, c);
                Taper(0, .62f + bob, 0, .25f, .25f, .035f, .035f, .26f, 0, 0, Shade(c, .85f));
                Ring(0, .60f + bob, 0, .32f, .36f, c, 16);
            }
        }
    }

    public partial class Scene
    {
        void Provisions(RoundState s, Fighter viewer)
        {
            for (int i = 0; i < Field.Count; i++)
            {
                if (!Field.Has(s, i))
                    continue;
                var q = Field.Location(i);
                if (Room.Len(q.X - viewer.X, q.Z - viewer.Z) > 36)
                    continue;
                actors.Basis(q.X, Room.Support(q.X, q.Z, 0, s.Site), q.Z, i * 1.19f);
                actors.Parcel(Field.Type(i, s), s.Time + i);
            }

            foreach (var f in s.Fighters)
                if (f != null && f.Alive && f.AnchorUntil > s.Time)
                {
                    actors.Basis(f.AnchorX, f.AnchorY + .06f, f.AnchorZ, s.Time);
                    actors.Ring(0, 0, 0, .40f, .49f, Field.Colors[(int)Supply.Anchor], 20);
                    actors.Box(0, 0, 0, .12f, .57f, .12f, 0xDBC6EF);
                }
        }

        void FieldEffects(RoundState s)
        {
            foreach (var e in s.Events)
            {
                float age = s.Time - e.Time;
                if (age < 0 || age > .46f)
                    continue;
                actors.Basis(e.X, e.Y, e.Z, e.Yaw);
                if (e.Kind == SoundKind.Shockwave || e.Kind == SoundKind.Repel || e.Kind == SoundKind.Pickup || e.Kind == SoundKind.FireJet || e.Kind == SoundKind.GustHit)
                {
                    float r = e.Kind == SoundKind.Shockwave ? .35f + Math.Min(1, age / .36f) * 5.25f : .20f + age * 1.75f;
                    int color = e.Kind == SoundKind.FireJet ? 0xFFAD61 : e.Kind == SoundKind.Pickup ? Field.Colors[e.Variant] : 0x9CE0D9;
                    actors.Ring(0, age * .52f, 0, r, r + .09f * (1 - age / .47f), color, 32);
                    if (e.Kind == SoundKind.FireJet)
                        for (int i = 0; i < 4; i++)
                            actors.Spark(new V3(Room.Sin(i * 1.57f) * r, .02f, Room.Cos(i * 1.57f) * r), new V3(0, .85f + age, 0), .055f, 0xD96B47, 0xFFD090);
                }

                if (e.Kind == SoundKind.Jump || e.Kind == SoundKind.WallKick || e.Kind == SoundKind.AirCut)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float extent = e.Kind == SoundKind.AirCut ? 3.5f : .85f;
                        float start = extent * age / .46f, tail = Math.Min(extent, start + .85f);
                        actors.Ribbon(new V3(side * .38f, .13f, start), new V3(side * .49f, .19f, start + .12f), new V3(side * .27f, .36f, tail), 0xACDECF);
                    }
                }

                if (e.Kind == SoundKind.Recall || e.Kind == SoundKind.Scatter)
                {
                    actors.Basis(0, 0, 0, 0);
                    var from = new V3(e.X, e.Y, e.Z);
                    var to = new V3(e.EndX, e.EndY, e.EndZ);
                    if (e.Kind == SoundKind.Recall)
                    {
                        for (int i = 0; i < 5; i++)
                            actors.Beam(V3.Mix(from, to, i / 5f), V3.Mix(from, to, (i + .45f) / 5f), .045f, .055f, 0xC39DDE);
                    }
                    else if (age < .11f)
                    {
                        for (int i = -2; i <= 2; i++)
                        {
                            float offset = i * .044f * Room.Len(to.X - from.X, to.Z - from.Z);
                            var end = new V3(to.X + Room.Cos(e.Yaw) * offset, to.Y, to.Z - Room.Sin(e.Yaw) * offset);
                            actors.Beam(V3.Mix(from, end, .24f), end, .018f, .018f, 0xECCE91);
                        }
                    }
                }
            }
        }
    }
}
