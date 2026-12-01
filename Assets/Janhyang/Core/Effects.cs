using System;

namespace Janhyang
{
    sealed partial class Shapes
    {
        public void Ribbon(V3 a, V3 b, V3 c, int color)
        {
            Faces.Add(new Face(Place(a.X, a.Y, a.Z), Place(b.X, b.Y, b.Z), Place(c.X, c.Y, c.Z), color));
        }

        public void WindArc(float radius, float start, float length, float z, float tilt, int color)
        {
            for (int i = 0; i < 12; i++)
            {
                float a=start+length*i/12, b=a+length/12;
                float width=radius*(.015f+.085f*Room.Sin((i+.5f)*(float)Math.PI/12));
                float ax=Room.Cos(a), ay=Room.Sin(a), bx=Room.Cos(b), by=Room.Sin(b);
                var p=new V3(ax*radius,ay*radius*tilt,z+ay*radius*(1-Math.Abs(tilt)));
                var q=new V3(bx*radius,by*radius*tilt,z+by*radius*(1-Math.Abs(tilt)));
                var inset=new V3(bx*(radius-width),by*(radius-width)*tilt,z+by*(radius-width)*(1-Math.Abs(tilt)));
                Ribbon(p,q,inset,color);
                Ribbon(p,inset,new V3(ax*(radius-width),ay*(radius-width)*tilt,z+ay*(radius-width)*(1-Math.Abs(tilt))),color);
            }
        }

        public void Spark(V3 a, V3 b, float radius, int outer, int core)
        {
            V3 mid = V3.Mix(a, b, .66f);
            V3 left = new V3(mid.X - radius, mid.Y, mid.Z), right = new V3(mid.X + radius, mid.Y, mid.Z);
            V3 high = new V3(mid.X, mid.Y + radius, mid.Z), low = new V3(mid.X, mid.Y - radius, mid.Z);
            Ribbon(a, left, high, outer);
            Ribbon(a, high, right, core);
            Ribbon(a, right, low, outer);
            Ribbon(a, low, left, outer);
            Ribbon(b, high, left, core);
            Ribbon(b, right, high, core);
            Ribbon(b, low, right, outer);
            Ribbon(b, left, low, outer);
        }
    }

    public partial class Scene
    {
        static void CastingHand(Shapes shapes, RoundState state, Fighter p)
        {
            bool charging = p.Windup == Strike.Flame;
            float t = charging ? 1 - (p.StrikeAt - state.Time) / Powers.Charge(p.CastTier) : 1 - (state.Time - p.LastAttack) / .34f;
            t = Room.Clamp(t, 0, 1);
            var palm = new V3(-.22f + .058f * t, -.235f + .118f * t, .48f + .046f * t);
            var wrist = new V3(palm.X - .070f, palm.Y - .051f, palm.Z - .060f);
            shapes.Beam(new V3(-.32f, -.36f, .18f), wrist, .115f, .091f, 0x344945);
            shapes.Beam(wrist, palm, .082f, .07f, 0xA28B66);
            shapes.Box(palm.X, palm.Y, palm.Z, .072f, .036f, .079f, 0x475451);
            for (int i = 0; i < 4; i++)
            {
                var knuckle = new V3(palm.X - .032f + i * .017f, palm.Y + .024f, palm.Z + .025f);
                shapes.Beam(knuckle, new V3(knuckle.X + (i - 1.5f) * .007f, knuckle.Y + .016f + .012f * t, knuckle.Z + .057f), .012f, .011f, 0x969B82);
            }

            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f + state.Time * 9, r = (.015f + .027f * t) * (1 + i % 3 * .26f);
                var ember = new V3(palm.X + Room.Cos(a) * r, palm.Y + .062f + r * Room.Sin(a), palm.Z + .034f + .027f * t);
                shapes.Spark(ember, new V3(ember.X + .009f * Room.Sin(a), ember.Y + .025f + .029f * t, ember.Z + .02f), .007f + .006f * t, 0xF2682B, 0xFFE79C);
            }
        }

