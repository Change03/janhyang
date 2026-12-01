using System;
using System.Collections.Generic;

namespace Janhyang
{
    public enum Supply : byte
    {
        None,
        Rifle,
        Scatter,
        Medicine,
        Wave,
        Anchor
    }

    public static class Field
    {
        public const float Radius = 62.5f, SpawnDistance = 52, Duration = 150, Reach = 1.75f;
        public const int Health = 200, Heal = 65, Count = 30;
        public const float MendTime = 1.2f;
        public static readonly string[] Names =
        {
            "빈 슬롯",
            "정밀총",
            "산탄포",
            "구급함",
            "충격파",
            "회귀 표식"
        };
        public static readonly int[] Colors =
        {
            0xBAC5BE,
            0xF8C877,
            0xF4A66E,
            0x8CE2AE,
            0x8ADAE5,
            0xD1AAED
        };
        public static Point2 Point(int sector, float radius, float side)
        {
            float angle = sector * Room.Tau / 6;
            return new Point2(Room.Sin(angle) * radius + Room.Cos(angle) * side, Room.Cos(angle) * radius - Room.Sin(angle) * side);
        }

        public static Cover[] Covers()
        {
            var boxes = new List<Cover>();
            for (int n = 0; n < 6; n++)
            {
                Point2 warehouse = Point(n, 36.4f, 0), pier = Point(n, 23.4f, -6.5f), barricade = Point(n, 41.6f, -13);
                boxes.Add(new Cover(warehouse.X, warehouse.Z, n % 3 == 0 ? 4.3f : 2.9f, n % 3 == 0 ? 2.4f : 3.0f, 4.45f));
                boxes.Add(new Cover(pier.X, pier.Z, 2.4f, 2.2f, 2.90f));
                boxes.Add(new Cover(pier.X + 3.35f, pier.Z, 1.0f, 1.75f, 1.90f));
                boxes.Add(new Cover(pier.X + 5.15f, pier.Z, .86f, 1.34f, .93f));
                boxes.Add(new Cover(barricade.X, barricade.Z, 1.98f, .79f, 1.08f));
                Point2 inner = Point(n, 12.2f, 3.1f);
                boxes.Add(new Cover(inner.X, inner.Z, n % 3 == 0 ? 2.7f : 1.22f, n % 3 == 0 ? 1.20f : 2.5f, 2.05f));
            }

            for (int n=0;n<6;n++)
            {
                Point2 wall=Point(n,32,-15), low=Point(n,43,21);
                boxes.Add(new Cover(wall.X,wall.Z,n%3==0 ? 4.1f : 1.45f,n%3==0 ? 1.35f : 3.6f,2.55f));
                boxes.Add(new Cover(low.X,low.Z,2.25f,.87f,1.12f));
            }

            return boxes.ToArray();
        }

        public static Point2 Location(int id)
        {
            int sector = id / 5;
            switch (id % 5)
            {
                case 0:
                    return Point(sector, 46.5f, 2.3f);
                case 1:
                    return Point(sector, 40.3f, -7.7f);
                case 2:
                    return Point(sector, 29.9f, 10.1f);
                case 3:
                    return Point(sector, 44.2f, 13.0f);
                default:
                    return Point(sector, 23.4f, -6.5f);
            }
        }

        public static Supply Type(int id, RoundState s)
        {
            bool swap = ((id / 5 + s.Match + s.Round) & 1) != 0;
            switch (id % 5)
            {
                case 0:
                    return swap ? Supply.Scatter : Supply.Rifle;
                case 1:
                    return swap ? Supply.Rifle : Supply.Scatter;
                case 2:
                    return Supply.Medicine;
                case 3:
                    return swap ? Supply.Anchor : Supply.Wave;
                default:
                    return swap ? Supply.Wave : Supply.Anchor;
            }
        }

        public static bool Has(RoundState s, int id)
        {
            return (s.Taken & (1u << id)) == 0;
        }

        public static bool Wants(Fighter p, Supply kind)
        {
            if (kind == Supply.Medicine)
                return p.Kits == 0;
            if (kind == Supply.Rifle || kind == Supply.Scatter)
                return (p.Weapons & (1 << (int)kind)) == 0;
            return p.AnchorUntil == 0 && (p.Tool != kind || p.Charges < 2);
        }

