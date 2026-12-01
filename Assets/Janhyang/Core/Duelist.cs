using System;

namespace Janhyang
{
    sealed partial class Shapes
    {
        static V3 Offset(V3 v, float x, float y, float z)
        {
            return new V3(v.X + x, v.Y + y, v.Z + z);
        }

        void Limb(V3 a, V3 b, float near, float far, int color)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
            float length = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (length < .001f)
                return;
            dx /= length;
            dy /= length;
            dz /= length;
            float nx = dy, ny = -dx, nz = 0, mag = Room.Len(nx, ny);
            if (mag < .01f)
            {
                nx = 1;
                ny = 0;
                mag = 1;
            }

            nx /= mag;
            ny /= mag;
            float bx = dy * nz - dz * ny, by = dz * nx - dx * nz, bz = dx * ny - dy * nx;
            const int sides = 7;
            for (int k = 0; k < sides; k++)
            {
                float t0 = k * Room.Tau / sides, t1 = (k + 1) * Room.Tau / sides;
                float u = Room.Cos(t0), v = Room.Sin(t0), uu = Room.Cos(t1), vv = Room.Sin(t1);
                float x = u * nx + v * bx, y = u * ny + v * by, z = u * nz + v * bz;
                float xx = uu * nx + vv * bx, yy = uu * ny + vv * by, zz = uu * nz + vv * bz;
                Quad(Place(a.X + x * near, a.Y + y * near, a.Z + z * near), Place(a.X + xx * near, a.Y + yy * near, a.Z + zz * near), Place(b.X + xx * far, b.Y + yy * far, b.Z + zz * far), Place(b.X + x * far, b.Y + y * far, b.Z + z * far), Shade(color, .78f + .19f * Room.Clamp(.45f * x + .65f * y + .25f * z, -.75f, 1)));
            }
        }

        static V3 BladePoint(V3 center, V3 side, V3 normal, float across, float raised)
        {
            return Offset(center, side.X * across + normal.X * raised, side.Y * across + normal.Y * raised, side.Z * across + normal.Z * raised);
        }

        public void Blade(V3 grip, V3 tip, float width, float depth, int sightPower = 0, BladeTheme theme = BladeTheme.Steel)
        {
            float dx = tip.X - grip.X, dy = tip.Y - grip.Y, dz = tip.Z - grip.Z, len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < .01f)
                return;
            dx /= len;
            dy /= len;
            dz /= len;
            float across = (float)Math.Sqrt(dy * dy + dz * dz);
            var side = across > .02f ? new V3(across, -dx * dy / across, -dx * dz / across) : new V3(0, 1, 0);
            var normal = new V3(dy * side.Z - dz * side.Y, dz * side.X - dx * side.Z, dx * side.Y - dy * side.X);
            if (normal.Z > 0)
                normal = new V3(-normal.X, -normal.Y, -normal.Z);
            var basePoint = V3.Mix(grip, tip, .19f);
            var butt = V3.Mix(grip, tip, -.09f);
            int hiltBase = theme == BladeTheme.Eclipse ? 0x221B2B : theme == BladeTheme.Ember ? 0x4A221E : theme == BladeTheme.Jade ? 0x1E3D3A : 0x483C3B;
            int guardOuter = theme == BladeTheme.Eclipse ? 0x9C6CE8 : theme == BladeTheme.Ember ? 0xFF9E54 : theme == BladeTheme.Jade ? 0x7FEBD6 : 0xE3BD7F;
            int guardInner = theme == BladeTheme.Eclipse ? 0x5A3A94 : theme == BladeTheme.Ember ? 0xB84A2E : theme == BladeTheme.Jade ? 0x3D8A82 : 0xA88455;
            Limb(butt, basePoint, width * .54f, width * .48f, hiltBase);
            for (int i = 0; i < 7; i++)
            {
                var a = V3.Mix(butt, basePoint, (i + .15f) / 7);
                var b = V3.Mix(butt, basePoint, (i + .54f) / 7);
                Limb(a, b, width * .555f, width * .53f, i % 3 == 0 ? guardOuter : 0x677973);
            }