        // 청각 차단(1~3단) 시 왼손 주위에 감도는 비취빛 바람 기류 뷰모델
        static void WindHand(Shapes shapes, RoundState state, Fighter p)
        {
            float lift = p.WingTier > 0 ? .065f : .018f * p.EarPower;
            float sway = .012f * Room.Sin(state.Time * (5f + p.EarPower * 2f));
            var palm = new V3(-.25f + sway, -.245f + lift, .44f);
            var wrist = new V3(palm.X - .065f, palm.Y - .055f, palm.Z - .075f);
            shapes.Beam(new V3(-.34f, -.38f, .16f), wrist, .102f, .082f, 0x2F4648);
            shapes.Beam(wrist, palm, .072f, .062f, 0x628A86);
            int rings = Math.Min(3, p.EarPower + (p.WingTier > 0 ? 1 : 0));
            for (int k = 0; k < rings; k++)
            {
                float a = state.Time * (7f + k * 2.5f) + k * 2.1f;
                float r = .042f + .018f * k;
                var aPt = new V3(palm.X + Room.Cos(a) * r, palm.Y + .035f + .016f * k + Room.Sin(a) * r * .55f, palm.Z + .02f);
                var bPt = new V3(palm.X + Room.Cos(a + 1.15f) * r, palm.Y + .045f + .016f * k + Room.Sin(a + 1.15f) * r * .55f, palm.Z + .045f);
                shapes.Spark(aPt, bPt, .009f + .003f * p.EarPower, 0x5CC9BE, 0xD8FFF6);
            }
        }

        // 전장 분위기용 경량 3D 환경 부유 파티클 (낙엽·불티·빛먼지·해무)
        void AmbientMotes(RoundState s)
        {
            if (Steady) return;
            actors.Basis(0, 0, 0, 0);
            bool bell = s.Site == Venue.BellCourt;
            bool harbor = s.Site == Venue.Harbor;
            float span = harbor ? 18f : 9.8f;
            int outer = bell ? 0xF57D45 : harbor ? 0x8EB8B2 : 0xD9C28E;
            int core = bell ? 0xFFE39E : harbor ? 0xD8EDE9 : 0xFFF5D4;
            for (int i = 0; i < 22; i++)
            {
                float seed = i * 2.39996f;
                float drift = s.Time * (bell ? .42f : .26f) + i * .61f;
                float r = (float)Math.Sqrt((i + .5f) / 22f) * span;
                float wx = (harbor ? x : 0f) + Room.Sin(seed + drift * .25f) * r;
                float wz = (harbor ? z : 0f) + Room.Cos(seed + drift * .21f) * r;
                float wy = .35f + ((i * 1.37f + s.Time * (bell ? .48f : .18f)) % (bell ? 5.8f : 4.2f));
                float sz = bell ? .026f : .018f;
                var a = new V3(wx, wy, wz);
                var b = new V3(wx + Room.Sin(drift * 2.3f) * .06f, wy + (bell ? .07f : .04f), wz + Room.Cos(drift * 1.9f) * .06f);
                actors.Spark(a, b, sz, outer, core);
            }
        }

        static readonly byte[][] heatFrames = BakeFire();
        static byte[][] BakeFire()
        {
            var frames = new byte[8][];
            for (int frame = 0; frame < frames.Length; frame++)
            {
                var image = new byte[64 * 64];
                float phase = Room.Tau * frame / frames.Length;
                for (int row = 0; row < 64; row++)
                    for (int col = 0; col < 64; col++)
                    {
                        float u = (col - 31.5f) / 32, v = (row - 31.5f) / 32;
                        float tip = (1 - v) * .5f;
                        float curl = .15f * Room.Sin(6 * v + phase) + .07f * Room.Sin(13 * v - 2 * phase);
                        float offset = (u - curl * tip) / (1 - .42f * tip);
                        float turbulence = .12f * Room.Sin(8 * u + 6 * v + phase) * Room.Cos(11 * v - phase) + .047f * Room.Sin(22 * u - 18 * v + 2 * phase);
                        float density = Room.Clamp(1 - offset * offset - (v - .13f) * (v - .13f) * 1.22f + turbulence, 0, 1);
                        image[row * 64 + col] = (byte)(255 * density * density);
                    }

                frames[frame] = image;
            }

            return frames;
        }

