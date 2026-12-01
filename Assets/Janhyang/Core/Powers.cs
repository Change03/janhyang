using System;
using System.IO;

namespace Janhyang
{
    public sealed class SenseStats
    {
        public readonly float[] SightSeconds = new float[4], EarSeconds = new float[4];
        public readonly int[] Damage = new int[4], Casts = new int[4], Contacts = new int[4], Flights = new int[4];
        public int FireDamage, Blocks, Breaks, Counters;
        public int Returns, ReturnHits, Clashes, Airbursts;
        public int WallKicks, AirCuts, WindHits, FireJumps, Shoves, Whiffs, Links;
        public void Add(SenseStats b)
        {
            for (int i = 0; i < 4; i++)
            {
                SightSeconds[i] += b.SightSeconds[i];
                EarSeconds[i] += b.EarSeconds[i];
                Damage[i] += b.Damage[i];
                Casts[i] += b.Casts[i];
                Contacts[i] += b.Contacts[i];
                Flights[i] += b.Flights[i];
            }

            FireDamage += b.FireDamage;
            Blocks += b.Blocks;
            Breaks += b.Breaks;
            Counters += b.Counters;
            Returns += b.Returns; ReturnHits += b.ReturnHits; Clashes += b.Clashes; Airbursts += b.Airbursts;
            WallKicks+=b.WallKicks; AirCuts+=b.AirCuts; WindHits+=b.WindHits; FireJumps+=b.FireJumps;
            Shoves+=b.Shoves; Whiffs+=b.Whiffs; Links+=b.Links;
        }

        public void Write(BinaryWriter w)
        {
            for (int i = 0; i < 4; i++)
            {
                w.Write(SightSeconds[i]);
                w.Write(EarSeconds[i]);
                w.Write(Damage[i]);
                w.Write(Casts[i]);
                w.Write(Contacts[i]);
                w.Write(Flights[i]);
            }

            w.Write(FireDamage);
            w.Write(Blocks);
            w.Write(Breaks);
            w.Write(Counters);
            w.Write(Returns); w.Write(ReturnHits); w.Write(Clashes); w.Write(Airbursts);
            w.Write(WallKicks); w.Write(AirCuts); w.Write(WindHits); w.Write(FireJumps); w.Write(Shoves); w.Write(Whiffs); w.Write(Links);
        }

        public static SenseStats Read(BinaryReader r,bool detailed = true,bool movement=true)
        {
            var s = new SenseStats();
            for (int i = 0; i < 4; i++)
            {
                s.SightSeconds[i] = r.ReadSingle();
                s.EarSeconds[i] = r.ReadSingle();
                s.Damage[i] = r.ReadInt32();
                s.Casts[i] = r.ReadInt32();
                s.Contacts[i] = r.ReadInt32();
                s.Flights[i] = r.ReadInt32();
                if (!Room.Finite(s.SightSeconds[i]) || !Room.Finite(s.EarSeconds[i]) || s.SightSeconds[i] < 0 || s.EarSeconds[i] < 0 || s.Damage[i] < 0 || s.Casts[i] < 0 || s.Contacts[i] < 0 || s.Flights[i] < 0)
                    throw new InvalidDataException();
            }

            s.FireDamage = r.ReadInt32();
            s.Blocks = r.ReadInt32();
            s.Breaks = r.ReadInt32();
            s.Counters = r.ReadInt32();
            if (s.FireDamage < 0 || s.Blocks < 0 || s.Breaks < 0 || s.Counters < 0)
                throw new InvalidDataException();
            if(detailed)
            {
                s.Returns=r.ReadInt32(); s.ReturnHits=r.ReadInt32(); s.Clashes=r.ReadInt32(); s.Airbursts=r.ReadInt32();
                if(s.Returns<0 || s.ReturnHits<0 || s.Clashes<0 || s.Airbursts<0) throw new InvalidDataException();
            }
            if(movement && detailed)
            {
                s.WallKicks=r.ReadInt32(); s.AirCuts=r.ReadInt32(); s.WindHits=r.ReadInt32(); s.FireJumps=r.ReadInt32();
                s.Shoves=r.ReadInt32(); s.Whiffs=r.ReadInt32(); s.Links=r.ReadInt32();
                if(s.WallKicks<0 || s.AirCuts<0 || s.WindHits<0 || s.FireJumps<0 || s.Shoves<0 || s.Whiffs<0 || s.Links<0) throw new InvalidDataException();
            }
            return s;
        }
    }