            Limb(V3.Mix(grip, tip, -.12f), butt, width * .47f, width * .67f, guardOuter);
            for (int i = 0; i < 24; i++)
            {
                float a = Room.Tau * i / 24, b = Room.Tau * (i + 1) / 24;
                float ra = width * (1.44f + .14f * Room.Cos(a * 4)), rb = width * (1.44f + .14f * Room.Cos(b * 4));
                var outerA = BladePoint(basePoint, side, normal, ra * Room.Cos(a), ra * .58f * Room.Sin(a));
                var outerB = BladePoint(basePoint, side, normal, rb * Room.Cos(b), rb * .58f * Room.Sin(b));
                var innerA = BladePoint(basePoint, side, normal, ra * .73f * Room.Cos(a), ra * .40f * Room.Sin(a));
                var innerB = BladePoint(basePoint, side, normal, rb * .73f * Room.Cos(b), rb * .40f * Room.Sin(b));
                Ribbon(outerA, outerB, innerA, guardOuter);
                Ribbon(outerB, innerB, innerA, guardInner);
                if (i % 6 < 2)
                    Ribbon(basePoint, innerB, innerA, guardInner);
            }

            // 테마 4종 + 시각 차단 단계별 검날 색상 결정
            int baseEdge = theme == BladeTheme.Ember ? 0xFFD99E : theme == BladeTheme.Jade ? 0xD8FFF3 : theme == BladeTheme.Eclipse ? 0xF2B8FF : 0xF5F1D8;
            int baseBevel = theme == BladeTheme.Ember ? 0xE6643C : theme == BladeTheme.Jade ? 0x5CC9B5 : theme == BladeTheme.Eclipse ? 0x483263 : 0xB4CDD0;
            int baseBack = theme == BladeTheme.Ember ? 0x6B221D : theme == BladeTheme.Jade ? 0x245C5A : theme == BladeTheme.Eclipse ? 0x1A1324 : 0x536F7B;

            V3 lastEdge = basePoint, lastBevel = basePoint, lastRidge = basePoint, lastBack = basePoint, lastGold = basePoint;
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f, curve = t * t * .91f * width, w = width * (1 - .40f * t) * Room.Clamp((1 - t) * 5, 0, 1);
                var at = BladePoint(V3.Mix(basePoint, tip, t), side, normal, curve, 0);
                var edge = BladePoint(at, side, normal, -w, 0);
                var bevel = BladePoint(at, side, normal, -w * .69f, depth * .38f);
                var ridge = BladePoint(at, side, normal, -w * .06f, depth * (1 - t) * .92f);
                var back = BladePoint(at, side, normal, w * .52f, 0);
                var gold = BladePoint(at, side, normal, w * .073f, depth * (1 - t) * .77f);
                if (i > 0)
                {
                    int cEdge = sightPower >= 3 ? 0xFFFBE0 : sightPower == 2 ? (theme == BladeTheme.Eclipse ? 0xFF96E8 : 0xFFE89E) : sightPower == 1 ? (theme == BladeTheme.Jade ? 0xB8FFE8 : 0xFFD9B0) : baseEdge;
                    int cBevel = sightPower >= 3 ? 0xFF9F4A : sightPower == 2 ? (theme == BladeTheme.Eclipse ? 0xCC4B7A : 0xF58442) : sightPower == 1 ? (theme == BladeTheme.Ember ? 0xF06A3E : 0xD99E7A) : baseBevel;
                    int cBack = sightPower >= 2 ? (theme == BladeTheme.Eclipse ? 0x3D1838 : 0x7A3D34) : baseBack;
                    Ribbon(lastEdge, edge, bevel, cEdge);
                    Ribbon(lastEdge, bevel, lastBevel, cEdge);
                    Ribbon(lastBevel, bevel, ridge, cBevel);
                    Ribbon(lastBevel, ridge, lastRidge, cBevel);
                    int inlay = i <= 3 || sightPower >= 2 ? guardOuter : 0x8EA8AC;
                    Ribbon(lastRidge, ridge, gold, inlay);
                    Ribbon(lastRidge, gold, lastGold, inlay);
                    Ribbon(lastGold, gold, back, cBack);
                    Ribbon(lastGold, back, lastBack, cBack);
                }