        void FlameLight(V3 center, float radius, float stretch, float strength, int frame, bool wind = false)
        {
            V3 eye = Eye(center);
            if (eye.Z < .24f || strength <= 0)
                return;
            V3 screen = Project(eye);
            float rx = Math.Min(Width * .20f, radius * zoom * screen.Z), ry = rx * stretch;
            if (rx < 1 || ry < 1)
                return;
            int left = Math.Max(0, (int)(screen.X - rx)), right = Math.Min(Width - 1, (int)(screen.X + rx));
            int top = Math.Max(0, (int)(screen.Y - ry)), bottom = Math.Min(Height - 1, (int)(screen.Y + ry));
            var sprite = heatFrames[frame & 7];
            float uscale = 32 / rx, vscale = 32 / ry, near = 1 / Math.Max(.18f, eye.Z - radius * .82f);
            for (int row = top; row <= bottom; row++)
            {
                int v = Math.Max(0, Math.Min(63, (int)((row - screen.Y) * vscale + 32))) * 64;
                for (int col = left, at = row * Width + left; col <= right; col++, at++)
                {
                    if (depth[at] > near)
                        continue;
                    int u = Math.Max(0, Math.Min(63, (int)((col - screen.X) * uscale + 32)));
                    int heat = sprite[v + u], alpha = (int)(heat * strength);
                    if (alpha < 2)
                        continue;
                    int color = Pixels[at], r = (color >> 16) & 255, g = (color >> 8) & 255, b = color & 255;
                    int green = 55 + heat * heat / 490, blue = 8 + heat * heat * heat / 115000;
                    int red = wind ? 55 + heat * heat / 380 : 255;
                    if (wind) { green = 207 + heat / 6; blue = 229 + heat / 12; }
                    r += ((red - r) * alpha) >> 8;
                    g += ((green - g) * alpha) >> 8;
                    b += ((blue - b) * alpha) >> 8;
                    Pixels[at] = RGB((r << 16) | (g << 8) | b);
                }
            }
        }

        void ClashFlash(Cue cue,float age)
        {
            V3 eye=Eye(new V3(cue.X,cue.Y,cue.Z));
            if(eye.Z<.30f || age>.46f) return;
            var center=Project(eye);
            float t=age/.46f;
            float width=Math.Min(Width*.37f,(.08f+1.41f*(float)Math.Sqrt(t+.01f))*zoom*center.Z);
            float height=width*.74f, near=1/Math.Max(.16f,eye.Z-.15f);
            if(width<2) return;
            int left=Math.Max(0,(int)(center.X-width)),right=Math.Min(Width-1,(int)(center.X+width));
            int top=Math.Max(0,(int)(center.Y-height)),bottom=Math.Min(Height-1,(int)(center.Y+height));
            for(int row=top;row<=bottom;row++)
            {
                float v=(row-center.Y)/height;
                for(int col=left,at=row*Width+left;col<=right;col++,at++)
                {
                    if(depth[at]>near) continue;
                    float u=(col-center.X)/width, r=u*u+v*v;
                    if(r>=1) continue;
                    float ring=Room.Clamp(1-Math.Abs(r-.71f)*11,0,1);
                    float core=Room.Clamp(1-r*3.8f,0,1);
                    float fade=(1-t)*(1-t*.48f);
                    int old=Pixels[at], coverage=(int)(255*fade*(.12f*(1-r)+ring*.73f+core*.63f));
                    int cr=u+v*.45f>0 ? 104 : 255, cg=u+v*.45f>0 ? 234 : 183, cb=u+v*.45f>0 ? 234 : 99;
                    cr+=(int)((255-cr)*core); cg+=(int)((250-cg)*core);cb+=(int)((232-cb)*core);
                    int red=(((old>>16)&255)*(255-coverage)+cr*coverage)/255;
                    int green=(((old>>8)&255)*(255-coverage)+cg*coverage)/255;
                    int blue=((old&255)*(255-coverage)+cb*coverage)/255;
                    Pixels[at]=RGB((red<<16)|(green<<8)|blue);
                }
            }
        }