        public static int Nearby(RoundState s, Fighter p)
        {
            int pick = -1;
            float best = Reach;
            for (int i = 0; i < Count; i++)
            {
                if (!Has(s, i) || !Wants(p, Type(i, s)))
                    continue;
                Point2 q = Location(i);
                float dx = q.X - p.X, dz = q.Z - p.Z, flat = Room.Len(dx, dz);
                if (flat > best || flat > Reach)
                    continue;
                float y = Room.Support(q.X, q.Z, 0, s.Site), height = y - p.Altitude;
                float d = Room.Len(flat, height);
                if (d >= best || Math.Abs(height) > 1.1f || !Clear(p.X, p.Altitude + .83f, p.Z, q.X, y + .65f, q.Z, s.Site))
                    continue;
                pick = i;
                best = d;
            }

            return pick;
        }

        public static bool Clear(float x, float y, float z, float tx, float ty, float tz, int site)
        {
            float dx = tx - x, dy = ty - y, dz = tz - z, d = Room.Len(Room.Len(dx, dz), dy);
            return d < .035f || Powers.Obstacle(x, y, z, dx / d, dy / d, dz / d, d, site) >= d - .035f;
        }

        public static int TimeoutWinner(RoundState s)
        {
            int top = 0, winner = -1;
            foreach (var f in s.Fighters)
            {
                if (f == null || !f.Alive)
                    continue;
                if (f.Hp > top)
                {
                    top = f.Hp;
                    winner = f.Id;
                }
                else if (f.Hp == top)
                    winner = -1;
            }

            return winner;
        }

        public static string Hint(Supply kind)
        {
            switch (kind)
            {
                case Supply.Rifle:
                    return "2 장착  ·  긴 시야선";
                case Supply.Scatter:
                    return "3 장착  ·  근거리 산탄";
                case Supply.Medicine:
                    return "H  사용 · 최대 65 회복";
                case Supply.Wave:
                    return "B  주변 상대 밀치기";
                default:
                    return "B  위치 저장  ·  다시 B 복귀";
            }
        }
    }

    public partial class Arena
    {
        readonly int[] fieldClaims = new int[3];
        readonly bool[] fieldWaves = new bool[3];
        Point2 FieldRoute(Fighter p, BotMemory memory, bool known, Point2 pursuit, out bool forage)
        {
            if (State.Time >= memory.ForageAt || memory.SupplyId >= 0 && !Field.Has(State, memory.SupplyId))
            {
                memory.ForageAt = State.Time + .54f;
                int bestId = -1;
                float best = 0;
                for (int i = 0; i < Field.Count; i++)
                {
                    Supply kind = Field.Type(i, State);
                    if (!Field.Has(State, i) || !Field.Wants(p, kind))
                        continue;
                    var point = Field.Location(i);
                    float height = Room.Support(point.X, point.Z, 0, State.Site);
                    bool rooftop = height > p.Altitude + 1.1f;
                    if (rooftop && (i % 5 != 4 || (p.Id + State.Match + i / 5) % 3 == 0))
                        continue;
                    float distance = Room.Len(point.X - p.X, point.Z - p.Z);
                    bool gun = kind == Supply.Rifle || kind == Supply.Scatter;
                    float value = kind == Supply.Medicine ? p.Hp < 110 ? 74 : p.Hp < 165 ? 48 : p.Weapons == 1 ? 12 : 34 : gun ? p.Weapons == 1 ? 80 : 15 : p.Charges == 0 && p.AnchorUntil <= 0 ? 48 : 1;
                    if (known && !(kind == Supply.Medicine && p.Hp <= 100) && !(p.Weapons == 1 && gun && distance < 10))
                        continue;
                    if (rooftop)
                        value *= p.Weapons > 1 && p.Charges == 0 ? 1.55f : .68f;
                    float priority = value / (6 + distance);
                    if (priority > best && priority > .74f)
                    {
                        bestId = i;
                        best = priority;
                    }
                }

                if (bestId != memory.SupplyId)
                    memory.Climbing = false;
                memory.SupplyId = bestId;
            }

            forage = memory.SupplyId >= 0;
            if (forage)
            {
                var depot = Field.Location(memory.SupplyId);
                if (memory.SupplyId % 5 == 4 && p.Altitude < 2.89f)
                {
                    var entrance = new Point2(depot.X + 6.65f, depot.Z);
                    if (Room.Len(p.X - entrance.X, p.Z - entrance.Z) < .75f || Room.Support(p.X, p.Z, .31f, State.Site) > .8f && Room.Len(p.X - depot.X, p.Z - depot.Z) < 6.1f)
                        memory.Climbing = true;
                    if (!memory.Climbing)
                        return entrance;
                    float level = Room.Support(p.X, p.Z, .31f, State.Site);
                    return new Point2(depot.X + (level < .8f ? 5.10f : level < 1.8f ? 3.20f : 1.24f), depot.Z);
                }

                return depot;
            }

            if (known)
                return pursuit;
            if (memory.Patrol == 0 || Room.Len(p.X - memory.Search.X, p.Z - memory.Search.Z) < 2)
            {
                int leg = memory.Patrol++;
                int sector = (p.Id * 2 + State.Match + (p.Id % 2 == 0 ? leg : 6 - leg % 6) + leg / 6) % 6;
                memory.Search = Field.Point(sector, leg % 3 == 2 ? 39 : 17, leg % 2 == 0 ? 2 : -1);
            }

            return memory.Search;
        }