                lastEdge = edge;
                lastBevel = bevel;
                lastRidge = ridge;
                lastBack = back;
                lastGold = gold;
            }
        }

        public void WristGuard(V3 hand, V3 wrist)
        {
            var arm = new V3(.28f, -.32f, .23f);
            Limb(arm, wrist, .074f, .053f, 0x34444E);
            Limb(V3.Mix(arm, wrist, .30f), V3.Mix(arm, wrist, .84f), .071f, .060f, 0x4D6767);
            foreach (float t in guardBindings)
                Limb(V3.Mix(arm, wrist, t), V3.Mix(arm, wrist, t + .036f), .074f - t * .015f, .073f - t * .015f, 0xBB9D70);
            var palm = Offset(hand, -.010f, 0, .003f);
            Limb(wrist, palm, .050f, .043f, 0x473D3C);
            Limb(Offset(wrist, -.004f, .017f, -.014f), Offset(palm, -.004f, .019f, -.015f), .044f, .035f, 0x536463);
            for (int i = 0; i < 4; i++)
            {
                var knuckle = Offset(hand, -.042f + i * .019f, .019f, .008f);
                var joint = Offset(knuckle, -.005f, .004f, .029f - (i % 3) * .003f);
                Limb(knuckle, joint, .0125f, .011f, i % 2 == 0 ? 0x9D917B : 0x82887B);
                Limb(joint, Offset(joint, -.004f, -.016f, .006f), .011f, .008f, 0x65594F);
            }
        }

        static readonly float[] guardBindings =
        {
            .30f,
            .58f,
            .81f
        };
        public void Figure(float x, float z, float yaw, int tint, int sight, int ear, float stride, bool ghost, int weapon = 0, float wind = 0, float swing = 0, bool guarding = false, float altitude = 0, float clock = 0, bool casting = false, int combo = 0, float tilt = 0, float follow = 0, float recoil = 0, float dive = 0,float clearance=-1,float bank=0,float lunge=0, byte archetype = 0, byte bossPhase = 0)
        {
            Basis(x, altitude, z, yaw);
            bool isBellBoss = archetype == (byte)Archetype.BellKeeper;
            bool isFlameBoss = archetype == (byte)Archetype.FlameSovereign;
            bool isBoss = isBellBoss || isFlameBoss;
            bool isWarden = archetype == (byte)Archetype.IronWarden;
            int cloth = ghost ? (tint != 0 ? 0xF09B6C : 0xB2C7C3) : isFlameBoss ? (bossPhase > 0 ? 0x6E1E1B : 0x4F2120) : isBellBoss ? (bossPhase > 0 ? 0x4A1E24 : 0x2A2334) : isWarden ? 0x3D4648 : 0x354F59;
            int lining = ghost ? 0x879E9B : isFlameBoss ? 0x2C1314 : isBellBoss ? 0x1A1822 : 0x243445;
            int armor = ghost ? (tint != 0 ? 0xFFB880 : 0xBED2C8) : isFlameBoss ? 0xD46B38 : isBellBoss ? 0x9C7543 : isWarden ? 0x7A837E : 0x64827F;
            int trim = ghost ? 0xE7F2DB : isFlameBoss ? 0xFFE07D : isBellBoss ? 0xFFD06B : 0xD1AB6F;
            int mask = ghost ? 0xEBF8E5 : isFlameBoss ? 0xFFF0C4 : isBellBoss ? 0xFFE5B4 : 0xECE0BF;
            int sash = ghost ? 0x87B3A7 : tint;
            float air = Room.Clamp((clearance<0 ? altitude : clearance) * 1.4f, 0, 1), breath = .012f * Room.Sin(clock * 2.4f);
            float crouch = .07f + lunge*.21f + Math.Abs(stride) * .16f + (guarding ? .12f : 0) + wind * .06f - .05f * air + .065f * follow + .10f * recoil + .12f * dive;
            float hips = .90f - crouch, shoulder = 1.45f - crouch + breath;
            float lean = .055f + lunge*.15f + wind * .035f + swing * .07f + (guarding ? .07f : 0) + .18f * follow - .17f * recoil + .19f * dive;
            for (int side = -1; side <= 1; side += 2)
            {
                float step = side * (stride + .12f * follow - .12f * recoil + .10f * dive);
                var hip = new V3(side * .145f, hips, -.01f);
                var knee = new V3(side * (.206f + air * .041f)+bank*step*.50f, .49f - crouch * .45f + .14f * air, .125f + step * .82f + side * .074f);
                var ankle = new V3(side * .228f + bank*step*1.1f, .108f + Math.Max(0, step) * .28f + air * (side == 1 ? .34f : .18f), -.03f + step * 1.55f + side * .105f);
                Limb(hip, knee, .141f, .101f, cloth);
                Limb(knee, ankle, .088f, .060f, lining);
                Limb(V3.Mix(knee, ankle, .18f), V3.Mix(knee, ankle, .68f), .101f, .081f, armor);
                Limb(V3.Mix(knee, ankle, .22f), V3.Mix(knee, ankle, .28f), .103f, .102f, trim);
                Limb(Offset(ankle, 0, -.035f, -.06f), Offset(ankle, 0, -.056f, .145f), .078f, .060f, lining);
            }

            Taper(0, hips - .13f, 0, .228f, .158f, .18f, .14f, .23f, 0, lean * .32f, cloth);
            Taper(0, hips + .1f, lean * .32f, .18f, .14f, .288f, .161f, shoulder - hips - .10f, 0, lean * .68f, cloth);
            Taper(0, shoulder - .10f, lean, .36f, .178f, .165f, .135f, .16f, 0, 0, armor);
            Taper(0, shoulder + .061f, lean, .14f, .12f, .108f, .101f, .076f, 0, 0, lining);
            Taper(0, hips + .012f, .025f, .220f, .16f, .209f, .156f, .105f, 0, 0, sash);
            Taper(0, hips + .054f, .026f, .221f, .161f, .215f, .157f, .019f, 0, 0, trim);
            for (int side = -1; side <= 1; side += 2)
            {
                float flare = .060f + Math.Abs(stride) * .58f + air * .09f;
                float flutter = .03f * Room.Sin(clock * 5.1f + side) + stride * side * .92f;
                var a = new V3(side * .06f, hips + .012f, .152f);
                var b = new V3(side * .236f, hips + .018f, -.07f);
                var c = new V3(side * (.249f + flare), hips - .39f, -.17f + flutter);
                var d = new V3(side * (.11f + flare), hips - .46f, .138f + flutter * .5f);
                Ribbon(a, b, c, cloth);
                Ribbon(a, c, d, side > 0 ? armor : cloth);
                Ribbon(d, c, V3.Mix(c, b, .075f), trim);
                Ribbon(d, V3.Mix(c, b, .075f), V3.Mix(d, a, .065f), trim);
            }

            Limb(new V3(-.226f, shoulder - .04f, lean + .09f), new V3(.113f, hips + .108f, .159f), .054f, .044f, trim);
            float head = shoulder + .13f;
            Taper(0, head, lean, .085f, .092f, .160f, .155f, .16f, 0, -.01f, lining);
            Taper(0, head + .16f, lean - .01f, .160f, .155f, .113f, .112f, .12f, 0, -.033f, lining);
            float face = lean + .148f;
            var brow = new V3(0, head + .234f, face - .013f);
            var nose = new V3(0, head + .111f, face + .047f);
            var chin = new V3(0, head + .008f, face - .023f);
            for (int side = -1; side <= 1; side += 2)
            {
                var temple = new V3(side * .139f, head + .181f, face - .046f);
                var cheek = new V3(side * .107f, head + .069f, face - .020f);
                Ribbon(brow, temple, nose, side > 0 ? mask : Shade(mask, .90f));
                Ribbon(temple, cheek, nose, mask);
                Ribbon(nose, cheek, chin, Shade(mask, .84f));
                Ribbon(new V3(side * .016f, head + .145f, face + .036f), new V3(side * .121f, head + .174f, face - .017f), new V3(side * .081f, head + .134f, face + .012f), sight > 0 ? 0xF39C68 : lining);
                for (int k = 0; k < ear; k++)
                    Limb(new V3(side * .149f, head + .086f + k * .043f, lean - .014f), new V3(side * .163f, head + .11f + k * .043f, lean + .053f), .020f, .016f, 0x9BE5D3);
            }

            for (int k = 0; k < sight; k++)
                Limb(new V3((k - 1) * .029f, head + .194f, face + .004f), new V3((k - 1) * .032f, head + .218f, face - .003f), .009f, .006f, 0xFF7954);
            // 최종 보스(무감각의 종지기) 전용 황금 뿔관 & 광륜
            if (isBellBoss && !ghost)
            {
                for (int side = -1; side <= 1; side += 2)
                    Limb(new V3(side * .10f, head + .24f, lean), new V3(side * .26f, head + .48f, lean - .06f), .035f, .012f, bossPhase > 0 ? 0xFF7B47 : 0xFFD47A);
                Ring(0, head + .34f, lean - .14f, .28f, .33f, bossPhase > 0 ? 0xFF693B : 0xE6B966, 16);
            }
            // 중간 보스(천공의 염제 · 비천화) 전용 홍염 깃털 왕관 & 상시 화염 날개
            else if (isFlameBoss && !ghost)
            {
                Limb(new V3(0, head + .25f, lean), new V3(0, head + .52f, lean - .05f), .032f, .009f, 0xFFDF78);
                for (int side = -1; side <= 1; side += 2)
                {
                    Limb(new V3(side * .09f, head + .23f, lean), new V3(side * .28f, head + .44f, lean - .08f), .028f, .010f, 0xFF7B3D);
                    int feathers = bossPhase > 0 ? 4 : 3;
                    for (int k = 0; k < feathers; k++)
                    {
                        float spread = .58f + .26f * (feathers - k), flap = .15f * Room.Sin(clock * 8.5f + k * 1.1f);
                        Ribbon(new V3(side * .18f, shoulder - .08f, lean - .10f),
                               new V3(side * (spread + .22f), shoulder + .06f + flap - .10f * k, lean - .68f - .12f * k),
                               new V3(side * .24f, shoulder - .30f - .10f * k, lean - .36f),
                               k % 2 == 0 ? (bossPhase > 0 ? 0xFFE685 : 0xFF8C42) : 0xE6452E);
                    }
                }
            }
            else if (isWarden && !ghost)
            {
                // 철갑 파수꾼 전용 중갑 견갑
                for (int side = -1; side <= 1; side += 2)
                    Box(side * .36f, shoulder - .04f, lean, .22f, .24f, .28f, 0x88938A);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float wave = .055f * Room.Sin(clock * 4.1f + side) + stride * .43f;
                var near = new V3(side * .067f, shoulder + .074f, lean - .106f);
                var mid = new V3(side * (.23f + .5f * Math.Abs(stride)), shoulder - .002f + wave, -.30f - air * .10f);
                var end = new V3(side * .35f + wave, shoulder - .16f + wave, -.52f - air * .25f);
                Ribbon(near, Offset(near, .043f, -.045f, 0), mid, sash);
                Ribbon(Offset(near, .043f, -.045f, 0), Offset(mid, .041f, -.06f, 0), mid, sash);
                Ribbon(mid, Offset(mid, .041f, -.06f, 0), end, sash);
            }

            float reverse = combo == 2 ? -1 : 1;
            var right = new V3(.29f + .19f * wind * reverse - .44f * swing * reverse, shoulder - .29f + .36f * wind + .08f * swing, .32f + .35f * swing - .19f * wind);
            var left = new V3(-.27f, shoulder - .30f, .28f);
            if(!guarding && !casting && wind==0 && swing==0) {left.Z+=stride*.62f;right.Z-=stride*.43f;}
            if (weapon > 0)
            {
                right = new V3(.18f, shoulder - .13f, .40f);
                left = new V3(-.08f, shoulder - .16f, .48f);
            }

            if (guarding)
            {
                right = new V3(.15f, shoulder - .14f, .46f);
                left = new V3(-.13f, shoulder - .07f, .36f);
            }

            if (casting)
            {
                left = new V3(-.30f - wind * .18f, shoulder - .09f + .22f * wind, .36f - .22f * wind);
                right = Offset(right, .08f, -.13f, -.10f);
            }

            if (follow > 0)
            {
                left = V3.Mix(left, new V3(-.18f, shoulder + .045f + tilt * .24f, .82f), follow);
                right = Offset(right, .14f * follow, -.12f * follow, -.25f * follow);
            }

            right = Offset(right, -.12f * recoil, .15f * recoil + .20f * dive, -.14f * recoil);
            left = Offset(left, -.19f * dive, .19f * recoil - .21f * dive, -.12f * recoil);
            for (int side = -1; side <= 1; side += 2)
            {
                var hand = side == 1 ? right : left;
                var socket = new V3(side * .28f, shoulder - .03f, lean);
                var elbow = Offset(V3.Mix(socket, hand, .51f), side * .105f, -.105f, -.056f);
                Limb(socket, elbow, .116f, .081f, cloth);
                Limb(elbow, hand, .080f, .052f, lining);
                Limb(V3.Mix(socket, elbow, .08f), V3.Mix(socket, elbow, .49f), .138f, .116f, armor);
                Limb(V3.Mix(elbow, hand, .20f), V3.Mix(elbow, hand, .67f), .088f, .070f, trim);
                Limb(hand, Offset(hand, 0, -.010f, .074f), .056f, .049f, mask);
            }

            if (ghost)
                return;
            if (weapon > 0)
            {
                var end = Offset(right, -.018f, .092f + tilt * .23f, .39f);
                Limb(Offset(right, 0, .074f, .018f), end, .067f, .046f, lining);
                Limb(V3.Mix(right, end, .62f), V3.Mix(right, end, .70f), .063f, .057f, trim);
            }
            else
                Blade(right, new V3(guarding ? -.50f : right.X + .24f + .59f * wind * reverse - .62f * swing * reverse, right.Y + (guarding ? .52f : .47f + .25f * wind - .20f * swing), right.Z + .63f - .63f * wind), isBoss ? .068f : .055f, .017f, sight, isFlameBoss ? BladeTheme.Ember : isBellBoss ? BladeTheme.Eclipse : BladeTheme.Steel);
        }
    }
}