    public sealed class Fireball
    {
        public int Id, Owner, Tier;
        public bool Returned;
        internal bool BurstRequested;
        internal float NextBeat;
        public float X, Y, Z, VX, VY, VZ, Left;
        internal Fireball ForDisplay() { return (Fireball)MemberwiseClone(); }
    }

    public static class Powers
    {
        public static readonly string[] FlameNames =
        {
            "잠김",
            "불꽃 분사",
            "화염탄",
            "태양 폭발탄"
        };
        public static readonly string[] WingNames =
        {
            "잠김",
            "질풍 도약",
            "질풍 활공",
            "천공 비행"
        };
        public static readonly float[] AirTime =
        {
            0,
            .90f,
            2.20f,
            3.80f
        };
        public static readonly float[] WingDelay =
        {
            0,
            2.6f,
            3.8f,
            4.8f
        };
        public static readonly float[] FireDelay =
        {
            0,
            1.60f,
            2.35f,
            3.30f
        };
        public static readonly int[] FireDamage =
        {
            0,
            42,
            62,
            92
        };
        public static readonly float[] Range =
        {
            0,
            4.8f,
            14f,
            18.5f
        };
        public static readonly float[] SightDamageMult =
        {
            1.00f,
            1.25f,
            1.50f,
            1.85f
        };
        public static int BladeDamage(int hit) { return hit == 3 ? 36 : hit == 2 ? 27 : 22; }
        public static float Attune(int tier, Fighter p = null)
        {
            float baseTime = tier == 1 ? .18f : tier == 2 ? .42f : .72f;
            return Relics.Has(p, RelicId.SharpAttune) ? baseTime * .65f : baseTime;
        }

        public static float Charge(int tier)
        {
            return tier == 1 ? .15f : .22f + .03f * tier;
        }

        public static float BoltSpeed(int tier, Fighter p = null)
        {
            float baseSpeed = tier == 2 ? 15.5f : 14.0f;
            return Relics.Has(p, RelicId.SolarCore) ? baseSpeed * 1.25f : baseSpeed;
        }

        public static string FlameName(int tier)
        {
            switch (tier)
            {
                case 1: return Loc.T("불꽃 분사", "Flame Jet");
                case 2: return Loc.T("화염탄", "Fireball");
                case 3: return Loc.T("태양 폭발탄", "Solar Nova");
                default: return Loc.T("잠김", "Locked");
            }
        }
        public static string WingName(int tier)
        {
            switch (tier)
            {
                case 1: return Loc.T("질풍 도약", "Gale Leap");
                case 2: return Loc.T("질풍 활공", "Wind Glide");
                case 3: return Loc.T("천공 비행", "Sky Flight");
                default: return Loc.T("잠김", "Locked");
            }
        }
        public static float AirDuration(int tier, Fighter p = null, float metaMult = 1f)
        {
            return AirTime[tier] * (Relics.Has(p, RelicId.SkyFeather) ? 1.40f : 1f) * metaMult;
        }

        public static float WingCooldown(int tier, Fighter p = null, float metaMult = 1f)
        {
            return WingDelay[tier] * (Relics.Has(p, RelicId.SkyFeather) ? .75f : 1f) * metaMult;
        }

