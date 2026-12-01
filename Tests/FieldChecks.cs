using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Janhyang.Desktop;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static Arena FieldMatch(int count, int seed, bool bots)
        {
            var a = new Arena(seed);
            a.Configure(Venue.Harbor, Rule.Survival, 2);
            for (int i = 0; i < count; i++)
                a.Add(i, bots);
            a.Start();
            while (a.State.Phase == Phase.Ready)
                Step(a, 1);
            return a;
        }

        static void AtParcel(Fighter p, int i)
        {
            Point2 q = Field.Location(i);
            p.X = q.X;
            p.Z = q.Z;
            p.Altitude = Room.Support(q.X, q.Z, .31f, Venue.Harbor);
            p.Vertical = p.VelX = p.VelZ = p.PushX = p.PushZ = 0;
        }

        static RoundState Rebuild(RoundState s)
        {
            using (var r = new BinaryReader(new MemoryStream(Wire.SnapshotOf(s))))
            {
                Check(r.ReadByte() == Wire.Snapshot, "snapshot envelope");
                var result = Wire.ReadState(r);
                Check(r.BaseStream.Position == r.BaseStream.Length, "all field data received");
                return result;
            }
        }

        static void FieldChecks(string capture)
        {
            var a = FieldMatch(3, 41, false);
            var s = a.State;
            var p = s.Fighters[0];
            var q = s.Fighters[1];
            Check(p.Hp == 200 && p.Weapons == 1 && p.Charges == 0 && s.TargetScore == 1, "field starts with blade and 200 health");
            Check(s.Fighters.All(f => Room.CanStand(f.X, f.Z, .32f, s.Site)) && Room.Len(p.X - q.X, p.Z - q.Z) > 90 && !Field.Clear(p.X, 1.55f, p.Z, q.X, 1.55f, q.Z, s.Site), "sheltered field spawns more than 90 metres apart");
            var two = FieldMatch(2, 31, false);
            Check(Room.Len(two.State.Fighters[0].X - two.State.Fighters[1].X, two.State.Fighters[0].Z - two.State.Fighters[1].Z) > 103.9f, "two player spawn separation");
            for (int i = 0; i < Field.Count; i++)
            {
                AtParcel(p, i);
                p.Hp = 125;
                Check(Field.Nearby(s, p) == i, "provision accessible on its own floor " + i);
            }

            p.X = p.Z = p.Altitude = 0;
            Step(a, 320);
            Check(s.Phase == Phase.Playing && s.Controller < 0 && s.Control == 0, "staying in the center never scores in survival");
            var c = new Command
            {
                Weapon = 2
            };
            a.Set(0, c);
            Step(a, 1);
            Check(p.Weapon == 0, "locked field weapon cannot be equipped");
            int rifle = Enumerable.Range(0, 5).First(i => Field.Type(i, s) == Supply.Rifle);
            AtParcel(p, rifle);
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            Check(p.Weapons == 3 && !Field.Has(s, rifle) && p.Finds == 1, "take field weapon once");
            c.Weapon = 1;
            a.Set(0, c);
            Step(a, 1);
            Check(p.Weapon == 1, "equip newly recovered rifle");
            AtParcel(p, 2);
            p.Hp = 122;
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            Check(p.Kits == 1 && p.Hp == 122, "medicine is stored until used");
            c.Mend++;
            a.Set(0, c);
            Step(a, 34);
            Check(p.Hp == 122 && Rebuild(s).Fighters[0].MendUntil > s.Time, "bandaging takes time and replicates");
            p.LastHit = s.Time;
            Step(a, 1);
            Check(p.MendUntil == 0 && p.Kits == 1 && p.Hp == 122, "taking damage interrupts without consuming the kit");
            c.Mend++;
            a.Set(0, c);
            Step(a, 76);
            Check(p.Hp == 187 && p.Kits == 0 && p.Healed == 65 && p.Finds == 2, "using medicine restores actual health");
            AtParcel(p, 7);
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            c.Mend++;
            a.Set(0, c);
            Step(a, 76);
            Check(p.Hp == 200 && p.Healed == 78, "medicine respects maximum health");
            AtParcel(p, 12);
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            Check(!Field.Has(s, 12) && p.Kits == 1 && p.Finds == 4, "healthy survivors can carry a kit for later");
            AtParcel(p, 17);
            c.Collect++;
            c.Mend++;
            a.Set(0, c);
            Step(a, 2);
            Check(Field.Has(s, 17) && p.Kits == 1 && p.MendUntil == 0, "one-kit limit and full-health use preserve inventory");
            int wave = Enumerable.Range(0, 5).First(i => Field.Type(i, s) == Supply.Wave);
            AtParcel(p, wave);
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            Check(p.Charges == 1 && p.Tool == Supply.Wave, "wave looted");
            p.X = p.Z = p.Altitude = 0;
            q.X = 0;
            q.Z = 2.3f;
            q.Altitude = 0;
            c.Tool++;
            a.Set(0, c);
            Step(a, 18);
            Check(q.Hp == 173 && q.Z > 3.8f && p.Charges == 0 && p.ToolUses == 1, "radial field skill damages and creates escape distance");
            int anchor = Enumerable.Range(0, 5).First(i => Field.Type(i, s) == Supply.Anchor);
            AtParcel(p, anchor);
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            c.Tool++;
            a.Set(0, c);
            Step(a, 1);
            float x = p.X, z = p.Z, y = p.Altitude, expires = p.AnchorUntil;
            var remote = Rebuild(s);
            Check(remote.Taken == s.Taken && remote.Fighters[0].AnchorUntil == expires && remote.Fighters[0].Weapons == p.Weapons, "field inventory and active anchor replicated");
            p.X = 0;
            p.Z = -4;
            p.Altitude = 0;
            p.Hp = 101;
            c.Tool++;
            a.Set(0, c);
            Step(a, 1);
            Check(Room.Len(p.X - x, p.Z - z) < .03f && Math.Abs(p.Altitude - y) < .03f && p.Hp == 101 && p.AnchorUntil == 0 && p.Charges == 0, "recall restores position on the rooftop without healing or duplicating charges");
            p.X = 0;
            p.Z = -4;
            p.Altitude = 0;
            c.Tool++;
            a.Set(0, c);
            Step(a, 1);
            Check(p.Z < -3.9f, "spent anchor cannot recall twice");
            int scatter = Enumerable.Range(0, 5).First(i => Field.Type(i, s) == Supply.Scatter);
            AtParcel(p, scatter);
            c.Collect++;
            a.Set(0, c);
            Step(a, 1);
            while (a.State.Time < p.NextAttack)
                Step(a, 1);
            p.X = q.X = 0;
            p.Z = 0;
            q.Z = 2.2f;
            p.Altitude = q.Altitude = 0;
            q.PushX = q.PushZ = q.VelX = q.VelZ = 0;
            c.Weapon = 2;
            c.Yaw = 0;
            c.Trigger++;
            a.Set(0, c);
            Step(a, 29);
            Check(p.Weapon == 2 && q.Hp == 123 && s.Events.Any(v => v.Kind == SoundKind.Scatter), "scatter groups five pellets at close range");
            s.Until = s.Time + .01f;
            q.Hp = p.Hp = s.Fighters[2].Hp = 120;
            Step(a, 1);
            Check(s.Phase == Phase.MatchOver && s.Winner == -1 && Rebuild(s).Winner == -1, "draw at equal remaining HP");
            Check(a.Start() && s.Taken == 0 && p.Hp == 200 && p.Finds == 0 && p.Weapons == 1 && p.Charges == 0 && p.AnchorUntil == 0, "replay refreshes the whole field");
            Step(two, 1);
            two.State.Fighters[1].Hp = 99;
            two.State.Until = two.State.Time + .01f;
            Step(two, 1);
            Check(two.State.Winner == 0 && !two.State.ByGoal, "highest health resolves a time limit");
            var contested = FieldMatch(2, 19, false);
            var f0 = contested.State.Fighters[0];
            var f1 = contested.State.Fighters[1];
            AtParcel(f0, rifle);
            AtParcel(f1, rifle);
            f0.X -= .48f;
            f1.X += .48f;
            contested.Set(0, new Command { Collect = 1 });
            contested.Set(1, new Command { Collect = 1 });
            Step(contested, 1);
            Check(Field.Has(contested.State, rifle), "equal simultaneous claims do not allocate by seat order");
            f0.X -= .41f;
            contested.Set(0, new Command { Collect = 2 });
            contested.Set(1, new Command { Collect = 2 });
            Step(contested, 1);
            Check(!Field.Has(contested.State, rifle) && f1.Finds == 1 && f0.Finds == 0, "closer claimant wins exactly one item");
            f0.Hp = 0;
            Step(contested, 1);
            Check(contested.State.Phase == Phase.MatchOver && contested.State.Winner == 1, "final survivor wins immediately");
            FieldStairs();
            FieldMovement();
            using (var game = new Client(720, 432))
            using (var surface = new DesktopSurface(game.Scene))
            {
                Paint(game, surface, capture, "17-harbor-menu");
                // 조선소 서바이벌은 자유 대전 내부(자유 대전 -> 해무 조선소)로 격리됨
                game.Click(150, 545);
                Paint(game, surface, "", "");
                game.Click(290, 134);
                Paint(game, surface, "", "");
                game.Click(858, 355);
                Paint(game, surface, "", "");
                game.Click(862, 596);
                for (int i = 0; i < 146; i++)
                    game.Update(1f / 60);
                Check(game.InGame && game.Net.State.Rule == Rule.Survival && game.Net.State.Count == 3, "custom mode launches field survival with two bots");
                Paint(game, surface, capture, "18-harbor-spawn");
                game.MapHeld = true;
                Paint(game, surface, capture, "19-harbor-map");
                game.MapHeld = false;
                var box = Field.Location(0);
                game.Net.Local.Yaw = Room.Angle(box.X - game.Net.Me.X, box.Z - game.Net.Me.Z);
                game.Net.Local.Forward = 1;
                for (int i = 0; i < 100 && Field.Nearby(game.Net.State, game.Net.Me) < 0; i++)
                    game.Update(1f / 60);
                game.Net.Local.Forward = 0;
                game.Net.Local.Pitch = -.25f;
                Paint(game, surface, capture, "20-harbor-loot");
                game.Collect();
                game.Update(.06f);
                game.Weapon(1);
                game.Update(.05f);
                Check(game.Net.Me.Weapon == 1 && game.Net.Me.Finds == 1, "field pickup and weapon switch through player controls");
                game.CastFlame();
                for (int i = 0; i < 45; i++)
                    game.Update(1f / 60);
                Check(game.Net.Me.Stats.Casts[1] == 1, "one C primes the sight cost and casts from baseline");
                game.Restore();
                game.TakeFlight();
                for (int i = 0; i < 30; i++)
                    game.Update(1f / 60);
                Check(game.Net.Me.Stats.Flights[1] == 1 && game.Net.Me.Altitude > .42f, "one X activates air ability");
            }
        }

        static void FieldStairs()
        {
            var a = FieldMatch(2, 41, false);
            var p = a.State.Fighters[0];
            var pier = Field.Location(4);
            p.X = pier.X + 6.72f;
            p.Z = pier.Z;
            var c = new Command
            {
                Yaw = -(float)Math.PI / 2
            };
            float max = 0;
            for (int i = 0; i < 210 && p.Finds == 0; i++)
            {
                c.Forward = p.X > pier.X + .22f ? .74f : 0;
                if (p.Altitude < 2.89f && p.Vertical == 0 && i % 5 == 0)
                    c.Jump++;
                if (Field.Nearby(a.State, p) == 4)
                    c.Collect++;
                a.Set(0, c);
                Step(a, 1);
                max = Math.Max(max, p.Altitude);
            }

            Check(max >= 2.90f && p.Finds == 1 && p.Tool == Supply.Anchor, "players can climb all three ledges and collect the rooftop skill without flight");
            var cover = Venue.All[Venue.Harbor].Cover[5];
            var q = a.State.Fighters[1];
            p.X = cover.X;
            p.Z = cover.Z - cover.D - .45f;
            q.X = cover.X;
            q.Z = cover.Z + cover.D + .45f;
            p.Altitude = q.Altitude = 0;
            p.Weapon = 0;
            p.Tool = Supply.Wave;
            p.Charges = 1;
            p.Vertical = p.VelX = p.VelZ = 0;
            a.Set(0, new Command { Tool = 1 });
            Step(a, 2);
            Check(q.Hp == 200 && q.PushZ == 0 && p.Charges == 0, "a solid cargo wall shields a fighter from the field wave");
        }

        static void FieldMovement()
        {
            var a = FieldMatch(2, 83, false);
            var p = a.State.Fighters[0];
            var q = a.State.Fighters[1];
            p.X = p.Z = 0;
            q.X = 0;
            q.Z = 1.65f;
            var c = new Command
            {
                Fire = true
            };
            a.Set(0, c);
            while (q.Hp == 200)
                Step(a, 1);
            Check(q.Hp == 200 - Powers.BladeDamage(1) && p.Combo == 1, "first deliberate cut");
            int afterFirst = q.Hp;
            while (q.Hp == afterFirst)
                Step(a, 1);
            Check(q.Hp == afterFirst - Powers.BladeDamage(1) && p.Combo == 1, "held attack repeats the opener");
            int afterSecond = q.Hp;
            c.Fire = false;
            while (a.State.Time < p.NextAttack - .08f)
                Step(a, 1);
            c.Trigger++;
            a.Set(0, c);
            Step(a, 28);
            Check(q.Hp == afterSecond - Powers.BladeDamage(2) && p.Combo == 2, "timed input advances on confirmed contact");
            int afterCombo2 = q.Hp;
            c.Sight = 1;
            c.Cast++;
            a.Set(0, c);
            Step(a, 39);
            Check(q.Hp <= afterCombo2 - Powers.FireDamage[1] && p.Stats.Shoves == 1 && q.Z > 3.6f, "confirmed cut links to a disengaging flame");
            c.Sight = 0;
            c.Fire = true;
            c.Yaw = (float)Math.PI;
            a.Set(0, c);
            Step(a, 65);
            Check(p.Stats.Whiffs > 0 && p.Combo == 0, "missing breaks the chain");
            c.Fire = false;
            c.Yaw = 0;
            a.Set(0, c);
            Step(a, 70);
            c.Sight = 1;
            c.Cast++;
            c.Pitch = -1;
            a.Set(0, c);
            float peak = 0;
            for (int i = 0; i < 95; i++)
            {
                Step(a, 1);
                peak = Math.Max(peak, p.Altitude);
            }

            Check(peak > 2.60f && p.Stats.FireJumps == 1 && p.Altitude < .02f, "floor jet jumps more than a body height and lands");
            var b = FieldMatch(2, 84, false);
            p = b.State.Fighters[0];
            var slab = Venue.All[Venue.Harbor].Cover[0];
            p.X = slab.X;
            p.Z = slab.Z + slab.D + .42f;
            var input = new Command
            {
                Jump = 1
            };
            b.Set(0, input);
            Step(b, 10);
            input.Jump++;
            b.Set(0, input);
            Step(b, 13);
            Check(p.Stats.WallKicks == 1 && p.Altitude > 1.7f && p.Z > slab.Z + slab.D + 1.2f, "jump off a warehouse wall");
            p.X = 0;
            p.Z = 0;
            p.Altitude = p.Vertical = p.PushX = p.PushZ = 0;
            input.Ear = 2;
            input.Wing++;
            b.Set(0, input);
            Step(b, 52);
            input.Side = 1;
            input.Wing++;
            b.Set(0, input);
            b.State.Fighters[1].X = 2.0f;
            b.State.Fighters[1].Z = 0;
            Step(b, 17);
            Check(p.Stats.Flights[2] == 1 && p.Stats.AirCuts == 1 && p.X > 3.1f && p.Stats.WindHits == 1, "a lateral wing cut travels across and hits a target once");
            input.Wing++;
            b.Set(0, input);
            Step(b, 3);
            Check(p.Stats.AirCuts == 1, "only one air cut per flight");
        }

        static void FieldMatches(List<string> report)
        {
            var contacts = new List<float>();
            var endings = new List<float>();
            var lines = new List<string>();
            int heals = 0, finds = 0, tools = 0, timeouts = 0;
            for (int n = 0; n < 18; n++)
            {
                int count = n % 3 == 0 ? 2 : 3;
                var a = FieldMatch(count, 1009 + 113 * n, true);
                var s = a.State;
                float start = s.Time, first = -1;
                for (int t = 0; t < 60 * 152 && s.Phase == Phase.Playing; t++)
                {
                    Step(a, 1);
                    if (first < 0 && Array.Exists(s.Fighters, p => p != null && p.Damage > 0))
                        first = s.Time - start;
                }

                if (s.Phase != Phase.MatchOver)
                    throw new Exception("field match did not finish");
                float elapsed = s.Time - start;
                endings.Add(elapsed);
                if (first >= 0)
                    contacts.Add(first);
                if (s.Fighters.Count(p => p != null && p.Alive) > 1)
                    timeouts++;
                foreach (var p in s.Fighters)
                    if (p != null)
                    {
                        heals += p.Healed;
                        finds += p.Finds;
                        tools += p.ToolUses;
                    }

                lines.Add("시드 " + (1009 + 113 * n) + "  /  " + count + "인  /  첫 피해 " + (first < 0 ? "없음" : first.ToString("0.0") + "초") + "  /  종료 " + elapsed.ToString("0.0") + "초");
            }

            contacts.Sort();
            endings.Sort();
            report.InsertRange(0, new[] { "해무 조선소 서바이벌    |    2.0 자동 플레이테스트", "숙련 봇 2인 6판과 3인 12판 · 모든 좌석이 실제 입력과 같은 이동·파밍·전투 규칙 사용 · 준비 시간 제외", "첫 피해 발생 " + contacts.Count + "/18판 · 중앙값 " + (contacts.Count == 0 ? "—" : Median(contacts).ToString("0.0") + "초") + " · 경기 시간 중앙값 " + Median(endings).ToString("0.0") + "초 · 제한 시간 판정 " + timeouts + "판", "물자 획득 " + finds + "회 · 구급함 회복 " + heals + " HP · 획득 스킬 사용 " + tools + "회", "" });
            report.Add("");
            report.AddRange(lines);
        }

        static float Median(List<float> sorted)
        {
            return (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) * .5f;
        }
    }
}