        void FieldActions()
        {
            for (int i = 0; i < 3; i++)
            {
                var p = State.Fighters[i];
                fieldClaims[i] = -1;
                fieldWaves[i] = false;
                if (p == null || !p.Alive)
                    continue;
                var c = commands[i];
                if (p.AnchorUntil > 0 && State.Time >= p.AnchorUntil)
                    p.AnchorUntil = 0;
                if (c.Tool != p.SeenTool)
                {
                    fieldWaves[i] = p.Tool == Supply.Wave && p.Charges > 0 && p.AnchorUntil == 0;
                    if (!fieldWaves[i])
                        UseFieldTool(p);
                }

                bool busy = c.Fire || c.Trigger != lastTrigger[i] || c.Cast != lastCast[i] || c.Tool != p.SeenTool || c.Block || p.Windup != Strike.None || p.DashUntil > State.Time || p.WingTier > 0 || p.BrokenUntil > State.Time;
                if (busy)
                    p.MendUntil = 0;
                else if (c.Mend != p.SeenMend && p.MendUntil <= 0 && p.Kits > 0 && p.Hp < Field.Health)
                    p.MendUntil = State.Time + Field.MendTime;
                p.SeenMend = c.Mend;
                if (c.Collect != p.SeenCollect)
                    fieldClaims[i] = Field.Nearby(State, p);
                p.SeenCollect = c.Collect;
                p.SeenTool = c.Tool;
            }

            for (int i = 0; i < 3; i++)
                if (fieldWaves[i])
                    UseFieldTool(State.Fighters[i]);
            for (int i = 0; i < 3; i++)
            {
                int node = fieldClaims[i];
                if (node < 0 || !Field.Has(State, node))
                    continue;
                var p = State.Fighters[i];
                var q = Field.Location(node);
                float d = Room.Len(p.X - q.X, p.Z - q.Z);
                bool first = true;
                for (int j = 0; j < 3; j++)
                    if (j != i && fieldClaims[j] == node)
                    {
                        Fighter other = State.Fighters[j];
                        if (Room.Len(other.X - q.X, other.Z - q.Z) <= d + .001f)
                            first = false;
                    }

                if (!first)
                    continue;
                State.Taken |= 1u << node;
                Supply kind = Field.Type(node, State);
                p.LastFind = kind;
                p.FoundAt = State.Time;
                p.Finds++;
                if (kind == Supply.Medicine)
                {
                    p.Kits = 1;
                }
                else if (kind == Supply.Rifle || kind == Supply.Scatter)
                    p.Weapons |= 1 << (int)kind;
                else
                {
                    p.Charges = p.Tool == kind ? Math.Min(2, p.Charges + 1) : 1;
                    p.Tool = kind;
                }

                Emit(p, SoundKind.Pickup, q.X, q.Z, p.Altitude + .56f).Variant = (int)kind;
            }
        }

