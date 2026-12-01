using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Janhyang.Desktop;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static Arena Match(int site, Rule rule, int difficulty, bool bots)
        {
            var a = new Arena();
            for (int i = 0; i < 3; i++)
                a.Add(i, bots && i > 0);
            a.Configure(site, rule, difficulty);
            a.Start();
            return a;
        }

        static void Objectives()
        {
            var a = Match(1, Rule.Courier, 1, false);
            var s = a.State;
            Step(a, 142);
            var p = s.Fighters[0];
            var q = s.Fighters[1];
            p.X = p.Z = q.Z = 0;
            q.X = .68f;
            Step(a, 60);
            Check(s.Carrier < 0 && s.Control == 0, "courier contested core");
            q.X = 6;
            q.Z = -4;
            Step(a, 42);
            Check(s.Carrier == 0 && s.Events.Any(e => e.Kind == SoundKind.Transfer), "courier pickup");
            p.X = .6f;
            p.Z = -1.8f;
            Step(a, 68);
            Check(s.Events.Any(e => e.Kind == SoundKind.CorePing && Math.Abs(e.X - p.X) < .01f), "audible moving carrier");
            p.Hp = 0;
            Step(a, 2);
            Check(s.Carrier == -1 && s.CoreX == p.X && s.CoreZ == p.Z, "core drops on elimination");
            q.X = p.X;
            q.Z = p.Z;
            Step(a, 42);
            Check(s.Carrier == 1, "dropped core recoverable");
            Point2 gate = Venue.Gate(s.Gate);
            q.X = gate.X;
            q.Z = gate.Z;
            Step(a, 1);
            Check(s.Winner == 1 && s.ByGoal && q.Deliveries == 1, "correct gate scores a delivery");
            a = Match(2, Rule.Courier, 1, false);
            Step(a, 142);
            p = a.State.Fighters[0];
            p.X = p.Z = 0;
            Step(a, 41);
            a.Remove(0);
            Check(a.State.Carrier == -1 && a.State.Phase == Phase.Playing, "leaving carrier drops core while room continues");
            a = Match(1, Rule.Control, 1, false);
            Step(a, 142);
            s = a.State;
            p = s.Fighters[0];
            var box = Venue.All[1].Cover[0];
            p.X = box.X;
            p.Z = box.Z - 2;
            a.Set(0, new Command { Decoy = 1, Yaw = 0 });
            var sounds = new HashSet<int>();
            for (int i = 0; i < 120; i++)
            {
                a.Tick(1f / 60);
                foreach (var e in s.Events)
                    if (e.Actor == 0 && (e.Kind == SoundKind.Step || e.Kind == SoundKind.Metal) && Math.Abs(e.Z - p.DecoyZ) < .01f)
                        sounds.Add(e.Id);
            }

            float before = p.DecoyZ;
            a.Set(0, new Command { Decoy = 2, Yaw = 2 });
            Step(a, 1);
            Check(sounds.Count == 3 && p.DecoySpent && before < box.Z - box.D && p.DecoyZ == before, "three false steps, cover limits placement and one charge");
            var packet = Wire.SnapshotOf(s);
            using (var reader = new BinaryReader(new MemoryStream(packet)))
            {
                reader.ReadByte();
                var copy = Wire.ReadState(reader);
                Check(copy.Site == 1 && copy.Fighters[0].DecoySpent && copy.Fighters[0].DecoyZ == before, "decoy and arena survive snapshot");
            }
        }

        static void Arenas()
        {
            for (int site = 0; site < Venue.All.Length; site++)
            {
                Venue v = Venue.All[site];
                foreach (var b in v.Cover)
                    Check(!Room.CanStand(b.X, b.Z, .31f, site) && !Room.Visible(b.X - b.W - 1, b.Z, b.X + b.W + 1, b.Z, site), "collision, sight and cover agree");
                if(site==Venue.Harbor) continue;
                for (int pick = 0; pick < 3; pick++)
                {
                    var gate = Venue.Gate(pick);
                    Check(Room.CanStand(gate.X, gate.Z, .31f, site), "extraction pad reachable");
                    var at = new Point2(0, 0);
                    for (int step = 0; step < 300 && Room.Len(at.X - gate.X, at.Z - gate.Z) > .26f; step++)
                    {
                        Point2 next = v.Route(at, gate);
                        float dx = next.X - at.X, dz = next.Z - at.Z, len = Room.Len(dx, dz);
                        if (len < .001f)
                            break;
                        float move = Math.Min(len, .14f);
                        at.X += move * dx / len;
                        at.Z += move * dz / len;
                        if (!Room.CanStand(at.X, at.Z, .30f, site))
                            throw new Exception("bot route enters cover");
                    }

                    Check(Room.Len(at.X - gate.X, at.Z - gate.Z) < .27f, "navigation reaches every gate");
                }

                for (int rule = 0; rule < 2; rule++)
                    for (int level = 0; level < Challenge.Levels.Length; level++)
                    {
                        Arena a = Match(site, (Rule)rule, level, true);
                        for (int i = 0; i < 60 * 360 && a.State.Phase != Phase.MatchOver; i++)
                            a.Tick(1f / 60);
                        Check(a.State.Phase == Phase.MatchOver, "complete bot match for " + site + "/" + rule + "/" + level);
                    }
            }
        }

        static void CareerFiles()
        {
            string directory = Path.Combine(Path.GetTempPath(), "janhyang-records-" + Guid.NewGuid().ToString("N"));
            var book = new Career();
            book.Open(directory);
            var a = Match(0, Rule.Control, 0, false);
            a.State.Winner = 0;
            var me = a.State.Fighters[0];
            me.Score = 3;
            for (int i = 0; i < 3; i++)
            {
                me.Parries = me.Deliveries = me.Bursts = 1;
                var result = book.Finish(a.State, me, false, i);
                Check(result.Medal == 3, "all three gold conditions");
            }

            a.State.Winner = 1;
            book.Finish(a.State, me, true, -1);
            File.WriteAllText(Path.Combine(directory, "partial.jhr"), "JH1|broken");
            var restored = new Career();
            restored.Open(directory);
            restored.Open(directory);
            Check(restored.Played == 4 && restored.Won == 3 && restored.Duels == 1 && restored.Medals.All(m => m == 3) && restored.Recent.Count == 4, "records round trip, torn record ignored, reload idempotent");
        }

        static void LocalMotionAndMaterials()
        {
            var a = Match(0, Rule.Control, 1, false);
            Step(a, 142);
            var p = a.State.Fighters[0];
            var block = Venue.All[0].Cover[0];
            p.X = block.X;
            p.Z = block.Z - block.D - .37f;
            var local = new Command
            {
                Forward = 1,
                Yaw = 0
            };
            var prediction = new GuestMotion();
            prediction.Accept(a.State, p, local, false);
            for (int i = 0; i < 12; i++)
            {
                prediction.TickClock(1f / 60);
                prediction.Advance(a.State, p, local, i / 60f, 1f / 60);
            }

            Check(prediction.Position.Z >= p.Z && prediction.Position.Z <= block.Z - block.D - .30f && Room.CanStand(prediction.Position.X, prediction.Position.Z, .31f), "predicted movement respects the same wall as the server");
            float before = prediction.Position.Z;
            local.Forward = -1;
            prediction.Advance(a.State, p, local, .50f, .1f);
            Check(prediction.Position.Z == before, "stale network freezes the predicted view");
            p.X = p.Z = 0;
            p.InputStamp = prediction.Stamp;
            prediction.Accept(a.State, p, local, true);
            Check(Room.Len(prediction.Position.X, prediction.Position.Z) < .01f, "large authoritative correction resets the view");
            p.Hp = 0;
            prediction.Accept(a.State, p, local, true);
            Check(!prediction.Active, "defeat stops local prediction");
            Check(Venue.Footstep(2, 5, 3) == SoundKind.WetStep && Venue.Footstep(2, 0, 5) == SoundKind.Metal && Venue.Footstep(0, 5, 3) == SoundKind.Step, "water, dry concrete and catwalk have matching footsteps");
            Check(!Mix(0, SoundKind.WetStep).SequenceEqual(Mix(0, SoundKind.Step)) && Mix(2, SoundKind.WetStep).Sum() == 0, "splash has a distinct sound and respects hearing loss");
            var bank = new Soundscape();
            p.Hp = 100;
            a.State.Events.Clear();
            a.State.Events.Add(new Cue { Id = 10, Actor = 1, X = 1, Z = 1, Kind = SoundKind.WetStep, Time = a.State.Time });
            bank.Update(a.State, p, 0, 0);
            var buffer = new float[8192];
            bank.Fill(buffer);
            bank.Update(a.State, p, 0, 3);
            bank.Fill(buffer);
            Check(buffer.All(n => n == 0), "muting cuts direct sound and existing room reflections");
            using (var embedded = typeof(DesktopSurface).Assembly.GetManifestResourceStream("Janhyang.Materials"))
                Check(embedded != null && embedded.Length == 2 * 256 * 256, "material atlas embedded in client");
        }

        static void Pump(RoomService service, string label, Func<bool> done, params Session[] clients)
        {
            var watch = Stopwatch.StartNew();
            while (!done() && watch.ElapsedMilliseconds < 6000)
            {
                service.Update(1f / 60);
                foreach (var c in clients)
                    c.Update(1f / 60);
                Thread.Sleep(2);
            }

            Check(done(), label);
        }

        static void PrivateRooms(string capture)
        {
            using (var srv = new RoomService(IPAddress.Loopback, 0))
            using (var ui = new Client(720, 432))
            using (var surf = new DesktopSurface(ui.Scene))
            using (var b = new Session())
            using (var other = new Session())
            using (var unused = new Session())
            {
                var a = ui.Net;
                string endpoint = "tcp://127.0.0.1:" + srv.Port;
                Paint(ui, surf, "", "");
                ui.Click(350, 545);
                Paint(ui, surf, "", "");
                ui.Click(800, 467);
                Paint(ui,surf,"","");
                ui.Click(410,566);
                ui.Append(endpoint);
                Paint(ui, surf, capture, "14-online");
                ui.Click(420, 560);
                Pump(srv, "internet room created", () => a.State != null && a.IsLeader, a);
                ui.Update(1f / 60);
                Paint(ui, surf, capture, "15-private-lobby");
                Check(RoomInvite.Valid(a.Code) && a.LocalId == 0, "online leader occupies a real player seat");
                unused.JoinOnline(endpoint, "AAAAAA" == a.Code ? "BBBBBB" : "AAAAAA", false);
                Pump(srv, "unknown room cleanly rejected", () => unused.RoleNow == Role.Menu && unused.Notice.Contains("코드"), a, unused);
                other.JoinOnline(endpoint, "", true);
                Pump(srv, "two separate rooms", () => other.State != null && srv.Count == 2, a, other);
                b.JoinOnline(endpoint, a.Code, false);
                Pump(srv, "code routes to correct room", () => b.State != null && b.State.Count == 2 && a.State.Count == 2, a, b, other);
                b.Local.LobbyAction = 1;
                for (int i = 0; i < 30; i++)
                {
                    srv.Update(1f / 60);
                    a.Update(1f / 60);
                    b.Update(1f / 60);
                    Thread.Sleep(2);
                }

                Check(a.State.Phase == Phase.Lobby && other.State.Count == 1, "guest cannot start another player's room");
                b.Local.LobbyAction = 0;
                a.Choose(2, Rule.Courier);
                Pump(srv, "online match settings synchronized", () => b.State.Site == 2 && b.State.Rule == Rule.Courier, a, b, other);
                a.Leave();
                Pump(srv, "room leadership transfers", () => b.IsLeader && b.State.Count == 1, b, other);
                a.JoinOnline(endpoint, b.Code, false);
                Pump(srv, "vacated online seat reusable", () => a.State != null && b.State.Count == 2, a, b, other);
                Check(b.Start(), "transferred leader starts");
                Pump(srv, "new leader starts courier", () => a.State.Phase == Phase.Playing && b.State.Phase == Phase.Playing, a, b, other);
                var start = new Point2(a.Me.X, a.Me.Z);
                a.Local.Side = 1;
                a.Update(.016f);
                Fighter camera = a.DisplayState().Fighters[a.LocalId];
                Check(Room.Len(camera.X - start.X, camera.Z - start.Z) > .02f && a.Me.X == start.X && a.Me.Z == start.Z, "guest camera moves on the input frame without changing authority");
                Pump(srv, "server follows predicted movement", () => Room.Len(a.Me.X - start.X, a.Me.Z - start.Z) > .14f && a.Me.InputStamp > 0, a, b, other);
                a.Local.Side = 0;
                for (int i = 0; i < 45; i++)
                {
                    srv.Update(1f / 60);
                    a.Update(1f / 60);
                    b.Update(1f / 60);
                    Thread.Sleep(2);
                }

                camera = a.DisplayState().Fighters[a.LocalId];
                Check(Room.Len(camera.X - a.Me.X, camera.Z - a.Me.Z) < .08f, "release of movement reconciles to the authority");
                b.Local.Decoy++;
                Pump(srv, "remote decoy authoritative", () => a.State.Fighters[b.LocalId].DecoySpent, a, b, other);
                b.Leave();
                a.Leave();
                other.Leave();
                Pump(srv, "empty rooms retired", () => srv.Count == 0, unused);
            }
        }

        static int InternetSeat(string endpoint, string code)
        {
            using (var s = new Session())
            {
                s.JoinOnline(endpoint, code, false);
                bool acted = false;
                var clock = Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < 26000)
                {
                    s.Update(.016f);
                    if (s.State != null && s.State.Phase == Phase.Playing && !acted)
                    {
                        s.Local.Ear = s.LocalId;
                        s.Local.Decoy++;
                        acted = true;
                    }

                    if (acted && s.State != null && s.State.Winner == 0 && s.State.ByGoal)
                        return 0;
                    if (s.RoleNow == Role.Menu)
                        return 2;
                    Thread.Sleep(5);
                }

                return 3;
            }
        }

        static void EncryptedRoom()
        {
            using (var rsa = new RSACng(2048))
            {
                var request = new CertificateRequest("CN=localhost", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using (var temporary = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(2)))
                using (var certificate = new X509Certificate2(temporary.Export(X509ContentType.Pfx)))
                using (var service = new RoomService(IPAddress.Loopback, 0, certificate))
                using (var ordinary = new Session())
                {
                    ordinary.JoinOnline("tls://localhost:" + service.Port, "", true);
                    Pump(service, "normal TLS client declines an untrusted certificate", () => ordinary.RoleNow == Role.Menu && ordinary.Notice.Length > 0, ordinary);
                    string thumbprint = certificate.Thumbprint;
                    var client = Task.Run(delegate
                    {
                        using (var socket = new TcpClient())
                        {
                            socket.Connect(IPAddress.Loopback, service.Port);
                            socket.ReceiveTimeout = socket.SendTimeout = 3500;
                            using (var tls = new SslStream(socket.GetStream(), false, (sender, cert, chain, errors) => cert != null && cert.GetCertHashString() == thumbprint))
                            {
                                tls.AuthenticateAsClient("localhost", null, SslProtocols.Tls12, false);
                                RoomInvite.Request(tls, "");
                                var size = new byte[2];
                                Peer.ReadAll(tls, size, 2);
                                var data = new byte[size[0] + size[1] * 256];
                                Peer.ReadAll(tls, data, data.Length);
                                using (var reader = new BinaryReader(new MemoryStream(data)))
                                    return tls.IsEncrypted && reader.ReadByte() == Wire.Welcome && reader.ReadByte() == Wire.Protocol && reader.ReadByte() == 0 && RoomInvite.Valid(reader.ReadString());
                            }
                        }
                    });
                    Pump(service, "TLS room handshake completes", () => client.IsCompleted);
                    Check(client.Result, "encrypted room returns a six-character invite over TLS");
                }
            }
        }

        static void StandaloneServer()
        {
            var si = new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "잔향 서버.exe"), "--bind 127.0.0.1 --port 0");
            si.UseShellExecute = false;
            si.CreateNoWindow = true;
            si.RedirectStandardInput = true;
            si.RedirectStandardOutput = true;
            using (var server = Process.Start(si))
            using (var local = new Session())
            {
                Process b = null, c = null;
                try
                {
                    var line = server.StandardOutput.ReadLineAsync();
                    Check(line.Wait(5000) && line.Result != null && line.Result.StartsWith("JANHYANG READY "), "standalone server starts");
                    string endpoint = "tcp://127.0.0.1:" + int.Parse(line.Result.Substring(15));
                    local.JoinOnline(endpoint, "", true);
                    Until("standalone room code", () => local.State != null && local.IsLeader, local);
                    var seat = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--online-seat " + endpoint + " " + local.Code);
                    seat.UseShellExecute = false;
                    seat.CreateNoWindow = true;
                    b = Process.Start(seat);
                    c = Process.Start(seat);
                    Until("three outbound clients", () => local.State.Count == 3, local);
                    local.Choose(0,Rule.Control,3);
                    Until("standalone control selected",()=>local.State.Rule==Rule.Control && local.State.Site==0,local);
                    Check(local.Start(), "standalone start");
                    Until("independent internet commands", () => local.State.Phase == Phase.Playing && local.State.Fighters[1].DecoySpent && local.State.Fighters[2].DecoySpent, local);
                    Until("player enters objective on server", delegate
                    {
                        local.Local.Yaw = Room.Angle(-local.Me.X, -local.Me.Z);
                        local.Local.Forward = 1;
                        return Room.Len(local.Me.X, local.Me.Z) < 1.1f;
                    }, local);
                    local.Local.Forward = 0;
                    Until("all independent clients receive server result", () => b.HasExited && c.HasExited, local);
                    Check(b.ExitCode == 0 && c.ExitCode == 0, "server independently adjudicates score");
                }
                finally
                {
                    foreach (var p in new Process[]
                    {
                        b,
                        c
                    }

                    )
                        if (p != null)
                        {
                            if (!p.HasExited)
                            {
                                p.Kill();
                                p.WaitForExit();
                            }

                            p.Dispose();
                        }

                    if (!server.HasExited)
                    {
                        server.StandardInput.WriteLine("quit");
                        server.StandardInput.Flush();
                    }

                    if (!server.WaitForExit(4500))
                    {
                        server.Kill();
                        server.WaitForExit();
                    }
                }

                Check(server.ExitCode == 0, "server graceful shutdown");
            }
        }

        static void ReleaseScreens(string capture)
        {
            using (var game = new Client(720, 432))
            using (var surf = new DesktopSurface(game.Scene))
            {
                Check(typeof(DesktopSurface).Assembly.GetManifestResourceInfo("Janhyang.TitleArt") != null, "art embedded in executable");
                Paint(game, surf, "", "");
                game.Click(150, 545);
                Paint(game,surf,"","");
                game.Click(432,135);
                Paint(game,surf,capture,"19-powers");
                game.Click(805,602);
                for(int i=0;i<144;i++) game.Update(1f/60);
                Check(game.Net.RoleNow==Role.Training && game.Net.State.Lesson==Lesson.PowerLab,"ability guide opens a live practice range");
                game.Home();Paint(game,surf,"","");game.Click(150, 545);
                Paint(game, surf, "", "");
                game.Click(859, 260);
                Paint(game, surf, capture, "12-gallery");
                game.Click(855, 598);
                for (int i = 0; i < 160; i++)
                    game.Update(1f / 60);
                Check(game.Net.State.Site == 1 && game.Net.State.Rule == Rule.Courier, "curated second course starts");
                Paint(game, surf, capture, "13-courier");
                for (int i = 0; i < 60 * 360 && game.Net.State.Phase != Phase.MatchOver; i++)
                    game.Update(1f / 60);
                for (int i = 0; i < 20; i++)
                    game.Update(1f / 60);
                Check(game.Book.Played == 1 && game.Book.Medals[1] >= 1, "completed match recorded once");
                game.Home();
                Paint(game, surf, "", "");
                game.Click(700, 32);
                Paint(game, surf, capture, "16-records");
                game.Click(1030,332);
                Paint(game,surf,capture,"20-analysis");
                Check(game.Book.Analyzed==1 && game.Book.AllStats.SightSeconds[0]>0 && game.Book.FriendAnalyzed==0,"completed match contributes to the correct analysis filter");
                game.Click(955,151);Paint(game,surf,"","");game.Esc();
                game.Esc();
                Paint(game, surf, "", "");
                game.Click(150, 545);
                Paint(game, surf, "", "");
                game.Click(290, 134);
                Paint(game, surf, "", "");
                game.Click(858, 315);
                Paint(game, surf, capture, "17-reservoir");
                game.Click(862, 596);
                for (int i = 0; i < 200; i++)
                    game.Update(1f / 60);
                game.Preferences(true, true, false, 102);
                game.Net.Local.Sight = 3;
                game.Net.Local.Ear = 3;
                game.Update(1f / 60);
                game.RenderWorld();
                Check(game.Scene.Pixels.All(p => (p & 0xFFFFFF) == 0), "new content and captions preserve blackout");
                var samples = new float[1024];
                game.Sound.Fill(samples);
                Check(samples.All(x => x == 0), "title music and courier cannot bleed into silence");
                game.Enter();
                Check(!game.Spectating, "active players cannot switch into a rival's camera");
                game.Net.Me.Hp = 0;
                var rival = game.Net.State.Fighters[1];
                rival.Sight = rival.Ear = 3;
                game.Update(0);
                Paint(game, surf, "", "");
                game.Click(600, 400);
                game.Update(0);
                game.RenderWorld();
                game.Sound.Fill(samples);
                Check(game.Spectating && game.Scene.Pixels.All(pixel => (pixel & 0xFFFFFF) == 0) && samples.All(value => value == 0), "spectator inherits the observed player's blackout and silence");
                var nextRival = game.Net.State.Fighters[2];
                nextRival.Sight = nextRival.Ear = 0;
                Paint(game, surf, "", "");
                game.Click(455, 665);
                game.Update(0);
                Paint(game, surf, capture, "18-spectator");
                Check(game.Spectating && game.Scene.Pixels.Distinct().Count() > 35, "spectator can switch to the other survivor");
                game.Net.State.Phase = Phase.Ready;
                game.Net.Me.Hp = 100;
                game.Update(0);
                Check(!game.Spectating, "new round restores the local viewpoint");
            }
        }

        static void ReleaseChecks(string capture, bool offlineOnly = false)
        {
            Objectives();
            Arenas();
            CareerFiles();
            LocalMotionAndMaterials();
            if (!offlineOnly)
            {
                PrivateRooms(capture);
                EncryptedRoom();
                StandaloneServer();
            }
            ReleaseScreens(capture);
        }
    }
}