        void Firelight(RoundState s, int meId)
        {
            int phase = (int)(s.Time * 19);
            foreach (var bolt in s.Flames)
            {
                float radius = bolt.Tier == 3 ? .37f : .24f;
                float travelled = Powers.Range[bolt.Tier]-bolt.Left;
                for (int i = 9; i >= 0; i--)
                {
                    float age = i * .017f, wave = phase * .4f + i * .9f;
                    if(age*Powers.BoltSpeed(bolt.Tier)>travelled) continue;
                    var pos = new V3(bolt.X - bolt.VX * age + Room.Sin(wave) * age, bolt.Y - bolt.VY * age + age * 1.1f, bolt.Z - bolt.VZ * age + Room.Cos(wave) * age);
                    FlameLight(pos, radius * (1 - i * .062f), bolt.Returned ? .94f : 1.18f, i == 0 ? .93f : .51f, phase + i, bolt.Returned);
                }
            }

            foreach(var f in s.Fighters)
            {
                if(f==null || !f.Alive) continue;
                // 적 공격 직전 패리·회피 예고 섬광 글로우 (세키로식 가독성)
                if (f.Id != meId && f.Windup != Strike.None && f.StrikeAt > s.Time && f.StrikeAt - s.Time <= .28f)
                {
                    float pulse = 1f - (f.StrikeAt - s.Time) / .28f;
                    float fx = f.X + Room.Sin(f.StrikeYaw) * .58f;
                    float fz = f.Z + Room.Cos(f.StrikeYaw) * .58f;
                    FlameLight(new V3(fx, f.Altitude + 1.38f, fz), .18f + .16f * pulse, 1.0f, .78f + .22f * pulse, phase, f.Windup == Strike.Dive);
                }
                // 화상(Burn) 상태 적에게 이글거리는 실시간 불꽃 표시
                if (f.BurnUntil > s.Time)
                {
                    for (int b = 0; b < 3; b++)
                    {
                        float a = s.Time * 6f + b * 2.1f;
                        var bp = new V3(f.X + Room.Sin(a) * .26f, f.Altitude + .75f + b * .32f + .10f * Room.Sin(s.Time * 11f + b), f.Z + Room.Cos(a) * .26f);
                        FlameLight(bp, .20f, 1.38f, .72f, phase + b);
                    }
                }
                // 보스(종지기 / 염제) 오라
                if (Campaign.IsBoss(f.Archetype) && (f.BossPhase > 0 || f.Archetype == (byte)Archetype.FlameSovereign))
                {
                    bool flameBoss = f.Archetype == (byte)Archetype.FlameSovereign;
                    for (int b = 0; b < 4; b++)
                    {
                        float a = s.Time * 3.5f + b * 1.57f;
                        var ap = new V3(f.X + Room.Sin(a) * .58f, f.Altitude + 1.15f + .22f * Room.Sin(s.Time * 5 + b), f.Z + Room.Cos(a) * .58f);
                        FlameLight(ap, .22f, 1.25f, .60f, phase + b, !flameBoss && b % 2 == 1);
                    }
                }
                if(f.Windup!=Strike.Flame) continue;
                float charge=Room.Clamp(1-(f.StrikeAt-s.Time)/Powers.Charge(f.CastTier),0,1);
                float handX=-.30f-.18f*charge, handZ=.36f-.22f*charge;
                var palm=new V3(f.X+handX*Room.Cos(f.StrikeYaw)+handZ*Room.Sin(f.StrikeYaw),
                    f.Altitude+1.38f+.12f*charge,f.Z-handX*Room.Sin(f.StrikeYaw)+handZ*Room.Cos(f.StrikeYaw));
                FlameLight(palm,.10f+.15f*charge,1.26f,.62f+.29f*charge,phase);
            }
            foreach (var cue in s.Events)
            {
                float age = s.Time - cue.Time;
                if (age < 0 || age > .54f)
                    continue;
                if (cue.Kind == SoundKind.BoltClash) ClashFlash(cue,age);
                else if (cue.Kind == SoundKind.FlameSlash && age < .34f)
                {
                    float t = age / .34f;
                    var start = new V3(cue.X, cue.Y, cue.Z);
                    var end = new V3(cue.EndX, cue.EndY, cue.EndZ);
                    var head = V3.Mix(start, end, t);
                    for (int k = -3; k <= 3; k++)
                    {
                        float side = k * .18f;
                        var p = new V3(head.X + Room.Cos(cue.Yaw) * side, head.Y + Math.Abs(k) * .04f, head.Z - Room.Sin(cue.Yaw) * side);
                        FlameLight(p, .26f * (1 - t * .4f), .92f, .86f * (1 - t * .6f), phase + k);
                    }
                }
                else if (cue.Kind == SoundKind.FireCast && cue.Variant == 1)
                {
                    var start = new V3(cue.X, cue.Y - .10f, cue.Z);
                    var end = new V3(cue.EndX, cue.EndY, cue.EndZ);
                    for (int i = 16; i >= 0; i--)
                    {
                        float travel = age * 2.9f - i * .029f;
                        if (travel <= .065f || travel >= 1)
                            continue;
                        float a = i * 2.4f + age * 7, spread = travel * .43f;
                        var c = V3.Mix(start, end, travel);
                        c.X += Room.Cos(cue.Yaw) * Room.Sin(a) * spread;
                        c.Z -= Room.Sin(cue.Yaw) * Room.Sin(a) * spread;
                        c.Y += travel * travel * .27f + Room.Cos(a) * spread * .44f;
                        FlameLight(c, .09f + .31f * travel, 1.27f, .82f * (1 - travel * .60f), phase + i);
                    }
                }
                else if (cue.Kind == SoundKind.FireImpact || cue.Kind == SoundKind.Airburst)
                {
                    float scale = cue.Kind == SoundKind.Airburst ? 1.78f : cue.Variant == 3 ? 1.45f : .65f;
                    for (int i = 0; i < 10; i++)
                    {
                        float angle = i * 2.4f + cue.Id;
                        float spread = scale * (.1f + age * 2.4f);
                        var c = new V3(cue.X + Room.Sin(angle) * spread, cue.Y + ((i % 4) - 1) * spread * .44f + age * .8f, cue.Z + Room.Cos(angle) * spread);
                        FlameLight(c, scale * (.14f + age * .56f), 1.32f, .85f * (1 - age / .54f), phase + i);
                    }
                }
            }
        }