        public static float FireCooldown(int tier, Fighter p = null)
        {
            return FireDelay[tier] * (Relics.Has(p, RelicId.SharpAttune) ? .80f : 1f);
        }

        public static float Travel(Fighter p, bool quiet, float time)
        {
            float speed = Motion.Speed(quiet, p.EarPower, p.Windup != Strike.None || time < p.GuardUntil || p.Blocking);
            if(time<p.WhiffUntil) speed*=.58f;
            if (time < p.BrokenUntil)
                return speed * .42f;
            float airBoost = p.WingTier == 0 ? 1f : (1 + .14f * p.WingTier) * (Relics.Has(p, RelicId.SkyFeather) ? 1.15f : 1f);
            return speed * airBoost;
        }

        public static float Obstacle(float x, float y, float z, float dx, float dy, float dz, float maximum, int site)
        {
            float a = dx * dx + dz * dz, projection = x * dx + z * dz;
            float result = a < .00001f ? maximum : Math.Min(maximum, (-projection + (float)Math.Sqrt(Math.Max(0, projection * projection + a * (Venue.RadiusOf(site) * Venue.RadiusOf(site) - x * x - z * z)))) / a);
            if (dy > .0001f && site<Venue.BellCourt)
                result = Math.Min(result, (5.70f - y) / dy);
            if (dy < -.0001f)
                result = Math.Min(result, (.025f - y) / dy);
            foreach (var b in Venue.All[site].Cover)
            {
                float lo = 0, hi = result;
                if (!Room.Slab(x, dx, b.X - b.W, b.X + b.W, ref lo, ref hi) || !Room.Slab(z, dz, b.Z - b.D, b.Z + b.D, ref lo, ref hi) || !Room.Slab(y, dy, 0, b.H, ref lo, ref hi))
                    continue;
                if (site == 2)
                {
                    float ox = (x - b.X) / b.W, oz = (z - b.Z) / b.D, vx = dx / b.W, vz = dz / b.D;
                    if (!Room.Slab(ox + oz, vx + vz, -1.4143f, 1.4143f, ref lo, ref hi) || !Room.Slab(ox - oz, vx - vz, -1.4143f, 1.4143f, ref lo, ref hi))
                        continue;
                }

                result = Math.Min(result, lo);
            }

            return Math.Max(0, result);
        }
    }

    public partial class Arena
    {
        readonly int[] lastCast = new int[3];
        readonly int[, ] flameHits = new int[3, 3];
        void UpdatePowers(Fighter p, Command c, float dt)
        {
            p.Stats.SightSeconds[p.SightPower] += dt;
            p.Stats.EarSeconds[p.EarPower] += dt;
            p.Blocking = c.Block && p.Weapon == 0 && p.Windup == Strike.None && State.Time >= p.BrokenUntil && State.Time >= p.DashUntil;
            if (!p.Blocking && State.Time > p.BrokenUntil && State.Time - p.LastHit > .9f)
                p.Poise = Math.Min(Relics.Has(p, RelicId.IronPoise) ? 150 : 100, p.Poise + 26 * dt);
            bool launch=false;
            float airDurMult = p.Bot ? 1f : (Meta.AirDurMult > 0 ? Meta.AirDurMult : 1f);
            float airCdMult = p.Bot ? 1f : (Meta.AirCdMult > 0 ? Meta.AirCdMult : 1f);
            SoundKind? action=Parkour.VerticalStep(p,c,State.Time,dt,State.Site,out launch,airDurMult,airCdMult);
            if(launch)
            {
                p.Stats.Flights[p.WingTier]++;
                if(!p.Bot && p.WingTier>=2) AwardStyle(p, 70 + 25 * p.WingTier, p.WingTier == 3 ? "천공 비상" : "질풍 활공", 0x7DE2D1);
            }
            if(action==SoundKind.WallKick)
            {
                p.Stats.WallKicks++;
                if(!p.Bot) AwardStyle(p, 85, "벽차기", 0x9BE5D3);
            }
            if(action==SoundKind.AirCut)
            {
                p.Stats.AirCuts++;
                if(!p.Bot) AwardStyle(p, 95, "질풍 급선회", 0x86F0DF);
            }
            if(action==SoundKind.Land && Relics.Has(p, RelicId.WindShield))
            {
                // 질풍 갑옷 각인: 착지 시 주변 4.2m 적에게 돌풍 넉백 충격파
                Emit(p, SoundKind.Shockwave, p.X, p.Z, p.Altitude + .3f);
                foreach (var q in State.Fighters)
                    if (q != null && q != p && q.Alive && Room.Len(q.X - p.X, q.Z - p.Z) < 4.2f)
                        QueuePush(p, q, 14f, true);
            }
            if(action.HasValue) Emit(p,action.Value,p.X,p.Z,p.Altitude+.14f,
                action.Value==SoundKind.AirCut ? Room.Angle(p.AirX,p.AirZ) : action.Value==SoundKind.WallKick ? Room.Angle(p.PushX,p.PushZ) : p.Yaw);
        }

