using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using Janhyang.Desktop;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static int assertions;
        static void Check(bool ok, string what)
        {
            if (!ok)
                throw new Exception(what);
            assertions++;
        }

        static void Step(Arena a, int n)
        {
            for (int i = 0; i < n; i++)
                a.Tick(1f / 60);
        }

        static Arena Ready(int count)
        {
            var a = new Arena();
            for (int i = 0; i < count; i++)
                a.Add(i, false);
            Check(a.Start(), "start");
            Step(a, 140);
            Check(a.State.Phase == Phase.Playing, "countdown");
            return a;
        }

        static void Zones()
        {
            var a = Ready(2);
            var s = a.State;
            var p = s.Fighters[0];
            p.X = 0;
            p.Z = 0;
            Step(a, 160);
            Check(s.Control > 2.5f && s.Controller == 0, "single occupant");
            Check(s.Events.Any(e => e.Kind == SoundKind.Plate && Math.Abs(e.X) < .001f && Math.Abs(e.Z) < .001f) && !Perception.RevealsBody(SoundKind.Plate), "plate rings at center without disclosing the occupant's pose");
            s.Fighters[1].X = .8f;
            s.Fighters[1].Z = 0;
            Step(a, 1);
            Check(s.Controller == -1 && s.Control == 0, "contest resets");
            s.Fighters[1].X = 7;
            Step(a, 182);
            Check(s.Winner == 0 && s.ByGoal && p.Score == 1 && s.Phase == Phase.RoundOver, "capture");
            for (int i = 0; i < 2; i++)
            {
                Step(a, 305);
                Check(s.Phase == Phase.Playing, "next round");
                p.X = p.Z = 0;
                Step(a, 183);
            }

            Check(s.Phase == Phase.MatchOver && p.Score == 3, "best of five");
            Check(a.Start() && s.Round == 1 && s.Match == 2 && p.Score == 0, "rematch");
            a.Remove(1);
            Check(s.Phase == Phase.Lobby && !a.Start(), "not enough players");
        }

        static void Combat()
        {
            var a = Ready(3);
            var s = a.State;
            var p = s.Fighters[0];
            var target = s.Fighters[1];
            var other = s.Fighters[2];
            p.X = 0;
            p.Z = -4;
            target.X = 0;
            target.Z = -2.3f;
            other.X = 0;
            other.Z = -1.8f;
            var c = new Command
            {
                Sight = 3,
                Ear = 3,
                Yaw = 0
            };
            a.Set(0, c);
            Step(a, 12);
            Check(p.Sight == 3 && p.Ear == 3 && p.SightPower == 0 && p.EarPower == 0, "cost before buff");
            Step(a, 56);
            Check(p.SightPower == 3 && p.EarPower == 3, "warmup");
            c.Trigger++;
            a.Set(0, c);
            Step(a, 16);
            Check(target.Hp == 0 && other.Hp == 100 && p.GambitSpent, "one target gambit");
            Step(a, 65);
            other.Z=p.Z+1.78f;
            c.Trigger++;
            a.Set(0, c);
            Step(a, 23);
            Check(other.Hp > 0 && other.Hp < 100, "no repeated lethal gambit");
            c.Sight = 0;
            a.Set(0, c);
            Step(a, 1);
            Check(p.Sight == 0 && p.SightPower == 0 && p.Ear == 3 && !p.GambitSpent, "one independent restore");
            c.Sight = 3;
            a.Set(0, c);
            Step(a, 1);
            c.Sight = 2;
            a.Set(0, c);
            Step(a, 1);
            Check(p.SightPower == 0, "lowering an uncharged level cannot skip warmup");
            var b = Ready(2);
            var k = Room.Pillars[0];
            p = b.State.Fighters[0];
            target = b.State.Fighters[1];
            p.X = target.X = k.X;
            p.Z = k.Z - 2;
            target.Z = k.Z + 2;
            var shot = new Command
            {
                Weapon = 1,
                Trigger = 1
            };
            b.Set(0, shot);
            Step(b, 26);
            Check(target.Hp == 100 && b.State.Events.Any(e => e.Kind == SoundKind.Impact), "cover blocks shot");
            p.X = target.X = 0;
            p.Z = -6.5f;
            target.Z = -3;
            shot.Trigger++;
            b.Set(0, shot);
            Step(b, 1);
            Check(target.Hp == 100, "reload");
            Step(b, 100);
            shot.Trigger++;
            b.Set(0, shot);
            Step(b, 26);
            Check(target.Hp == 70, "gun hit");
            shot.Pitch = .8f;
            shot.Trigger++;
            Step(b, 100);
            b.Set(0, shot);
            Step(b, 26);
            Check(target.Hp == 70, "vertical aim");
            target.Hp = 30;
            shot.Pitch = 0;
            shot.Trigger++;
            Step(b, 100);
            b.Set(0, shot);
            Step(b, 26);
            Check(b.State.Winner == 0 && !b.State.ByGoal, "last survivor");
            var miss = Ready(2);
            p = miss.State.Fighters[0];
            var g = new Command
            {
                Sight = 3,
                Ear = 3
            };
            miss.Set(0, g);
            Step(miss, 65);
            g.Trigger++;
            miss.Set(0, g);
            Step(miss, 1);
            Check(p.GambitSpent && miss.State.Fighters[1].Hp == 100, "gambit spent on miss");
        }

        static Arena Duel()
        {
            Arena a = Ready(2);
            a.State.Fighters[0].X = a.State.Fighters[1].X = 0;
            a.State.Fighters[0].Z = -4;
            a.State.Fighters[1].Z = -2.15f;
            a.Set(1, new Command { Yaw = (float)Math.PI });
            return a;
        }

        static void Counters()
        {
            Arena a = Duel();
            Fighter p = a.State.Fighters[0], q = a.State.Fighters[1];
            var attack = new Command { Trigger = 1 };
            a.Set(0, attack);
            Step(a, 12);
            Check(p.Windup == Strike.Blade && q.Hp == 100 && a.State.Events.Any(e => e.Kind == SoundKind.DrawBlade), "tell precedes damage");
            a.Set(1, new Command { Yaw = (float)Math.PI, Guard = 1 });
            Step(a, 12);
            Check(q.Hp == 100 && q.Parries == 1 && p.Damage == 0 && a.State.Events.Any(e => e.Kind == SoundKind.Parry), "frontal parry");
            a = Duel();
            a.Set(0, attack);
            Step(a, 12);
            a.Set(1, new Command { Yaw = 0, Guard = 1 });
            Step(a, 12);
            Check(a.State.Fighters[1].Hp == 100 - Powers.BladeDamage(1) && a.State.Fighters[0].Damage == Powers.BladeDamage(1), "parry has a facing direction");
            a = Duel();
            a.State.Fighters[0].Hp = a.State.Fighters[1].Hp = Powers.BladeDamage(1);
            a.Set(0, attack);
            a.Set(1, new Command { Trigger = 1, Yaw = (float)Math.PI });
            Step(a, 24);
            Check(a.State.Winner == -1 && a.State.Phase == Phase.RoundOver && a.State.Fighters.All(f => f == null || f.Knockouts == 1), "simultaneous trade has no seat advantage");
            a = Duel();
            var shot = new Command { Trigger = 1, Weapon = 1 };
            a.Set(0, shot);
            Step(a, 9);
            a.Set(1, new Command { Dash = 1, Side = 1 });
            Step(a, 12);
            var moving = a.State.Fighters[1];
            Check(moving.X > 2.5f && moving.X < 3.1f, "directional dash distance");
            float dashReady = moving.DashReady;
            a.Set(1, new Command { Dash = 2 });
            shot.Yaw = Room.Angle(moving.X, moving.Z + 4);
            a.Set(0, shot);
            Step(a, 8);
            Check(moving.Hp == 100 && dashReady == moving.DashReady && a.State.Events.Any(e => e.Kind == SoundKind.Shot && Math.Abs(e.EndX) < .01f), "dash evades locked shot and cannot be spammed");
            var pillar = Room.Pillars[0];
            a = Duel();
            p = a.State.Fighters[0];
            p.X = pillar.X;
            p.Z = pillar.Z - Room.PillarWidth - .47f;
            a.Set(0, new Command { Dash = 1 });
            Step(a, 15);
            Check(p.Z < pillar.Z - Room.PillarWidth && Room.CanStand(p.X, p.Z, .31f), "dash respects pillar collision");
            a = Duel();
            var charge = new Command { Sight = 3, Ear = 3 };
            a.Set(0, charge);
            Step(a, 66);
            charge.Trigger++;
            a.Set(0, charge);
            Step(a, 3);
            charge.Sight = 0;
            a.Set(0, charge);
            Step(a, 15);
            Check(a.State.Fighters[1].Hp == 100 - Powers.BladeDamage(1) && a.State.Fighters[0].SightPower == 0, "restoring during burst removes lethal power");
        }

        static float BlindBot(float humanX)
        {
            Arena a = Duel();
            var bot = a.State.Fighters[1];
            var human = a.State.Fighters[0];
            bot.Bot = true;
            bot.Hp = 38;
            bot.Yaw = (float)Math.PI;
            Step(a, 1);
            Check(bot.Sight == 3 && bot.Ear == 3, "wounded bot bets both senses at close range");
            human.X = humanX;
            Step(a, 35);
            return bot.Yaw;
        }

        static double[] Mix(int ear, SoundKind kind, float sourceX = 3, float sourceZ = 0)
        {
            var mix = new Soundscape();
            var a = Ready(2);
            var s = a.State;
            var p = s.Fighters[0];
            p.X = p.Z = 0;
            s.Events.Clear();
            s.Events.Add(new Cue { Id = 15, Actor = 1, Kind = kind, X = sourceX, Y = .12f, Z = sourceZ, Time = s.Time });
            mix.Update(s, p, 0, ear);
            var data = new float[2048];
            mix.Fill(data);
            double l = 0, r = 0;
            for (int i = 0; i < data.Length; i += 2)
            {
                l += Math.Abs(data[i]);
                r += Math.Abs(data[i + 1]);
            }

            return new double[]
            {
                l,
                r
            };
        }

        static void Audio()
        {
            var normal = Mix(0, SoundKind.Metal);
            var mono = Mix(1, SoundKind.Metal);
            var muffled = Mix(2, SoundKind.Metal);
            var loud = Mix(2, SoundKind.Shot);
            var silent = Mix(3, SoundKind.Shot);
            Check(normal[1] > normal[0] + 3, "directional sound");
            Check(mono[0] > 0 && Math.Abs(mono[0] - mono[1]) < .001, "mono");
            Check(muffled[0] + muffled[1] == 0 && loud[0] > 0, "sound classes");
            Check(silent[0] + silent[1] == 0, "zero audio");
            Check(Mix(0, SoundKind.DrawBlade)[1] > 1 && Mix(1, SoundKind.ChargeShot)[0] > 1, "windups have audible cues");
            Check(Mix(2, SoundKind.ChargeShot).Sum() == 0 && Mix(3, SoundKind.Parry).Sum() == 0, "hearing loss also removes warning and parry cues");
            Check(Mix(1, SoundKind.Metal, 1).SequenceEqual(Mix(1, SoundKind.Metal, 6)), "mono also removes distance attenuation");
            Check(!Mix(0, SoundKind.DrawBlade, 0, 2).SequenceEqual(Mix(0, SoundKind.DrawBlade, 0, -2)), "front and back have different timbre");
        }

        static void Visual()
        {
            var a = Ready(2);
            var s = a.State;
            var p = s.Fighters[0];
            p.X = 0;
            p.Z = -4;
            s.Fighters[1].X = 0;
            s.Fighters[1].Z = 0;
            var view = new Scene(320, 192);
            view.Game(s, p, 0, 0, 0, 0);
            int[] visible = (int[])view.Pixels.Clone();
            Check(visible.Distinct().Count() > 35, "room has geometry");
            view.Game(s, p, 0, 0, 1, 0);
            Check(!visible.SequenceEqual(view.Pixels), "near-sighted view");
            view.Game(s, p, 0, 0, 3, 3);
            Check(view.Pixels.All(i => (i & 0xFFFFFF) == 0), "true black");
            view.Game(s, p, 0, 0, 2, 0);
            s.Events.Add(new Cue { Id = 123, Actor = 1, Kind = SoundKind.Metal, X = 0, Y = .1f, Z = 0, Time = s.Time });
            s.Time += .12f;
            view.Game(s, p, 0, 0, 2, 0);
            Check(view.Pixels.Distinct().Count() > 6, "echo and frozen silhouette");
            var firstWave = (int[])view.Pixels.Clone();
            s.Time += .09f;
            view.Game(s,p,0,0,2,0);
            Check(view.Pixels.Distinct().Count() > 30 && !firstWave.SequenceEqual(view.Pixels), "luminous wavefront and fading contours travel across actual surfaces");
            s.Time += .50f;
            view.Game(s,p,0,0,2,0);
            Check(view.Pixels.Distinct().Count()==1,"surfaces and frozen silhouettes disappear when the sound decays");
            view.Game(s, p, 0, 0, 2, 3);
            Check(view.Pixels.Distinct().Count() == 1, "full silence removes sound-sourced geometry");
            view.Game(s, p, 0, 0, 2, 1);
            s.Events.Add(new Cue { Id = 124, Actor = 1, Kind = SoundKind.Metal, X = 3, Y = .1f, Z = 0, Time = s.Time });
            s.Time += .1f;
            view.Game(s, p, 0, 0, 2, 1);
            Check(view.Pixels.Distinct().Count() == 1, "mono echo cannot reveal source coordinates");
        }

        static void Until(string label, Func<bool> done, params Session[] sessions)
        {
            var clock = Stopwatch.StartNew();
            while (!done() && clock.ElapsedMilliseconds < 7000)
            {
                foreach (var s in sessions)
                    s.Update(1f / 60);
                Thread.Sleep(3);
            }

            if (!done())
                foreach (var s in sessions)
                    Console.Error.WriteLine("{0} seat {1} count {2}  {3}", s.RoleNow, s.LocalId, s.State == null ? -1 : s.State.Count, s.Notice);
            Check(done(), label);
        }

        static void Network()
        {
            using (var host = new Session())
            using (var b = new Session())
            using (var c = new Session())
            using (var d = new Session())
            {
                Check(host.Host(0), "TCP host: " + host.Notice);
                string address = "127.0.0.1:" + host.Port;
                b.Rooms.Search(host.Port, true);
                Until("room discovered over UDP", () => b.Rooms.Found.Count == 1 && b.Rooms.Found[0].Address == address && b.Rooms.Found[0].Seats == 1, host, b);
                b.Join(b.Rooms.Found[0].Address);
                Until("two people lobby", () => b.State != null && b.State.Count == 2, host, b);
                c.Join(address);
                Until("three people lobby", () => c.State != null && c.State.Count == 3 && b.State.Count == 3, host, b, c);
                Check(b.LocalId != c.LocalId && host.LocalId == 0, "seats");
                d.Rooms.Search(host.Port, true);
                Until("full rooms are not advertised", () => !d.Rooms.Searching && d.Rooms.Found.Count == 0, host, b, c, d);
                d.Join(address);
                Until("full room rejection", () => d.RoleNow == Role.Menu && d.Notice.Contains("세 명"), host, b, c, d);
                Check(host.State.Rule==Rule.Survival && b.State.Site==Venue.Harbor,"new rooms default to the field");
                host.Choose(0,Rule.Control,3);
                Check(host.Start(), "host start");
                Until("three in same arena", () => b.State.Phase == Phase.Playing && c.State.Phase == Phase.Playing, host, b, c);
                b.Local.Sight = 2;
                b.Local.Ear = 1;
                b.Local.Weapon = 1;
                b.Local.Trigger++;
                b.Local.Forward = 1;
                Until("replicated shot", () => c.State.Events.Any(e => e.Actor == b.LocalId && e.Kind == SoundKind.Shot), host, b, c);
                Until("remote movement and gears", () => c.State.Fighters[b.LocalId].Moving && c.State.Fighters[b.LocalId].EarPower == 1 && c.State.Fighters[b.LocalId].SightPower == 2, host, b, c);
                RoundState render = c.DisplayState();
                Check(!object.ReferenceEquals(render, c.State) && !object.ReferenceEquals(render.Fighters[b.LocalId], c.State.Fighters[b.LocalId]), "client interpolation leaves authoritative poses intact");
                b.Local.Forward = 0;
                b.Local.Sight = 0;
                b.Local.Ear = 0;
                Until("remote restore", () => c.State.Fighters[b.LocalId].Sight == 0 && c.State.Fighters[b.LocalId].Ear == 0, host, b, c);
                b.Local.Dash++;
                Until("remote dash cooldown", () => c.State.Fighters[b.LocalId].DashReady - c.State.Time > 1, host, b, c);
                b.Local.Weapon = 0;
                Until("dash ends", () => b.Me.DashUntil < b.State.Time && b.Me.Weapon == 0, host, b, c);
                b.Local.Guard++;
                Until("remote parry input", () => c.State.Fighters[b.LocalId].GuardReady > c.State.Time, host, b, c);
                c.Leave();
                Until("two stay in match", () => host.State.Count == 2 && b.State.Count == 2 && b.State.Phase == Phase.Playing, host, b);
                var me = host.State.Fighters[0];
                var visitor=host.State.Fighters[b.LocalId];
                visitor.X=8.1f;visitor.Z=visitor.VelX=visitor.VelZ=0;
                me.X = me.Z = 0;
                Until("same point on host and client", () => host.State.ByGoal && b.State.ByGoal && b.State.Fighters[0].Score == 1 && b.State.Winner == 0, host, b);
                d.Join(address);
                Until("late join rejection", () => d.RoleNow == Role.Menu && d.Notice.Contains("진행"), host, b, d);
                Until("following round", () => host.State.Phase == Phase.Playing, host, b);
                host.Me.Score = 2;
                host.Me.X = host.Me.Z = 0;
                Until("results for all seats", () => b.State.Phase == Phase.MatchOver && b.State.Fighters[0].HoldSeconds >= 6, host, b);
                b.ToggleRematch();
                Until("guest ready visible to host", () => host.State.Fighters[b.LocalId].RematchReady, host, b);
                b.ToggleRematch();
                Until("guest can withdraw", () => !host.State.Fighters[b.LocalId].RematchReady, host, b);
                host.ToggleRematch();
                Until("host waits for guest", () => b.State.Fighters[0].RematchReady && b.State.Match == 1, host, b);
                b.ToggleRematch();
                Until("new match with same players", () => b.State.Match == 2 && b.State.Phase == Phase.Playing, host, b);
                Check(host.Me.Score == 0 && host.Me.HoldSeconds < .1f && !b.Local.Rematch, "rematch clears score, vote and stats");
                host.Me.Score = 2;
                host.Me.X = host.Me.Z = 0;
                Until("second match finishes", () => b.State.Phase == Phase.MatchOver, host, b);
                host.ReturnToLobby();
                Until("host retains guests in lobby", () => b.State.Phase == Phase.Lobby && b.State.Count == 2, host, b);
                d.Join(address);
                Until("new guest joins retained room", () => d.State != null && d.State.Count == 3, host, b, d);
                d.Leave();
                b.Leave();
                Until("back to lobby", () => host.State.Phase == Phase.Lobby && host.State.Count == 1, host);
                c.Join(address);
                Until("rejoin", () => c.State != null && c.State.Count == 2, host, c);
                host.Leave();
                Until("host disconnect", () => c.RoleNow == Role.Menu && c.Notice.Contains("종료"), c);
            }
        }

        static int RemoteSeat(string address)
        {
            using (var client = new Session())
            {
                client.Join(address);
                bool acted = false;
                var timer = Stopwatch.StartNew();
                while (timer.ElapsedMilliseconds < 13000)
                {
                    client.Update(1f / 60);
                    var s = client.State;
                    if (s != null && s.Phase == Phase.Playing && !acted)
                    {
                        acted = true;
                        client.Local.Sight = client.LocalId;
                        client.Local.Ear = client.LocalId;
                        client.Local.Weapon = 1;
                        client.Local.Trigger++;
                    }

                    if (acted && s != null && s.Winner == 0 && s.ByGoal && s.Fighters[0].Score == 1)
                        return 0;
                    if (client.RoleNow == Role.Menu)
                        return 2;
                    Thread.Sleep(4);
                }

                return 3;
            }
        }

        static Process LaunchSeat(int port)
        {
            var start = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--seat 127.0.0.1:" + port);
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            return Process.Start(start);
        }

        static void SeparateProcesses()
        {
            using (var host = new Session())
            {
                Check(host.Host(0), "multi-process host");
                using (var a = LaunchSeat(host.Port))
                using (var b = LaunchSeat(host.Port))
                {
                    try
                    {
                        Until("two separate processes joined", () => host.State.Count == 3, host);
                        host.Choose(0,Rule.Control,3);
                        Check(host.Start(), "multi-process start");
                        Until("independent remote controls", () => host.State.Fighters[1].Sight == 1 && host.State.Fighters[2].Sight == 2, host);
                        var p = host.Me;
                        Until("walk to central ring", delegate
                        {
                            host.Local.Yaw = Room.Angle(-p.X, -p.Z);
                            host.Local.Forward = 1;
                            return Room.Len(p.X, p.Z) < 1.1f;
                        }, host);
                        host.Local.Forward = 0;
                        Until("win by occupation across processes", () => host.State.ByGoal && host.State.Winner == 0, host);
                        Until("both processes received result", () => a.HasExited && b.HasExited, host);
                        Check(a.ExitCode == 0 && b.ExitCode == 0, "both clients observed same score and cleanly left");
                    }
                    finally
                    {
                        if (!a.HasExited)
                        {
                            a.Kill();
                            a.WaitForExit();
                        }

                        if (!b.HasExited)
                        {
                            b.Kill();
                            b.WaitForExit();
                        }
                    }
                }
            }
        }

        static void Paint(Client game, DesktopSurface surf, string dir, string name)
        {
            game.RenderWorld();
            surf.Load(game.Scene);
            using (var im = new Bitmap(1200, 720))
            using (var g = Graphics.FromImage(im))
            {
                surf.Paint(g, game, 1200, 720);
                if (dir != "")
                {
                    Directory.CreateDirectory(dir);
                    im.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
                }
            }
        }

        static void Training(string capture)
        {
            using (var game = new Client(720, 432))
            using (var surface = new DesktopSurface(game.Scene))
            {
                Paint(game, surface, "", "");
                game.Click(110, 600);
                Check(game.Net.RoleNow == Role.Training && game.Net.State.Lesson == Lesson.Echo, "training opens from home");
                for (int i = 0; i < 150; i++) game.Update(1f / 60);
                game.Ability(0, false);
                game.Ability(0, false);
                var state = game.Net.State;
                for (int i = 0; i < 300 && state.Lesson == Lesson.Echo; i++) game.Update(1f / 60);
                Check(state.Lesson == Lesson.Parry, "training uses an actual echo event");
                game.Restore();
                var me = game.Net.Me;
                var partner = state.Fighters[1];
                bool captured = false;
                for (int i = 0; i < 600 && state.Lesson == Lesson.Parry; i++)
                {
                    game.Net.Local.Yaw = Room.Angle(partner.X - me.X, partner.Z - me.Z);
                    if (partner.Windup == Strike.Blade && partner.StrikeAt - state.Time < .12f && me.GuardReady < state.Time)
                    {
                        if (!captured) Paint(game, surface, capture, "05-training");
                        captured = true;
                        game.Guard();
                    }
                    game.Update(1f / 60);
                }
                Check(state.Lesson == Lesson.Gambit && me.Parries == 1, "training requires real successful parry");
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    game.Restore();
                    game.Update(1f / 60);
                    game.Net.Local.Yaw = Room.Angle(partner.X - me.X, partner.Z - me.Z) + (attempt == 0 ? (float)Math.PI : 0);
                    for (int n = 0; n < 3; n++) { game.Ability(0, false); game.Ability(1, false); }
                    for (int i = 0; i < 70; i++) game.Update(1f / 60);
                    game.Attack(true);
                    game.Attack(false);
                    for (int i = 0; i < 25; i++) game.Update(1f / 60);
                    if (attempt == 0) Check(state.Lesson == Lesson.Gambit && me.GambitSpent && partner.Alive, "miss can be retried in training");
                }
                Check(state.Lesson == Lesson.Complete && state.Phase == Phase.MatchOver && !partner.Alive, "blind and silent hit completes training");
                Paint(game, surface, capture, "06-trained");
                game.Click(756, 485);
                Check(game.Net.RoleNow == Role.Practice && game.Net.State.Rule == Rule.Gauntlet, "finished training leads into campaign");
            }
        }

        static void RoomMenu(string capture)
        {
            using (var host = new Session())
            using (var ui = new Client(720, 432))
            using (var surface = new DesktopSurface(ui.Scene))
            {
                Check(host.Host(0), "room menu host");
                Paint(ui, surface, "", "");
                ui.Click(350, 545);
                Paint(ui,surface,"","");
                ui.Click(432,465);
                ui.Net.Rooms.Search(host.Port, true);
                Until("room is listed in menu", () => ui.Net.Rooms.Found.Count == 1, host, ui.Net);
                Paint(ui, surface, capture, "09-lan");
                ui.Click(568, 275);
                Until("listed room opens without typed address", () => ui.Net.State != null && ui.Net.State.Count == 2, host, ui.Net);
                ui.Update(1f / 60);
                Check(ui.Screen == ScreenId.Lobby && ui.Net.RoleNow == Role.Guest, "room picker connected to the host");
            }
        }

        static void Menu(string capture)
        {
            using (var game = new Client(720, 432))
            using (var surface = new DesktopSurface(game.Scene))
            {
                Paint(game, surface, capture, "01-home");
                game.Click(948, 32);
                Paint(game, surface, capture, "07-options");
                int saved = 0;
                game.SaveOptions = delegate (int v, int k) { saved++; };
                game.Click(584, 174);
                Check(game.OptionsOpen && game.Volume == 7 && saved == 1, "settings modify and save volume");
                game.Esc();
                Paint(game, surface, "", "");
                game.Click(1080, 32);
                Check(game.Screen == ScreenId.Help, "help button");
                Paint(game, surface, capture, "02-help");
                game.Click(850, 590);
                Paint(game, surface, "", "");
                game.Click(350, 545);
                Paint(game,surface,capture,"10-multiplayer");
                game.Click(432,465);
                Check(game.Screen == ScreenId.Join, "join button");
                game.Append("127.0.0.1:39467");
                game.Backspace();
                Check(game.JoinAddress == "127.0.0.1:3946", "address editing");
                game.Home();
                Paint(game, surface, "", "");
                game.Click(150, 545);
                Paint(game,surface,capture,"11-solo");
                game.Click(910,598);
                Check(game.Net.State.Count == 3 && game.Net.RoleNow == Role.Practice, "practice button");
                for (int i = 0; i < 150; i++)
                    game.Update(1f / 60);
                Paint(game, surface, capture, "03-arena");
                Check(game.InGame, "game input");
                game.Ability(0, false);
                game.Ability(0, false);
                game.Ability(1, false);
                for (int i = 0; i < 12; i++)
                    game.Update(1f / 60);
                Check(game.Net.Me.Sight == 2 && game.Net.Me.Ear == 1, "keys change authored rules");
                game.Ability(0, true);
                Check(game.Net.Local.Sight == 1, "downshift");
                game.Restore();
                game.Update(1f / 60);
                Check(game.Net.Me.Sight + game.Net.Me.Ear == 0, "emergency recovery");
                game.Esc();
                float t = game.Net.State.Time;
                game.Update(.1f);
                Check(t == game.Net.State.Time && game.Paused, "offline pause");
                game.Esc();
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < 20; i++)
                    game.RenderWorld();
                watch.Stop();
                Console.WriteLine("Normal scene mean {0:F1} ms", watch.Elapsed.TotalMilliseconds / 20);
                var state = game.Net.State;
                var p = game.Net.Me;
                p.X = 0;
                p.Z = -4;
                game.Net.Local.Yaw = 0;
                game.Net.Local.Sight = 2;
                game.Net.Local.Ear = 0;
                state.Fighters[1].X = 0;
                state.Fighters[1].Z = 0;
                state.Fighters[1].Fast = false;
                game.RenderWorld();
                state.Events.Add(new Cue { Id = 999, Kind = SoundKind.Metal, Actor = 1, X = 0, Y = .08f, Z = 0, Time = state.Time });
                state.Time += .2f;
                Paint(game, surface, capture, "04-echo");
                game.Home();
                game.Practice();
                for (int i = 0; i < 60 * 240 && game.Net.State.Phase != Phase.MatchOver; i++)
                    game.Update(1f / 60);
                Check(game.Net.State.Phase == Phase.MatchOver && game.Net.State.Fighters.Any(f => f != null && f.Bot && f.Score == 3), "bots finish a practice match");
                Paint(game, surface, capture, "08-results");
                game.Click(808, 560);
                game.Update(.05f);
                Check(game.Net.State.Match == 2 && game.Net.State.Phase == Phase.Ready, "result button starts another bot match");
            }
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length == 2 && args[0] == "--seat")
                    return RemoteSeat(args[1]);
                if (args.Length == 1 && args[0] == "--live-invite") { LiveInvites(); return 0; }
                if (args.Length > 0 && args[0] == "--balance") { BalanceMatches(args.Length>1 ? args[1] : null); return 0; }
                if (args.Length == 3 && args[0] == "--online-seat")
                    return InternetSeat(args[1],args[2]);
                bool offlineOnly = args.Length > 0 && args[0] == "--offline";
                string captureDir = offlineOnly ? (args.Length > 1 ? args[1] : "") : (args.Length == 0 ? "" : args[0]);
                CampaignChecks(captureDir);
                FieldChecks(captureDir);
                Zones();
                Combat();
                PowerChecks();
                Exchanges();
                CourtMenu(captureDir);
                Counters();
                Check(Math.Abs(BlindBot(-1.5f) - BlindBot(1.5f)) < .001f, "blinded and deaf bot cannot track a moved opponent");
                Audio();
                Visual();
                if (!offlineOnly)
                {
                    Network();
                    SeparateProcesses();
                    RoomMenu(captureDir);
                }
                Training(captureDir);
                Menu(captureDir);
                ReleaseChecks(captureDir, offlineOnly);
                Console.WriteLine("PASS: {0} checks", assertions);
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
        }
    }
}
