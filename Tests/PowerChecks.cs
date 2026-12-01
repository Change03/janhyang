using System;
using System.Linq;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static void PowerInteractions()
        {
            var dive = Duel();
            var command = new Command
            {
                Ear = 3,
                Pitch = -.32f
            };
            dive.Set(0, command);
            Step(dive, 63);
            command.Wing++;
            dive.Set(0, command);
            Step(dive, 22);
            command.Trigger++;
            dive.Set(0, command);
            Step(dive, 1);
            Check(dive.State.Fighters[0].Windup == Strike.Dive, "aiming down in flight commits a diving slash");
            Step(dive, 16);
            Check(dive.State.Fighters[1].Hp < 50 && dive.State.Fighters[0].WingTier == 0, "diving slash spends flight and lands a heavy blow");
            var cover = Venue.All[1].Cover[4];
            Check(!Room.CanStand(cover.X, cover.Z, .31f, 1, 1.5f) && Room.CanStand(cover.X, cover.Z, .31f, 1, 2.75f), "only a high enough flyer clears the cover");
            var roof = Match(1, Rule.Courier, 1, false);
            Step(roof, 142);
            var carrier = roof.State.Fighters[0];
            carrier.X = cover.X;
            carrier.Z = cover.Z;
            carrier.Altitude = 2.7f;
            Step(roof, 20);
            Check(Math.Abs(carrier.Altitude - cover.H) < .02f, "a flyer lands on the actual roof");
            roof.State.Carrier = 0;
            roof.Remove(0);
            Check(Room.CanStand(roof.State.CoreX, roof.State.CoreZ, .31f, 1), "a core dropped from a roof remains reachable");
            var wall = Duel();
            var p = wall.State.Fighters[0];
            var q = wall.State.Fighters[1];
            var pillar = Venue.All[0].Cover[0];
            p.X = q.X = pillar.X;
            p.Z = pillar.Z - pillar.D - 1.2f;
            q.Z = pillar.Z + pillar.D + .35f;
            command = new Command
            {
                Sight = 3
            };
            wall.Set(0, command);
            Step(wall, 63);
            command.Cast++;
            wall.Set(0, command);
            Step(wall, 45);
            Check(q.Hp == 100 && wall.State.Events.Any(v => v.Kind == SoundKind.FireImpact), "solid cover also blocks explosion damage behind it");
            var parry = Duel();
            p = parry.State.Fighters[0];
            q = parry.State.Fighters[1];
            p.Z = -7;
            q.Z = -1;
            command = new Command
            {
                Sight = 2
            };
            parry.Set(0, command);
            Step(parry, 63);
            command.Cast++;
            parry.Set(0, command);
            for (int i = 0; i < 63; i++)
            {
                if (parry.State.Flames.Any(b => b.Z > q.Z - 2.1f))
                    parry.Set(1, new Command { Yaw = (float)Math.PI, Guard = 1 });
                Step(parry, 1);
            }

            Check(q.Hp == 100 && q.Parries == 1 && p.Stats.Casts[2] == 1 && p.Stats.Contacts[2] == 0, "well-timed guard neutralizes a flying fireball");
            var round = Match(0, Rule.Control, 1, false);
            round.State.Phase = Phase.Lobby;
            round.Configure(1, Rule.Control, 1, 7);
            round.Start();
            Step(round, 145);
            round.State.Fighters[0].X = round.State.Fighters[0].Z = 0;
            Step(round, 200);
            Check(round.State.Control == 0 && round.State.TargetScore == 7, "long-match objective stays closed for the opening five seconds");
            using (var reader = new System.IO.BinaryReader(new System.IO.MemoryStream(Wire.SnapshotOf(dive.State))))
            {
                reader.ReadByte();
                var copy = Wire.ReadState(reader);
                Check(copy.Fighters[0].Stats.Flights[3] == 1 && copy.Fighters[0].LastStrike == Strike.Dive, "replicated aerial attack and stage statistics");
            }
        }

        static void PowerChecks()
        {
            PowerInteractions();
            for (int tier = 1; tier <= 3; tier++)
            {
                var a = Duel();
                var p = a.State.Fighters[0];
                var q = a.State.Fighters[1];
                p.Z = tier == 1 ? -5 : -7;
                q.Z = tier == 1 ? -2 : 1;
                var c = new Command
                {
                    Sight = tier
                };
                a.Set(0, c);
                int warmFrames=(int)Math.Ceiling(Powers.Attune(tier)*60);
                Step(a, warmFrames-1);
                Check(p.SightPower == 0, "sight commitment precedes powers " + tier);
                Step(a, 3);
                c.Cast++;
                a.Set(0, c);
                Step(a, 1);
                Check(p.Windup == Strike.Flame && p.CastTier == tier, "tiered windup " + tier);
                Step(a, tier == 1 ? 28 : 90);
                Check(q.Hp <= 100 - Powers.FireDamage[tier] && p.Stats.Casts[tier] == 1 && p.Stats.Contacts[tier] == 1 && p.Stats.FireDamage >= Powers.FireDamage[tier], "flame damage and credit " + tier);
                a = Duel();
                p = a.State.Fighters[0];
                c = new Command
                {
                    Ear = tier
                };
                a.Set(0, c);
                Step(a, 62);
                c.Wing++;
                c.Pitch = .75f;
                a.Set(0, c);
                Step(a, 22);
                float previous = p.Z;
                Check(p.Altitude > (tier == 1 ? .8f : 1.05f) && p.Stats.Flights[tier] == 1, "launch height " + tier);
                c.Forward = 1;
                a.Set(0, c);
                Step(a, 24);
                Check(p.Z > previous + .45f, "horizontal flight control " + tier);
                if (tier == 3)
                {
                    Check(p.Altitude > 2.5f, "free-flight climb");
                    float highAlt = p.Altitude;
                    c.Pitch = -.8f;
                    c.Forward = 0;
                    a.Set(0, c);
                    Step(a, 24);
                    Check(p.Altitude < highAlt - .4f, "free-flight descent");
                }

                c.Ear = 0;
                a.Set(0, c);
                Step(a, 45);
                Check(p.Altitude == 0 && p.WingTier == 0, "restore hearing lands " + tier);
            }

            var cancel = Duel();
            var flame = new Command
            {
                Sight = 3
            };
            cancel.Set(0, flame);
            Step(cancel, 63);
            flame.Cast++;
            cancel.Set(0, flame);
            Step(cancel, 13);
            flame.Sight = 0;
            cancel.Set(0, flame);
            Step(cancel, 40);
            Check(cancel.State.Fighters[1].Hp == 100 && cancel.State.Flames.Count == 0, "restoring sight cancels cast");
            var block = Duel();
            block.Set(1, new Command { Block = true, Yaw = (float)Math.PI });
            block.Set(0, new Command { Trigger = 1 });
            Step(block, 25);
            var defender = block.State.Fighters[1];
            Check(defender.Hp == 100 - (int)Math.Ceiling(Powers.BladeDamage(1)*.28f) && defender.Poise < 100 && defender.Stats.Blocks == 1, "held guard absorbs frontal strike");
            defender.Poise = 3;
            block.Set(0, new Command { Fire = true });
            Step(block, 55);
            Check(defender.Stats.Breaks == 1 && defender.BrokenUntil > block.State.Time && block.State.Events.Any(c => c.Kind == SoundKind.Shatter), "heavy pressure breaks guard");
            var counter = Duel();
            counter.Set(0, new Command { Trigger = 1 });
            Step(counter, 10);
            counter.Set(1, new Command { Guard = 1, Yaw = (float)Math.PI });
            Step(counter, 15);
            counter.Set(1, new Command { Guard = 1, Trigger = 1, Yaw = (float)Math.PI });
            Step(counter, 15);
            Check(counter.State.Fighters[0].Hp == 38 && counter.State.Fighters[1].Stats.Counters == 1, "perfect parry riposte");
            var blast = Ready(3);
            blast.State.Fighters[0].X = blast.State.Fighters[1].X = 0;
            blast.State.Fighters[0].Z = -6;
            blast.State.Fighters[1].Z = -2;
            blast.State.Fighters[2].X = 1.45f;
            blast.State.Fighters[2].Z = -2;
            var full = new Command
            {
                Sight = 3
            };
            blast.Set(0, full);
            Step(blast, 63);
            full.Cast++;
            blast.Set(0, full);
            Step(blast, 65);
            Check(blast.State.Fighters[1].Hp <= 100 - Powers.FireDamage[3] && blast.State.Fighters[2].Hp < 100 && blast.State.Fighters[0].Stats.Contacts[3] == 1, "explosion reaches second target, counts once");
            var airborne = Duel();
            var flyer = airborne.State.Fighters[1];
            flyer.Z = 1.6f;
            var fly = new Command
            {
                Ear = 3,
                Pitch = 1
            };
            airborne.Set(1, fly);
            Step(airborne, 63);
            fly.Wing++;
            airborne.Set(1, fly);
            Step(airborne, 45);
            airborne.Set(0, new Command { Weapon = 1, Trigger = 1 });
            Step(airborne, 28);
            Check(flyer.Hp == 100 && flyer.Altitude > 2 && airborne.State.Controller < 0, "horizontal shot misses high flyer; air cannot hold objective");
            var elevated = Duel();
            flyer = elevated.State.Fighters[1];
            flyer.Z = -.3f;
            fly = new Command
            {
                Ear = 3,
                Pitch = 1
            };
            elevated.Set(1, fly);
            Step(elevated, 63);
            fly.Wing++;
            elevated.Set(1, fly);
            Step(elevated, 55);
            fly.Pitch = 0;
            elevated.Set(1, fly);
            float aimPitch = (float)Math.Atan2(flyer.Altitude + .95f - 1.55f, flyer.Z - elevated.State.Fighters[0].Z);
            elevated.Set(0, new Command { Weapon = 1, Trigger = 1, Pitch = aimPitch });
            Step(elevated, 28);
            Check(flyer.Hp < 100, "upward shot connects with flying opponent");
            var lab = new Arena();
            lab.Add(0, false);
            lab.StartTraining(true);
            Step(lab, 142);
            lab.State.Fighters[1].Hp = 1;
            Step(lab, 112);
            Check(lab.State.Lesson == Lesson.PowerLab && lab.State.Fighters[1].Hp == 100 && lab.State.Phase == Phase.Playing, "practice target recovers");
            var record = new MatchRecord
            {
                Id = Guid.NewGuid(),
                Trial = -1,
                Score = 7,
                Stats = new SenseStats()
            };
            record.Stats.Add(blast.State.Fighters[0].Stats);
            Check(MatchRecord.Decode(record.Encode()).Stats.Contacts[3] == 1, "per-tier record survives reload");
            record.Stats = null;
            Check(MatchRecord.Decode(record.Encode()).Stats == null, "old records remain readable");
            using (var client = new Client(320, 192))
            {
                client.PowerLab();
                client.Update(1f / 60);
                float angle = client.Net.Local.Yaw;
                client.AimMouse(.265f, 0);
                Check(client.Sensitivity == 3 && Math.Abs(Room.Wrap(client.Net.Local.Yaw - angle) - .265f * .318f) < .0002, "default mouse rotation per 100 counts");
            }
        }
    }
}