        int GuardDamage(Fighter defender, float x, float z, int raw, bool heavy)
        {
            if (!defender.Blocking || Math.Abs(Room.Wrap(Room.Angle(x - defender.X, z - defender.Z) - defender.Yaw)) > 1.05f)
                return raw;
            float poiseMult = (heavy ? 1.65f : .88f) * (Relics.Has(defender, RelicId.IronPoise) ? .60f : 1f);
            defender.Poise = Math.Max(0, defender.Poise - raw * poiseMult);
            defender.Stats.Blocks++;
            if (defender.Poise <= 0)
            {
                defender.Blocking = false;
                defender.BrokenUntil = State.Time + .95f;
                defender.Stats.Breaks++;
                Emit(defender, SoundKind.Shatter, defender.X, defender.Z);
                AddDamageNote(defender.X, defender.Altitude + 1.95f, defender.Z, (int)Math.Ceiling(raw * .75f), 0xFFAE68, "방어 붕괴!");
                return (int)Math.Ceiling(raw * .75f);
            }

            Emit(defender, SoundKind.Shield, defender.X, defender.Z);
            return Math.Max(1, (int)Math.Ceiling(raw * (Relics.Has(defender, RelicId.IronPoise) ? .20f : .28f)));
        }

        void BeginFlame(Fighter p)
        {
            p.CastTier = p.SightPower;
            p.Windup = Strike.Flame;
            p.StrikeAt = State.Time + Powers.Charge(p.CastTier);
            p.StrikeYaw = p.Yaw;
            p.StrikePitch = p.Pitch;
            p.FlameReady = State.Time + Powers.FireCooldown(p.CastTier, p);
            Emit(p, SoundKind.Kindle, p.X, p.Z);
        }