        void FinishFieldMends()
        {
            foreach (var p in State.Fighters)
            {
                if (p == null || p.MendUntil <= 0)
                    continue;
                if (!p.Alive || p.LastHit >= p.MendUntil - Field.MendTime || p.Windup != Strike.None)
                {
                    p.MendUntil = 0;
                    continue;
                }

                if (State.Time < p.MendUntil)
                    continue;
                int amount = Math.Min(Field.Heal, Field.Health - p.Hp);
                p.Healed += amount;
                p.Hp += amount;
                p.Kits = 0;
                p.MendUntil = 0;
                Emit(p, SoundKind.Pickup, p.X, p.Z, p.Altitude + .8f).Variant = (int)Supply.Medicine;
            }
        }

        void UseFieldTool(Fighter p)
        {
            if (p.BrokenUntil > State.Time || p.Windup != Strike.None)
                return;
            if (p.AnchorUntil > State.Time)
            {
                if (!Room.CanStand(p.AnchorX, p.AnchorZ, .31f, State.Site, p.AnchorY))
                    return;
                var e = Emit(p, SoundKind.Recall, p.X, p.Z, p.Altitude + .7f);
                e.EndX = p.AnchorX;
                e.EndZ = p.AnchorZ;
                e.EndY = p.AnchorY + .7f;
                p.X = p.AnchorX;
                p.Z = p.AnchorZ;
                p.Altitude = p.AnchorY;
                p.WingTier = 0;
                p.AirCutUntil = p.DashUntil = p.AnchorUntil = 0;
                p.VelX = p.VelZ = p.PushX = p.PushZ = p.Vertical = 0;
                p.LastGround = -10;
                p.NextAttack = Math.Max(p.NextAttack, State.Time + .22f);
                return;
            }

            if (p.Charges < 1)
                return;
            if (p.Tool == Supply.Anchor)
            {
                p.AnchorX = p.X;
                p.AnchorZ = p.Z;
                p.AnchorY = p.Altitude;
                p.AnchorUntil = State.Time + 6;
                Emit(p, SoundKind.Anchor, p.X, p.Z, p.Altitude + .1f);
            }
            else if (p.Tool == Supply.Wave)
            {
                Emit(p, SoundKind.Shockwave, p.X, p.Z, p.Altitude + .70f);
                foreach (var q in State.Fighters)
                {
                    if (q == null || !q.Alive || q == p || Room.Len(Room.Len(q.X - p.X, q.Z - p.Z), q.Altitude - p.Altitude) > 5.6f || !Field.Clear(p.X, p.Altitude + .85f, p.Z, q.X, q.Altitude + .85f, q.Z, State.Site))
                        continue;
                    int damage = GuardDamage(q, p.X, p.Z, 27, true);
                    hits[p.Id, q.Id] += damage;
                    QueuePush(p, q, damage == 27 ? 19 : 3.2f, damage == 27);
                }

                p.NextAttack = Math.Max(p.NextAttack, State.Time + .28f);
            }
            else
                return;
            p.Charges--;
            p.ToolUses++;
        }

        void ScatterShot(Fighter p)
        {
            var blast = Emit(p, SoundKind.Scatter, p.X, p.Z, p.Altitude + 1.55f, p.StrikeYaw);
            float eye = blast.Y;
            for (int i = -2; i <= 2; i++)
            {
                float a = p.StrikeYaw + i * .050f, dx = Room.Sin(a), dz = Room.Cos(a);
                float slope = (float)Math.Tan(p.StrikePitch) + (Math.Abs(i) == 1 ? .028f : 0);
                float reach = Powers.Obstacle(p.X, eye, p.Z, dx, slope, dz, 12.5f, State.Site);
                Fighter hit = null;
                foreach (var q in State.Fighters)
                {
                    if (q == null || q == p || !q.Alive)
                        continue;
                    float x = q.X - p.X, z = q.Z - p.Z, along = x * dx + z * dz, y = eye + slope * along;
                    if (along <= 0 || along >= reach || Math.Abs(x * dz - z * dx) > .43f || y < q.Altitude + .03f || y > q.Altitude + 1.91f)
                        continue;
                    reach = along;
                    hit = q;
                }

                if (hit != null)
                    hits[p.Id, hit.Id] += GuardDamage(hit, p.X, p.Z, 10 + p.SightPower, false);
                if (i == 0)
                {
                    blast.EndX = p.X + dx * reach;
                    blast.EndZ = p.Z + dz * reach;
                    blast.EndY = eye + slope * reach;
                }
            }
        }
    }
}
