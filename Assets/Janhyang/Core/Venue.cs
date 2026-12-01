using System;
using System.Collections.Generic;

namespace Janhyang
{
    public enum Rule : byte
    {
        Control,
        Courier,
        Duel,
        Survival,
        Gauntlet,
        Endless
    }

    public struct Cover
    {
        public float X, Z, W, D, H;
        public Cover(float x, float z, float halfWidth, float halfDepth, float height)
        {
            X = x;
            Z = z;
            W = halfWidth;
            D = halfDepth;
            H = height;
        }
    }

    public sealed class Venue
    {
        public const int BellCourt=3, Harbor=4;
        public static float RadiusOf(int site) { return site==Harbor ? Field.Radius : Room.Radius; }
        public readonly string Name, Description;
        public readonly int Accent, Floor, Wall;
        public readonly Cover[] Cover;
        readonly Point2[] corners;
        readonly float[, ] paths;
        public static readonly Venue[] All =
        {
            new Venue("제1 음향 시험실", "여섯 기둥 사이로 열린 금속 원판", 0xE78757, 0xC9C8B4, 0xDADDD0, Lab()),
            new Venue("흡음 회랑", "엇갈린 흡음벽과 좁은 코너", 0x7CCBC1, 0x778D88, 0xA9B6A9, new Cover[] { new Cover(-3.25f, 2.85f, 2.20f, .37f, 2.65f), new Cover(3.25f, -2.85f, 2.20f, .37f, 2.65f), new Cover(-5.85f, -2.0f, .40f, 1.76f, 3.25f), new Cover(5.85f, 2.0f, .40f, 1.76f, 3.25f), new Cover(1.65f, 5.55f, .40f, 1.23f, 2.45f), new Cover(-1.65f, -5.55f, .40f, 1.23f, 2.45f) }),
            new Venue("침수 저장고", "수로를 가로지르는 철교와 펌프 네 기", 0xE5AF61, 0x456362, 0x84948B, new Cover[] { new Cover(-3.65f, -3.75f, 1.13f, 1.06f, 3.08f), new Cover(-3.65f, 3.75f, 1.13f, 1.06f, 3.08f), new Cover(3.65f, -3.75f, 1.13f, 1.06f, 3.08f), new Cover(3.65f, 3.75f, 1.13f, 1.06f, 3.08f), new Cover(-7.10f, 0, .40f, 1.27f, 2.35f), new Cover(7.10f, 0, .40f, 1.27f, 2.35f) }),
            new Venue("낙조의 종루", "낮은 석단을 넘어 종과 누각 사이에서 싸우는 절벽 결투장", 0xE7A55F, 0x586577, 0x33465A, new Cover[] { new Cover(-3.55f,-2.85f,1.18f,.58f,1.16f), new Cover(3.55f,2.85f,1.18f,.58f,1.16f), new Cover(-3.7f,3.45f,.57f,.70f,2.7f), new Cover(3.7f,-3.45f,.57f,.70f,2.7f), new Cover(-7.15f,.3f,.61f,1.07f,1.70f), new Cover(7.15f,-.3f,.61f,1.07f,1.70f) }),
            new Venue("해무 조선소", "부두와 창고 옥상, 방파제가 이어지는 해안 섬", 0xE3AA65, 0x849B90, 0x54767B, Field.Covers())
        };
        static Cover[] Lab()
        {
            var boxes = new Cover[6];
            for (int i = 0; i < 6; i++)
            {
                Point2 p = Room.Pillars[i];
                boxes[i] = new Cover(p.X, p.Z, Room.PillarWidth, Room.PillarWidth, 4.04f);
            }

            return boxes;
        }

        Venue(string name, string description, int accent, int floor, int wall, Cover[] boxes)
        {
            Name = name;
            Description = description;
            Accent = accent;
            Floor = floor;
            Wall = wall;
            Cover = boxes;
            var points = new List<Point2>();
            foreach (var b in boxes)
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        points.Add(new Point2(b.X + i * (b.W + .53f), b.Z + j * (b.D + .53f)));
            corners = points.ToArray();
            int n = corners.Length;
            paths = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    paths[i, j] = Clear(corners[i], corners[j]) ? Distance(corners[i], corners[j]) : 10000;
            for (int k = 0; k < n; k++)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                        paths[i, j] = Math.Min(paths[i, j], paths[i, k] + paths[k, j]);
        }

        static float Distance(Point2 a, Point2 b)
        {
            return Room.Len(b.X - a.X, b.Z - a.Z);
        }

        bool Clear(Point2 a, Point2 b)
        {
            foreach (var c in Cover)
            {
                float lo = 0, hi = 1;
                if (Room.Slab(a.X, b.X - a.X, c.X - c.W - .33f, c.X + c.W + .33f, ref lo, ref hi) && Room.Slab(a.Z, b.Z - a.Z, c.Z - c.D - .33f, c.Z + c.D + .33f, ref lo, ref hi))
                    return false;
            }

            return true;
        }

        public Point2 Route(Point2 from, Point2 goal)
        {
            if (Clear(from, goal))
                return goal;
            int n = corners.Length;
            Point2 next = goal;
            float best = 10000;
            for (int j = 0; j < n; j++)
            {
                if (!Clear(corners[j], goal))
                    continue;
                float tail = Distance(corners[j], goal);
                for (int i = 0; i < n; i++)
                {
                    float leg = Distance(from, corners[i]);
                    if (leg < .28f)
                        continue;
                    float cost = leg + paths[i, j] + tail;
                    if (cost + .01f < best && Clear(from, corners[i]))
                    {
                        next = corners[i];
                        best = cost;
                    }
                }
            }

            return next;
        }

        public static Point2 Gate(int index)
        {
            float a = index * Room.Tau / 3;
            return new Point2(Room.Sin(a) * 8.65f, Room.Cos(a) * 8.65f);
        }

        public static bool Metal(int site, float x, float z)
        {
            return Room.Len(x, z) <= Room.Plate || (site == 2 && (Math.Abs(x) < 1.50f || Math.Abs(z) < 1.50f));
        }

        public static SoundKind Footstep(int site, float x, float z)
        {
            return Metal(site, x, z) ? SoundKind.Metal : site == 2 ? SoundKind.WetStep : SoundKind.Step;
        }
    }
}