        void ReleaseFlame(Fighter p)
        {
            int tier = p.CastTier;
            p.Windup = Strike.None;
            p.LastStrike = Strike.Flame;
            p.LastAttack = State.Time;
            p.NextAttack = State.Time + .30f;
            if (tier == 0)
                return;
            p.Stats.Casts[tier]++;
            float yaw = p.StrikeYaw, pitch = p.StrikePitch, dx = Room.Sin(yaw) * Room.Cos(pitch), dz = Room.Cos(yaw) * Room.Cos(pitch), dy = Room.Sin(pitch), eye = p.Altitude + 1.38f;
            var cue = Emit(p, SoundKind.FireCast, p.X, p.Z, eye, yaw);
            cue.Variant = tier;
            float length = Powers.Obstacle(p.X, eye, p.Z, dx, dy, dz, Powers.Range[tier], State.Site);
            cue.EndX = p.X + dx * length;
            cue.EndY = eye + dy * length;
            cue.EndZ = p.Z + dz * length;
            if (tier > 1)
            {
                float speed = Powers.BoltSpeed(tier, p);
                State.Flames.Add(new Fireball { Id=cue.Id, Owner = p.Id, Tier = tier, X = p.X, Y = eye, Z = p.Z, VX = dx * speed, VY = dy * speed, VZ = dz * speed, Left = Powers.Range[tier] });
                return;
            }

            float surface=Math.Max(.025f,Room.Support(cue.EndX,cue.EndZ,0,State.Site));
            if(pitch<-.58f && Math.Abs(cue.EndY-surface)<.12f && length<2.85f && p.Altitude-Room.Support(p.X,p.Z,.31f,State.Site)<1.15f)
            {
                p.WingTier=0;p.WingUntil=State.Time;p.Vertical=11.4f;p.LastGround=-10;
                p.Stats.FireJumps++;
                Emit(p,SoundKind.FireJet,cue.EndX,cue.EndZ,cue.EndY);
                if(!p.Bot) AwardStyle(p, 140, "불꽃 도약", 0xFF9C59);
            }
            bool hit = false;
            float rawDmgF = Powers.FireDamage[1] * (p.Bot ? 1f : Meta.FireMult);
            if (Relics.Has(p, RelicId.EmberBlade)) rawDmgF *= 1.30f;
            if (p.WingTier > 0) rawDmgF *= 1.20f;
            int rawDmg = (int)Math.Ceiling(rawDmgF);
            foreach (var q in State.Fighters)
            {
                if (q == null || !q.Alive || q == p)
                    continue;
                float x = q.X - p.X, z = q.Z - p.Z, h = q.Altitude + 1.03f - eye, d = (float)Math.Sqrt(x * x + z * z + h * h);
                if (d < .01f || d > Powers.Range[1] || (x * dx + z * dz + h * dy) / d < .80f || Powers.Obstacle(p.X, eye, p.Z, x / d, h / d, z / d, d, State.Site) < d - .09f)
                    continue;
                bool braced=q.Blocking && Math.Abs(Room.Wrap(Room.Angle(p.X-q.X,p.Z-q.Z)-q.Yaw))<1.05f;
                if(FlameHit(p,q,1,p.X,p.Z,rawDmg))
                {
                    hit=true;QueuePush(p,q,braced ? 2.8f : 18.0f,!braced);
                    if(!braced) p.Stats.Shoves++;
                }
            }

            if (hit)
            {
                p.Stats.Contacts[tier]++;
                if(!p.Bot) AwardStyle(p, p.WingTier > 0 ? 190 : 120, p.WingTier > 0 ? "천공 화염 분사" : "불꽃 분사", 0xFF8C4B);
            }
        }

        bool FlameHit(Fighter p, Fighter q, int tier, float sourceX, float sourceZ, int raw)
        {
            float offset = Math.Abs(Room.Wrap(Room.Angle(sourceX - q.X, sourceZ - q.Z) - q.Yaw));
            if (q.GuardUntil > State.Time && offset < 1.05f)
            {
                q.Parries++;
                q.LastParry = State.Time;
                q.CounterUntil = State.Time + 1.15f;
                if (Relics.Has(q, RelicId.GaleRiposte)) q.Hp = Math.Min(q.MaxHp, q.Hp + 18);
                Emit(q, SoundKind.Parry, q.X, q.Z);
                if (!q.Bot) AwardStyle(q, 210, "화염 받아치기", 0x9BEFE2);
                return false;
            }

            int damage = GuardDamage(q, sourceX, sourceZ, raw, tier >= 2);
            if (damage < raw && tier >= 2)
                damage = Math.Max(damage, (int)Math.Ceiling(raw * (tier == 3 ? .75f : .65f)));
            hits[p.Id, q.Id] += damage;
            flameHits[p.Id, q.Id] += damage;
            ApplyBurn(p, q, tier);
            return true;
        }

    }
}