        void PowerEffects(RoundState s, Fighter me)
        {
            actors.Basis(0, 0, 0, 0);
            foreach (var b in s.Flames)
            {
                float size = b.Tier == 3 ? .085f : .055f;
                var tip = new V3(b.X, b.Y, b.Z);
                float trail = Room.Clamp((Powers.Range[b.Tier]-b.Left)/Powers.BoltSpeed(b.Tier),0,.25f);
                int outline = b.Returned ? 0x3FB8C8 : 0xFB512B;
                int core = b.Returned ? 0xDEFFFA : 0xFFF2AC;
                float tail=Math.Min(.105f,trail);
                actors.Spark(new V3(b.X - b.VX * tail, b.Y - b.VY * tail, b.Z - b.VZ * tail), tip, size, outline, core);
                for (int k = 0; k < 9; k++)
                {
                    float a = k * 2.4f + s.Time * 8, back = .025f + k * .015f, wobble = .06f + .012f * k;
                    if(back+.052f>trail) continue;
                    V3 p = new V3(b.X - b.VX * back + Room.Cos(a) * wobble, b.Y - b.VY * back + Room.Sin(a) * wobble, b.Z - b.VZ * back);
                    actors.Spark(new V3(p.X - b.VX * .052f, p.Y + .08f, p.Z - b.VZ * .052f), p, size * (1 - k / 12f) * .55f, b.Returned ? 0x78DFDA : k % 2 == 0 ? 0xD33922 : 0xEF6932, core);
                }
            }

            foreach (var f in s.Fighters)
            {
                if (f == null || !f.Alive)
                    continue;
                if (f.GuardUntil > s.Time && f.EarPower >= 2)
                {
                    actors.Basis(f.X, f.Altitude + 1.37f, f.Z, f.Yaw);
                    for (int k=0;k<3;k++)
                        actors.WindArc(.59f,s.Time*8+k*Room.Tau/3,1.38f,.68f,.78f,0xBDEFE0);
                }
                if (f.WingTier > 0)
                {
                    actors.Basis(f.X, f.Altitude, f.Z, f.Yaw);
                    for (int sign = -1; sign <= 1; sign += 2)
                        for (int k = 0; k < f.WingTier + 1; k++)
                        {
                            float spread = .48f + .24f * (f.WingTier - k), flap = .12f * Room.Sin(s.Time * 10 + k);
                            actors.Ribbon(new V3(sign * .17f, 1.1f, -.1f), new V3(sign * (spread + .18f), 1.15f + flap - .08f * k, -.7f - .12f * k), new V3(sign * .26f, .89f - .11f * k, -.38f), k % 2 == 0 ? 0x9FEAD6 : 0x438F91);
                        }
                }

                if (f.Windup == Strike.Flame)
                {
                    actors.Basis(f.X, f.Altitude + 1.24f, f.Z, f.StrikeYaw);
                    float charge = Room.Clamp(1 - (f.StrikeAt - s.Time) / Powers.Charge(f.CastTier), 0, 1);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Room.Tau / 8 + s.Time * 8, radius = .13f + .31f * (1 - charge);
                        actors.Spark(new V3(Room.Sin(a) * radius, Room.Cos(a) * radius, .63f), new V3(Room.Sin(a + .3f) * radius * .55f, Room.Cos(a + .3f) * radius * .55f, .72f), .028f, 0xF2713C, 0xFFDB76);
                    }
                }
                // 적 공격 예고 십자 섬광 (패리 · 잔상 회피 타이밍 즉각 인지!)
                if (f.Id != me.Id && f.Windup != Strike.None && f.StrikeAt > s.Time && f.StrikeAt - s.Time <= .28f)
                {
                    float flash = 1f - (f.StrikeAt - s.Time) / .28f;
                    float ray = .28f + .44f * flash;
                    int outer = f.Windup == Strike.Burst || f.Windup == Strike.Flame ? 0xFF563B : 0xFFB84D;
                    int core = 0xFFFCE0;
                    actors.Basis(f.X, f.Altitude + 1.40f, f.Z, f.StrikeYaw);
                    var o = new V3(0, 0, .58f);
                    actors.Spark(o, new V3(ray, 0, .58f), .036f, outer, core);
                    actors.Spark(o, new V3(-ray, 0, .58f), .036f, outer, core);
                    actors.Spark(o, new V3(0, ray, .58f), .036f, outer, core);
                    actors.Spark(o, new V3(0, -ray, .58f), .036f, outer, core);
                }
            }

