using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Janhyang.Desktop;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static Arena CombatLane(int sight, int counterSight, int counterEar, float otherX = 0)
        {
            var arena = Match(Venue.BellCourt, Rule.Courier, 1, false);
            Step(arena, 143);
            arena.State.Fighters[0].X = 0;
            arena.State.Fighters[0].Z = -4;
            arena.State.Fighters[1].X = otherX;
            arena.State.Fighters[1].Z = 4;
            arena.Set(0, new Command { Sight = sight });
            arena.Set(1, new Command { Sight = counterSight, Ear = counterEar, Yaw = (float)Math.PI });
            Step(arena, 65);
            return arena;
        }

        static RoundState ViaWire(RoundState state)
        {
            using (var r = new BinaryReader(new MemoryStream(Wire.SnapshotOf(state))))
            {
                r.ReadByte();
                return Wire.ReadState(r);
            }
        }

        static void Exchanges()
        {
            var arena = CombatLane(2, 2, 0);
            arena.Set(0, new Command { Sight = 2, Cast = 1 });
            arena.Set(1, new Command { Sight = 2, Cast = 1, Yaw = (float)Math.PI });
            Step(arena, 64);
            var state = arena.State;
            Check(state.Fighters[0].Stats.Clashes == 1 && state.Fighters[1].Stats.Clashes == 1 && state.Flames.Count == 0, "opposite casts cancel exactly once");
            Check(state.Events.Count(e => e.Kind == SoundKind.BoltClash) == 1 && state.Fighters[0].Hp == 100 && state.Fighters[1].Hp == 100, "one spatial clash, no body hit");
            Check(ViaWire(state).Fighters[1].Stats.Clashes == 1 && !Perception.RevealsBody(SoundKind.BoltClash), "clash replicates at the contact, never locates a caster");
            arena = CombatLane(2, 2, 0);
            arena.State.Fighters[2].X = 0;
            arena.State.Fighters[2].Z = 0;
            arena.Set(0, new Command { Sight = 2, Cast = 1 });
            arena.Set(1, new Command { Sight = 2, Cast = 1, Yaw = (float)Math.PI });
            Step(arena, 64);
            Check(!arena.State.Fighters[2].Alive && arena.State.Fighters[0].Stats.Clashes == 0, "a body intercepted both bolts before they could touch");
            arena = CombatLane(2, 2, 0);
            var column = Venue.All[Venue.BellCourt].Cover[2];
            arena.State.Fighters[0].X = arena.State.Fighters[1].X = column.X;
            arena.State.Fighters[0].Z = column.Z - column.D - 1.3f;
            arena.State.Fighters[1].Z = column.Z + column.D + 1.3f;
            arena.Set(0, new Command { Sight = 2, Cast = 1 });
            arena.Set(1, new Command { Sight = 2, Cast = 1, Yaw = (float)Math.PI });
            Step(arena, 64);
            Check(arena.State.Events.Count(e => e.Kind == SoundKind.FireImpact) == 2 && arena.State.Fighters[0].Stats.Clashes == 0 && arena.State.Fighters[1].Hp == 100, "opposite sides of stone cannot produce a clash through a wall");
            arena = CombatLane(2, 2, 0, 1.1f);
            arena.Set(0, new Command { Sight = 2, Cast = 1 });
            arena.Set(1, new Command { Sight = 2, Cast = 1, Yaw = (float)Math.PI });
            Step(arena, 98);
            Check(arena.State.Fighters[0].Stats.Clashes == 0 && arena.State.Fighters[1].Hp == 100, "separate firing lanes miss");
            for (int attempt = 0; attempt < 4; attempt++)
            {
                arena = CombatLane(2, 0, 2);
                state = arena.State;
                var cast = new Command
                {
                    Sight = 2,
                    Cast = 1
                };
                var guard = new Command
                {
                    Ear = 2,
                    Yaw = (float)Math.PI
                };
                if (attempt == 3)
                {
                    state.Fighters[2].X = 2.25f;
                    state.Fighters[2].Z = -.75f;
                    guard.Yaw = Room.Angle(2.25f, -4.2f);
                    arena.Set(1, guard);
                }

                arena.Set(0, cast);
                bool caught = false;
                for (int i = 0; i < 140; i++)
                {
                    var bolt = state.Flames.FirstOrDefault();
                    if (bolt != null && !bolt.Returned && bolt.Z > state.Fighters[1].Z - 1.8f)
                    {
                        guard.Guard = 1;
                        arena.Set(1, guard);
                    }

                    if (!caught && bolt != null && bolt.Returned)
                    {
                        caught = true;
                        var replica = ViaWire(state);
                        Check(replica.Flames.Count == 1 && replica.Flames[0].Returned && replica.Flames[0].Owner == 1 && replica.Flames[0].VZ < 0, "return changes owner, direction and peer appearance");
                        Check(state.Fighters[1].SightPower == 0 && state.Events.Any(e => e.Kind == SoundKind.WindReturn), "a sighted swordsman returns a bolt");
                        var view = replica.ForDisplay();
                        view.Flames[0].X += 2;
                        Check(replica.Flames[0].Id == bolt.Id && replica.Flames[0].X == bolt.X, "smoothing uses a stable projectile id and leaves simulation coordinates intact");
                        if (attempt == 1)
                        {
                            guard.Ear = 1;
                            arena.Set(1, guard);
                        }
                    }

                    if (attempt == 2 && bolt != null && bolt.Returned && bolt.Z < state.Fighters[0].Z + 1.8f)
                    {
                        cast.Guard = 1;
                        arena.Set(0, cast);
                    }

                    Step(arena, 1);
                }

                Check(caught && state.Fighters[1].Hp == 100 && state.Fighters[1].Stats.Returns == 1 && state.Fighters[0].Stats.Casts[2] == 1, "original cast and return are separate");
                if (attempt == 0)
                    Check(state.Fighters[0].Hp <= 100 - Powers.FireDamage[2] && state.Fighters[1].Stats.ReturnHits == 1 && state.Fighters[1].Stats.Contacts[2] == 0, "returned fire deals the original damage and counts as a returned hit");
                else if (attempt == 1)
                    Check(state.Fighters[0].Hp == 100 && state.Flames.Count == 0, "restoring hearing interrupts a returned shot");
                else if (attempt == 2)
                    Check(state.Fighters[0].Hp == 100 && state.Fighters[0].Parries == 1 && state.Fighters[0].Stats.Returns == 0, "a returned projectile can be stopped once more");
                else
                    Check(state.Fighters[2].Hp <= 100 - Powers.FireDamage[2] && state.Fighters[0].Hp == 100 && state.Fighters[1].Stats.ReturnHits == 1, "the defender aims the return at a third player");
            }

            arena = CombatLane(3, 0, 0, 1.2f);
            state = arena.State;
            state.Fighters[1].Z = .3f;
            var manual = new Command
            {
                Sight = 3,
                Cast = 1
            };
            arena.Set(0, manual);
            bool pulsed = false, sawBurst = false;
            bool tapped = false;
            var scene = new Scene(320, 192);
            for (int i = 0; i < 115; i++)
            {
                if (!tapped && state.Flames.Any(b => b.Z > -.25f))
                {
                    manual.Cast++;
                    arena.Set(0, manual);
                    tapped = true;
                }

                Step(arena, 1);
                pulsed |= state.Events.Any(e => e.Kind == SoundKind.EmberBeat);
                if (!sawBurst && state.Events.Any(e => e.Kind == SoundKind.Airburst))
                {
                    scene.Game(state, state.Fighters[0], 0, 0, 3, 3);
                    Check(scene.Pixels.All(pixel => (pixel & 0xffffff) == 0) && !Perception.Audible(3, SoundKind.Airburst, 1), "double sacrifice hides the live explosion and mutes its impact");
                    sawBurst = true;
                }
            }

            Check(tapped && pulsed && !Perception.RevealsBody(SoundKind.EmberBeat), "the traveling stage-three round has a positional pulse");
            Check(state.Fighters[0].Stats.Airbursts == 1 && state.Fighters[0].Stats.Casts[3] == 1 && state.Fighters[0].Stats.Contacts[3] == 1 && state.Fighters[1].Hp > 20 && state.Fighters[1].Hp < 80, "a second cast bursts in midair and damages the off-axis opponent");
            Check(sawBurst && !Perception.Audible(3, SoundKind.EmberBeat, 1), "the pulse cannot bypass muted hearing");
            var m = new MatchRecord
            {
                Id = Guid.NewGuid(),
                Time = 10,
                Site = 3,
                Trial = -1,
                Stats = new SenseStats()
            };
            m.Stats.Blocks = 3;
            m.Stats.Returns = 2;
            Check(MatchRecord.Decode(m.Encode()).Stats.Returns == 2, "extended records round-trip");
            string[] parts = m.Encode().Split('|');
            parts[13] = Convert.ToBase64String(Convert.FromBase64String(parts[13]).Take(112).ToArray());
            var previous = MatchRecord.Decode(string.Join("|", parts));
            Check(previous != null && previous.Stats.Blocks == 3 && previous.Stats.Returns == 0, "an original RC2 record still imports");
        }

        static void CourtMenu(string capture)
        {
            using (var game = new Client(720, 432))
            using (var surface = new DesktopSurface(game.Scene))
            {
                Paint(game, surface, "", "");
                game.Click(150, 545);
                Paint(game, surface, "", "");
                game.Click(780, 134);
                Check(game.Screen == ScreenId.Play && game.Net.State.Lesson == Lesson.Reflection, "solo page opens the return drill");
                for (int i = 0; i < 150; i++)
                    game.Update(1f / 60);
                game.Ability(1, false);
                game.Ability(1, false);
                bool seen = false;
                for (int i = 0; i < 900 && game.Net.State.Phase != Phase.MatchOver; i++)
                {
                    var s = game.Net.State;
                    var b = s.Flames.FirstOrDefault();
                    if (b != null && !b.Returned && b.Z - game.Net.Me.Z < 1.8f && b.Z > game.Net.Me.Z)
                        game.Guard();
                    if (!seen && b != null && b.Returned)
                    {
                        seen = true;
                        Paint(game, surface, capture, "14-wind-return");
                    }

                    game.Update(1f / 60);
                }

                Check(seen && game.Net.State.Lesson == Lesson.ReflectionComplete && game.Net.Me.Stats.ReturnHits == 1, "a reflected hit finishes the interactive lesson");
                Paint(game, surface, capture, "15-court-lesson");
                game.Click(710, 483);
                Check(game.Net.State.Site == Venue.BellCourt && game.Net.State.Count == 2 && game.Net.State.TargetScore == 5 && game.Net.State.Difficulty == 2, "result opens a five-point expert duel with one opponent");
                for (int i = 0; i < 163; i++)
                    game.Update(1f / 60);
                Paint(game, surface, capture, "16-court-duel");
                var timer = Stopwatch.StartNew();
                for (int i = 0; i < 30; i++)
                    game.RenderWorld();
                Console.WriteLine("Bell Court 720x432 mean {0:0.0} ms", timer.Elapsed.TotalMilliseconds / 30);
            }
        }
    }
}