            foreach (var e in s.Events)
            {
                float age = s.Time - e.Time;
                if (age < 0 || age > .52f)
                    continue;
                actors.Basis(e.X, e.Y, e.Z, e.Yaw);
                if (e.Kind == SoundKind.Slash || e.Kind == SoundKind.Counter || e.Kind == SoundKind.Burst)
                {
                    if (age > .24f)
                        continue;
                    float t = age / .24f, length = e.Kind == SoundKind.Burst ? 2.0f : 1.34f;
                    float flip = (e.Id % 2 == 0 ? 1 : -1);
                    for (int k = 0; k < 10; k++)
                    {
                        float a = (-1.18f + t * .9f + k * .13f) * flip, b = a + .13f * flip;
                        V3 p = new V3(Room.Sin(a) * length, .28f * Room.Sin(a), Room.Cos(a) * length);
                        V3 q = new V3(Room.Sin(b) * length, .28f * Room.Sin(b), Room.Cos(b) * length);
                        if (e.Kind == SoundKind.Slash && e.Variant > 0)
                        {
                            p.Y -= .55f + k * .12f;
                            q.Y -= .67f + k * .12f;
                        }

                        actors.Ribbon(p, q, new V3(q.X * (.72f + .24f * t), q.Y - .04f, q.Z * (.72f + .24f * t)), e.Kind == SoundKind.Burst ? 0xFFBB83 : e.Kind == SoundKind.Counter ? 0xFFE3A1 : k > 6 ? 0xE6F7E6 : 0x87AFA4);
                    }
                }
                else if (e.Kind == SoundKind.FireCast && e.Variant == 1)
                {
                    float t = age / .52f;
                    float reach = Room.Len(e.EndX - e.X, e.EndZ - e.Z);
                    for (int k = 0; k < 15; k++)
                    {
                        float a = k * 2.399f, front = reach * Room.Clamp(t * 1.9f - k * .024f, 0, 1), spread = front * .21f;
                        if (front < .05f)
                            continue;
                        float y = (e.EndY - e.Y) * front / Math.Max(.01f, reach);
                        V3 tip = new V3(Room.Sin(a) * spread, y + Room.Cos(a) * spread * .64f, front);
                        if (front > .8f)
                            actors.Spark(new V3(tip.X * .95f, tip.Y - .045f, front * .88f), tip, (.025f + .011f * t) * (1 - t * .68f), 0xFA803F, 0xFFE78D);
                    }
                }
                else if (e.Kind == SoundKind.BoltClash || e.Kind == SoundKind.WindReturn || e.Kind == SoundKind.Airburst)
                {
                    float t=age/.52f;
                    bool burst=e.Kind==SoundKind.Airburst, wind=e.Kind==SoundKind.WindReturn;
                    float radius=.15f+(burst ? 2.25f : wind ? 1.06f : 1.35f)*(float)Math.Sqrt(t);
                    for(int k=0;k<4;k++)
                        actors.WindArc(radius,k*Room.Tau/4+t*1.7f,1.38f,wind ? .12f : 0,k%2==0 ? .95f : -.52f,
                            burst ? 0xFFD58C : wind || k%2==0 ? 0xB8F1E8 : 0xFFB866);
                    int sparks = wind && e.Actor==me.Id ? 0 : 14;
                    for(int k=0;k<sparks;k++)
                    {
                        float a=k*2.399f+e.Id, spread=radius*(.74f+.18f*(k%3));
                        var tip=new V3(Room.Sin(a)*spread,((k%5)*.29f-.46f)*spread-.21f*t*t,Room.Cos(a)*spread);
                        actors.Spark(V3.Mix(new V3(0,0,0),tip,.55f+.35f*t),tip,.048f*(1-.7f*t),wind ? 0x72CDBE : 0xED905E,0xFFF0C6);
                    }
                }
                else if (e.Kind == SoundKind.FireImpact || e.Kind == SoundKind.Parry || e.Kind == SoundKind.Shield || e.Kind == SoundKind.Shatter)
                {
                    bool fire = e.Kind == SoundKind.FireImpact;
                    float t = age / .52f;
                    int main = fire ? 0xFE732F : e.Kind == SoundKind.Shatter ? 0xF39A64 : 0x89DBD5;
                    for (int k = 0; k < (fire ? 18 : 12); k++)
                    {
                        float a = k * 2.4f + e.Id, h = (k % 7 - 3) * .22f;
                        float spread = (fire && e.Variant == 3 ? 2.2f : 1.05f) * (float)Math.Sqrt(t + .015f);
                        V3 tip = new V3(Room.Sin(a) * spread, h * spread - .24f * t * t, Room.Cos(a) * spread);
                        actors.Spark(V3.Mix(new V3(0, 0, 0), tip, .54f + .32f * t), tip, (.072f + .025f * (k % 3)) * (1 - .80f * t), main, fire ? 0xFFF0AB : 0xE4FFF1);
                    }
                }
                else if (e.Kind == SoundKind.Lift || e.Kind == SoundKind.Land)
                {
                    float radius = .18f + age * 2.7f;
                    actors.Basis(e.X, .045f, e.Z, 0);
                    actors.Ring(0, 0, 0, radius, radius + .075f * (1 - age / .52f), 0x87CCBE, 28);
                }
                else if (e.Kind == SoundKind.BossPulse || e.Kind == SoundKind.BellToll)
                {
                    float radius = .5f + age * 14f;
                    actors.Basis(e.X, e.Y, e.Z, 0);
                    actors.Ring(0, 0, 0, radius, radius + .26f * (1 - age / .52f), e.Kind == SoundKind.BossPulse ? 0xFF7B47 : 0xFFE08C, 36);
                }
                else if (e.Kind == SoundKind.PerfectDodge)
                {
                    float t = age / .52f;
                    actors.Basis(e.X, e.Y, e.Z, e.Yaw);
                    actors.WindArc(.45f + t * 1.45f, t * 4f, 4.2f, 0, .85f, 0x7CF5FF);
                    actors.WindArc(.32f + t * 1.10f, -t * 5f, 3.8f, 0, -.65f, 0xE6FFFF);
                }
            }
        }
    }
}
