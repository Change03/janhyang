using System;
using System.Collections.Generic;

namespace Janhyang
{
    public enum Phase : byte
    {
        Lobby,
        Ready,
        Playing,
        RoundOver,
        MatchOver
    }

    public enum SoundKind : byte
    {
        Step,
        Metal,
        Shot,
        Impact,
        Slash,
        Hit,
        Burst,
        Capture,
        DrawBlade,
        ChargeShot,
        DrawBurst,
        Dash,
        Parry,
        Plate,
        CorePing,
        Transfer,
        WetStep, Kindle, FireCast, FireImpact, Lift, Land, Shield, Shatter, Counter, Attunement,
        WindReturn, BoltClash, EmberBeat, Airburst, Jump, WallKick, AirCut, FireJet, Repel, GustHit, Pickup, Shockwave, Anchor, Recall, Scatter,
        BurnTick, FlameSlash, BellToll, RelicPick, StyleUp, StageClear, BossPulse, PerfectDodge
    }

    public enum Strike : byte
    {
        None,
        Blade,
        Shot,
        Burst, Flame, Riposte, Dive
    }

    public struct Point2
    {
        public float X, Z;
        public Point2(float x, float z)
        {
            X = x;
            Z = z;
        }
    }

    public static class Room
    {
        public const float Radius = 10.8f, PillarWidth = 0.70f, Plate = 3.2f, Goal = 1.52f;
        public static readonly Point2[] Pillars = MakePillars();
        public static readonly string[] Names =
        {
            "주홍",
            "비취",
            "남빛"
        };
        public static readonly int[] Colors =
        {
            0xE36749,
            0x419C96,
            0x667DC5
        };
        public const float Tau = (float)(Math.PI * 2);
        public static float Sin(float a)
        {
            return (float)Math.Sin(a);
        }

        public static float Cos(float a)
        {
            return (float)Math.Cos(a);
        }

        public static float Len(float x, float z)
        {
            return (float)Math.Sqrt(x * x + z * z);
        }

        public static float Clamp(float x, float min, float max)
        {
            return Math.Max(min, Math.Min(max, x));
        }

        public static float Angle(float x, float z)
        {
            return (float)Math.Atan2(x, z);
        }

        public static float Wrap(float a)
        {
            a %= Tau;
            if (a > Math.PI)
                a -= Tau;
            if (a < -Math.PI)
                a += Tau;
            return a;
        }

        public static bool Finite(float v)
        {
            return !float.IsInfinity(v) && !float.IsNaN(v);
        }

        static Point2[] MakePillars()
        {
            var result = new Point2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 2) * Tau / 3 + (i % 2 == 0 ? -.32f : .32f);
                result[i] = new Point2(Sin(a) * 5.4f, Cos(a) * 5.4f);
            }

            return result;
        }

        public static bool CanStand(float x, float z, float padding, int site = 0,float altitude=0)
        {
            return Len(x,z)<=Venue.RadiusOf(site)-padding && Support(x,z,padding,site)<=altitude+.015f;
        }

        public static float Support(float x,float z,float padding,int site)
        {
            float height=0;
            foreach(var p in Venue.All[site].Cover)
                if(Math.Abs(x-p.X)<p.W+padding && Math.Abs(z-p.Z)<p.D+padding &&
                    (site!=2 || Math.Abs(x-p.X)/(p.W+padding)+Math.Abs(z-p.Z)/(p.D+padding)<1.4143f))
                    height=Math.Max(height,p.H);
            return height;
        }

        public static float Obstacle(float x, float z, float dx, float dz, float maximum, int site = 0)
        {
            float dot = x * dx + z * dz;
            float root = dot * dot + Venue.RadiusOf(site) * Venue.RadiusOf(site) - x * x - z * z;
            float result = Math.Min(maximum, -dot + (float)Math.Sqrt(Math.Max(0, root)));
            foreach (var p in Venue.All[site].Cover)
            {
                float lo = 0, hi = result;
                if (!Slab(x, dx, p.X-p.W, p.X+p.W, ref lo, ref hi) || !Slab(z, dz, p.Z-p.D, p.Z+p.D, ref lo, ref hi)) continue;
                if (site==2)
                {
                    float ox=(x-p.X)/p.W, oz=(z-p.Z)/p.D, vx=dx/p.W, vz=dz/p.D;
                    if (!Slab(ox+oz,vx+vz,-1.4143f,1.4143f,ref lo,ref hi) ||
                        !Slab(ox-oz,vx-vz,-1.4143f,1.4143f,ref lo,ref hi)) continue;
                }
                result = Math.Min(result,lo);
            }

            return result;
        }

        internal static bool Slab(float origin, float direction, float min, float max, ref float lo, ref float hi)
        {
            if (Math.Abs(direction) < .00001f)
                return origin >= min && origin <= max;
            float a = (min - origin) / direction, b = (max - origin) / direction;
            lo = Math.Max(lo, Math.Min(a, b));
            hi = Math.Min(hi, Math.Max(a, b));
            return hi >= lo;
        }

        public static bool Visible(float x, float z, float tx, float tz, int site = 0)
        {
            float dx = tx - x, dz = tz - z, d = Len(dx, dz);
            return d < .02f || Obstacle(x, z, dx / d, dz / d, d + .1f, site) >= d - .06f;
        }
    }

    public class Command
    {
        public float Side, Forward, Yaw, Pitch;
        public int Sight, Ear, Weapon;
        public bool Quiet, Fire;
        public int Trigger, Guard, Dash, Decoy, Stamp, Cast, Wing, Jump, Collect, Tool, Mend;
        public bool Block;
        public byte LobbyAction, SiteChoice, RuleChoice, TargetChoice=3;
        public bool Rematch;
        public Command Copy()
        {
            return (Command)MemberwiseClone();
        }
    }

    public class Fighter
    {
        public int Id, Score, Hp = 100, MaxHp = 100, Sight, Ear, SightPower, EarPower, Weapon;
        public bool Bot, Moving, Fast, GambitSpent;
        public float X, Z, Yaw, Pitch, SightAt, EarAt, NextAttack, NextStep, LastAttack = -10, LastHit = -10;
        public Strike Windup, LastStrike;
        public float StrikeAt, StrikeYaw, StrikePitch, GuardUntil, DashUntil, GuardReady, DashReady, DashX, DashZ;
        public float LastContact = -10, LastParry = -10, HoldSeconds;
        public int Damage, Knockouts, Parries;
        public int Bursts, Deliveries, InputStamp;
        public bool DecoySpent;
        public float DecoyX, DecoyZ, DecoyUntil;
        public bool RematchReady;
        public float Altitude, WingBase, WingAt, WingUntil, WingReady, FlameReady, Poise=100, BrokenUntil, CounterUntil, LastBlade=-10;
        public int WingTier, CastTier, Combo, AirCutsLeft;
        public bool Blocking;
        public float VelX, VelZ, Vertical, PushX, PushZ, TravelPhase, LastLanding=-10;
        public float AirCutUntil, AirX, AirZ, WhiffUntil, LinkUntil, LastGround=-10;
        public bool WallSpent, AirCutSpent;
        public int Weapons=3, Charges, Finds, Healed, ToolUses, Kits;
        public Supply Tool, LastFind;
        public float AnchorUntil, AnchorX, AnchorY, AnchorZ, FoundAt=-10;
        public float BurnUntil, BurnTickAt, PhantomEmpoweredUntil;
        public int BurnOwner = -1, BurnPower, Relics, PerfectDodges;
        public byte Archetype, BossPhase;
        public string CallSign;
        internal int SeenCollect, SeenTool, SeenMend;
        public float MendUntil;
        internal int SeenJump, SeenWing, SeenDash, QueuedCast, QueuedWing, CutVictims;
        internal float JumpBuffer, CastBuffer, WingBuffer, BladeBuffer;
        public SenseStats Stats=new SenseStats();
        internal Fighter ForDisplay() { return (Fighter)MemberwiseClone(); }
        public bool Alive
        {
            get
            {
                return Hp > 0;
            }
        }
    }

    public class Cue
    {
        public int Id, Actor, Variant;
        public SoundKind Kind;
        public float X, Y, Z, Yaw, Time;
        public float EndX, EndY, EndZ;
    }

    public class RoundState
    {
        public Fighter[] Fighters = new Fighter[3];
        public List<Cue> Events = new List<Cue>();
        public List<Fireball> Flames = new List<Fireball>();
        public List<CombatNote> Notes = new List<CombatNote>();
        public Phase Phase = Phase.Lobby;
        public float Time, Until, Control;
        public int Round, Match, Controller = -1, Winner = -1;
        public bool ByGoal;
        public Lesson Lesson;
        public int Site, Difficulty = 1, Gate, Carrier = -1, Leader;
        public int TargetScore=3;
        public float ObjectiveOpens;
        public Rule Rule;
        public uint Taken;
        public int Stage, Ascension, RunAchieves, ShardsAwarded;
        public bool AwaitingRelic;
        public int[] RelicChoices = new int[3];
        public int StylePoints, StyleCombo, BestRank, TotalScore, TotalKills;
        public float StyleMeter, StyleDecayAt, StageBannerUntil, SlowmoUntil, HitstopRemaining;
        public string StageTitle = "", StageSubtitle = "";
        public int MaxHp { get { return Rule==Rule.Survival ? Field.Health : 100; } }
        public float CoreX, CoreZ;
        internal RoundState ForDisplay()
        {
            var copy = (RoundState)MemberwiseClone();
            copy.Fighters = Array.ConvertAll(Fighters, f => f == null ? null : f.ForDisplay());
            copy.Flames = Flames.ConvertAll(bolt=>bolt.ForDisplay());
            return copy;
        }
        public int Count
        {
            get
            {
                int n = 0;
                foreach (var p in Fighters)
                    if (p != null)
                        n++;
                return n;
            }
        }
    }

    public static class Perception
    {
        public static float Range(SoundKind k)
        {
            switch (k)
            {
                case SoundKind.Step:
                case SoundKind.WetStep:
                    return 6.5f;
                case SoundKind.Metal:
                case SoundKind.Plate:
                    return 13;
                case SoundKind.Jump:
                case SoundKind.WallKick:
                case SoundKind.DrawBlade:
                case SoundKind.Dash:
                case SoundKind.Slash:
                case SoundKind.Hit:
                    return 9;
                case SoundKind.Impact:
                    return 14;
                default:
                    return 25;
            }
        }

        public static bool Audible(int ear, SoundKind k, float distance)
        {
            if (ear >= 3 || distance > Range(k))
                return false;
            return ear < 2 || k == SoundKind.Scatter || k == SoundKind.Shockwave || k == SoundKind.Shot || k == SoundKind.Burst || k == SoundKind.Capture || k == SoundKind.Transfer ||
                k==SoundKind.FireImpact || k==SoundKind.Shatter || k==SoundKind.WindReturn || k==SoundKind.BoltClash || k==SoundKind.Airburst || k==SoundKind.Attunement || k==SoundKind.FireJet ||
                k==SoundKind.BellToll || k==SoundKind.BossPulse || k==SoundKind.FlameSlash || k==SoundKind.StageClear || k==SoundKind.RelicPick || k==SoundKind.StyleUp || k==SoundKind.PerfectDodge;
        }

        public static bool RevealsBody(SoundKind kind)
        {
            return kind != SoundKind.Recall && kind != SoundKind.Pickup && kind != SoundKind.FireJet && kind != SoundKind.Impact && kind != SoundKind.Capture && kind != SoundKind.Hit && kind != SoundKind.Plate && kind != SoundKind.CorePing && kind != SoundKind.Transfer && kind!=SoundKind.FireImpact && kind!=SoundKind.BoltClash && kind!=SoundKind.EmberBeat && kind!=SoundKind.Airburst &&
                kind != SoundKind.BurnTick && kind != SoundKind.BellToll && kind != SoundKind.RelicPick && kind != SoundKind.StyleUp && kind != SoundKind.StageClear && kind != SoundKind.PerfectDodge;
        }

        public static bool InView(Fighter p, float x, float z, float yaw, float distanceLimit, int site = 0)
        {
            float dx = x - p.X, dz = z - p.Z;
            return Room.Len(dx, dz) < distanceLimit && Math.Abs(Room.Wrap(Room.Angle(dx, dz) - yaw)) < .95f && Room.Visible(p.X, p.Z, x, z, site);
        }
    }

    public partial class Arena
    {
        public readonly RoundState State = new RoundState();
        readonly Command[] commands =
        {
            new Command(),
            new Command(),
            new Command()
        };
        readonly int[] lastTrigger = new int[3], lastGuard = new int[3], lastDash = new int[3];
        readonly int[,] hits = new int[3, 3];
        sealed class BotMemory
        {
            public float X, Z, Height, At=-10, NextTrace, GambleUntil, NextGamble, RouteAt;
            public Point2 Goal, Waypoint;
            public float NextJump, NextCut;
            public int Patrol, SupplyId=-1;
            public bool Climbing;
            public float ForageAt;
            public Point2 Search;
        }
        readonly BotMemory[] memories = { new BotMemory(), new BotMemory(), new BotMemory() };
        public const float GuardWindow = .24f, GuardCooldown = 1.15f, DashWindow = .19f, DashCooldown = 1.35f;
        internal readonly int[] BotStyle = new int[3];
        readonly float botRhythm;
        public Arena(int seed = 0)
        {
            botRhythm=seed==0 ? 0 : (float)(new Random(seed).NextDouble()*16);
        }
        int eventId;
        float nextPlateCue;
        public void Add(int id, bool bot)
        {
            State.Fighters[id] = new Fighter
            {
                Id = id,
                Bot = bot
            };
            commands[id] = new Command();
        }

        public void Remove(int id)
        {
            if (State.Fighters[id] != null && State.Carrier == id)
                DropCore(State.Fighters[id]);
            State.Fighters[id] = null;
            if (State.Count < 2)
            {
                State.Phase = Phase.Lobby;
                State.Round = 0;
                State.Winner = -1;
                State.Carrier = -1;
                State.Events.Clear();
                State.Control = 0;
                State.Controller = -1;
            }
        }

        public void Set(int id, Command c)
        {
            if (id >= 0 && id < 3 && State.Fighters[id] != null)
                commands[id] = c.Copy();
        }

        public bool Start()
        {
            if (State.Count < 2 || (State.Phase != Phase.Lobby && State.Phase != Phase.MatchOver))
                return false;
            foreach (var p in State.Fighters)
                if (p != null)
                {
                    p.Score = p.Knockouts = p.Damage = p.Parries = p.Bursts = p.Deliveries = 0;
                    p.HoldSeconds = 0;
                    p.Stats = new SenseStats();
                    p.RematchReady = false;
                }
            State.Match++;
            State.Round = 0;
            BeginRound();
            return true;
        }

        void BeginRound()
        {
            State.Round++;
            State.Phase = Phase.Ready;
            State.Until = State.Time + 2.25f;
            State.ObjectiveOpens=State.Until+(State.Rule==Rule.Duel ? 35f : State.TargetScore>3 ? 5f:0);
            State.Winner = -1;
            State.Controller = -1;
            State.Control = 0;
            State.ByGoal = false;
            State.Carrier = -1;
            State.CoreX = State.CoreZ = 0;
            State.Gate = (State.Round + State.Match + State.Site) % 3;
            State.Taken=0;
            corePing = State.Time;
            State.Events.Clear();
            nextPlateCue = State.Time;
            State.Flames.Clear();
            int ordinal = 0;
            foreach (var p in State.Fighters)
                if (p != null)
                {
                    float a = Room.Tau * (ordinal++ / (float)State.Count + (State.Round - 1) / 3f);
                    if(State.Rule==Rule.Survival) a+=(State.Match-1)*Room.Tau/6;
                    p.X = Room.Sin(a) * (State.Rule==Rule.Survival ? Field.SpawnDistance : 8.15f);
                    p.Z = Room.Cos(a) * (State.Rule==Rule.Survival ? Field.SpawnDistance : 8.15f);
                    if (!Room.CanStand(p.X, p.Z, .34f, State.Site))
                    {
                        p.X = Room.Sin(a) * 9.45f;
                        p.Z = Room.Cos(a) * 9.45f;
                    }
                    p.Yaw = Room.Angle(-p.X, -p.Z);
                    p.Pitch = 0;
                    if (State.Rule != Rule.Gauntlet && State.Rule != Rule.Endless)
                        p.MaxHp = State.MaxHp;
                    p.Hp = p.MaxHp;
                    p.BurnUntil = p.BurnTickAt = 0;
                    p.BurnOwner = -1;
                    p.BurnPower = 0;
                    p.AirCutsLeft = 0;
                    p.Weapons=State.Rule==Rule.Survival ? 1 : 3;
                    p.Tool=p.LastFind=Supply.None;p.Charges=p.Finds=p.Healed=p.ToolUses=0;
                    p.SeenCollect=p.SeenTool=p.SeenMend=p.Kits=0;p.MendUntil=0;p.AnchorUntil=0;p.FoundAt=-10;
                    p.Sight = p.Ear = p.SightPower = p.EarPower = 0;
                    p.Weapon = 0;
                    p.Altitude=p.WingBase=p.WingAt=p.WingUntil=p.WingReady=p.FlameReady=p.BrokenUntil=p.CounterUntil=0;
                    p.WingTier=p.CastTier=p.Combo=0; p.Poise=100; p.Blocking=false; p.LastBlade=-10;
                    lastCast[p.Id]=0;
                    Parkour.Reset(p);
                    p.GambitSpent = false;
                    p.InputStamp = 0;
                    p.DecoySpent = false;
                    p.DecoyUntil = 0;
                    lastDecoy[p.Id] = decoyBeats[p.Id] = 0;
                    p.NextAttack = p.NextStep = State.Time;
                    p.Windup = p.LastStrike = Strike.None;
                    p.GuardUntil = p.DashUntil = p.GuardReady = p.DashReady = 0;
                    p.LastHit = p.LastAttack = p.LastContact = p.LastParry = -10;
                    p.SightAt = p.EarAt = 0;
                    p.Moving = p.Fast = false;
                    commands[p.Id] = new Command
                    {
                        Yaw = p.Yaw
                    };
                    lastTrigger[p.Id] = lastGuard[p.Id] = lastDash[p.Id] = 0;
                    if (p.Bot)
                        memories[p.Id] = new BotMemory();
                }
        }

        public void Tick(float dt)
        {
            // 히트스톱 경직 프레임 (플레이어 타격감 극대화, 봇 전용 시뮬레이션은 영향 없음)
            if (State.HitstopRemaining > 0 && State.Phase == Phase.Playing && State.Fighters[0] != null && !State.Fighters[0].Bot)
            {
                State.HitstopRemaining = Math.Max(0, State.HitstopRemaining - dt);
                return;
            }
            if (State.SlowmoUntil > State.Time && State.Phase == Phase.Playing)
                dt *= .38f;
            State.Time += dt;
            State.Events.RemoveAll(e => State.Time - e.Time > 1.15f);
            if (State.AwaitingRelic)
                return;
            if (State.Phase == Phase.RoundOver && State.Time >= State.Until)
            {
                BeginRound();
                return;
            }

            if (State.Phase == Phase.Ready && State.Time >= State.Until)
            {
                State.Phase = Phase.Playing;
                State.Until = State.Time + (State.Rule == Rule.Survival ? Field.Duration : (State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless) ? 180 : 60);
            }

            if (State.Phase == Phase.MatchOver)
            {
                bool allReady = State.Count >= 2;
                foreach (var f in State.Fighters)
                    if (f != null)
                    {
                        f.RematchReady = f.Bot || commands[f.Id].Rematch;
                        allReady &= f.RematchReady;
                    }
                if (allReady)
                {
                    if (State.Rule == Rule.Gauntlet) StartGauntlet(Meta);
                    else if (State.Rule == Rule.Endless) StartEndless(State.Site, Meta);
                    else Start();
                }
                return;
            }
            if (State.Phase != Phase.Playing)
                return;
            foreach (var p in State.Fighters)
                if (p != null && p.Alive && p.Bot)
                    commands[p.Id] = State.Lesson != Lesson.None ? TrainingPartner(p) : (State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless) ? ArchetypeBotCommand(p) : BotCommand(p);
            foreach (var p in State.Fighters)
                if (p != null && p.Alive)
                    ApplyMovement(p, commands[p.Id], dt);
            SeparateFighters();

            Array.Clear(hits, 0, hits.Length);
            Array.Clear(flameHits,0,flameHits.Length);
            Array.Clear(pushes,0,pushes.Length);
            if(State.Rule==Rule.Survival) FieldActions();
            foreach(var flyer in State.Fighters)
                if(flyer!=null && flyer.Alive && flyer.AirCutUntil>State.Time && flyer.WingTier>=2) SweepWind(flyer);
            foreach (var p in State.Fighters)
                if (p != null && p.Alive)
                {
                    var c = commands[p.Id];
                    bool tapped = c.Trigger != lastTrigger[p.Id];
                    lastTrigger[p.Id] = c.Trigger;
                    if(tapped) p.BladeBuffer=State.Time+.17f;
                    bool castPressed=c.Cast!=lastCast[p.Id];
                    lastCast[p.Id]=c.Cast;
                    if(castPressed && !RequestAirburst(p) && p.Sight>0 && State.Time+.16f>=p.FlameReady)
                    {
                        p.QueuedCast=p.Sight;
                        p.CastBuffer=Math.Max(State.Time+.17f,p.SightAt+.17f);
                    }
                    if(p.QueuedCast!=p.Sight || State.Time>p.CastBuffer) p.QueuedCast=0;
                    bool cast=p.QueuedCast>0 && p.SightPower==p.QueuedCast && State.Time>=p.FlameReady;
                    if(p.Windup==Strike.Flame && p.SightPower<p.CastTier)
                    {
                        p.CastTier=p.SightPower;
                        if(p.CastTier==0) p.Windup=Strike.None;
                    }
                    if (p.Windup == Strike.Flame)
                    {
                        float turn = 2.6f * dt;
                        p.StrikeYaw = Room.Wrap(p.StrikeYaw + Room.Clamp(Room.Wrap(p.Yaw - p.StrikeYaw), -turn, turn));
                        p.StrikePitch += Room.Clamp(p.Pitch - p.StrikePitch, -turn, turn);
                    }
                    else if (p.Windup == Strike.Blade || p.Windup == Strike.Riposte || p.Windup == Strike.Dive || p.Windup == Strike.Burst)
                    {
                        // 근접 검격 선딜 동안 시선을 부드럽게 추종해 타격감과 조작감 향상
                        float turn = 4.2f * dt;
                        p.StrikeYaw = Room.Wrap(p.StrikeYaw + Room.Clamp(Room.Wrap(p.Yaw - p.StrikeYaw), -turn, turn));
                        p.StrikePitch += Room.Clamp(p.Pitch - p.StrikePitch, -turn, turn);
                    }
                    if (p.Windup != Strike.None && State.Time >= p.StrikeAt)
                    {
                        if (p.Windup==Strike.Flame) ReleaseFlame(p); else ResolveStrike(p);
                    }
                    else if (p.Windup == Strike.None && State.Time >= p.GuardUntil && State.Time >= p.DashUntil && State.Time>=p.BrokenUntil && !p.Blocking)
                    {
                        if(cast && (State.Time>=p.NextAttack || p.LinkUntil>State.Time))
                        {
                            if(p.LinkUntil>State.Time && State.Time<p.NextAttack)
                            {
                                p.Stats.Links++;
                                if(!p.Bot) AwardStyle(p, 180, "검 → 화염 연계!", 0xFF9F59);
                            }
                            p.QueuedCast=0;p.LinkUntil=0;
                            BeginFlame(p);
                        }
                        else if(State.Time>=p.NextAttack && (c.Fire || p.BladeBuffer>=State.Time))
                        {
                            BeginStrike(p,p.BladeBuffer>=State.Time);
                            p.BladeBuffer=0;
                        }
                    }
                }
            FlyFlames(dt);
            ApplyHits();
            UpdateSensoryCombatExtras(dt);
            if(State.Rule==Rule.Survival) FinishFieldMends();
            ApplyPushes();
            if (State.Lesson != Lesson.None)
            {
                UpdateTraining();
                return;
            }
            UpdateDecoys();

            if (State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless)
            {
                Fighter hero = State.Fighters[0];
                if (hero == null || !hero.Alive)
                {
                    State.Winner = 1;
                    State.ByGoal = false;
                    State.ShardsAwarded = Math.Max(15, (State.Stage - 1) * 28 + State.BestRank * 14 + hero.Knockouts * 8);
                    State.Phase = Phase.MatchOver;
                    return;
                }
                bool anyEnemyAlive = false;
                for (int i = 1; i <= 2; i++)
                    if (State.Fighters[i] != null && State.Fighters[i].Alive) anyEnemyAlive = true;
                if (!anyEnemyAlive)
                {
                    hero.Score = State.Stage;
                    State.TotalScore += 500 * State.Stage;
                    State.SlowmoUntil = State.Time + .35f;
                    if (State.Rule == Rule.Gauntlet && State.Stage >= Campaign.TotalStages)
                    {
                        State.Winner = 0;
                        State.ByGoal = true;
                        if (State.Ascension >= 1) MarkRunAchieve(AchieveId.AscensionClear);
                        State.ShardsAwarded = 180 + State.Ascension * 55 + State.BestRank * 25;
                        State.Phase = Phase.MatchOver;
                        Emit(hero, SoundKind.Capture, hero.X, hero.Z);
                        Emit(hero, SoundKind.BellToll, 0, 0, 2.5f);
                    }
                    else
                    {
                        OpenRelicChoices();
                    }
                }
                return;
            }

            int living = 0, last = -1, onPlate = 0, owner = -1;
            foreach (var p in State.Fighters)
                if (p != null && p.Alive)
                {
                    living++;
                    last = p.Id;
                    if (p.Altitude<.22f && Room.Len(p.X, p.Z) <= Room.Goal)
                    {
                        onPlate++;
                        owner = p.Id;
                    }
                }

            if (living <= 1)
            {
                Finish(last, false);
                return;
            }
            if(State.Rule==Rule.Survival)
            {
                if(State.Time>=State.Until) Finish(Field.TimeoutWinner(State),false);
                return;
            }
            if(State.Time<State.ObjectiveOpens) return;

            if (State.Rule == Rule.Courier)
            {
                UpdateCourier(dt);
                if (State.Phase == Phase.Playing && State.Time >= State.Until)
                    Finish(-1, false);
                return;
            }

            if (onPlate != 1)
                owner = -1;
            if (owner != State.Controller)
            {
                State.Controller = owner;
                State.Control = 0;
            }

            if (owner >= 0)
            {
                float previous = State.Control;
                State.Control += dt;
                State.Fighters[owner].HoldSeconds += dt;
                if (State.Time >= nextPlateCue && State.Control < 3 && (previous == 0 || (int)previous != (int)State.Control))
                {
                    Emit(State.Fighters[owner], SoundKind.Plate, 0, 0, .10f);
                    nextPlateCue = State.Time + .55f;
                }
            }
            else
                State.Control = 0;
            if (State.Control >= 3)
            {
                Finish(owner, true);
                return;
            }

            if (State.Time >= State.Until)
                Finish(-1, false);
        }

        void Finish(int winner, bool control)
        {
            State.Winner = winner;
            State.ByGoal = control;
            State.Phase = Phase.RoundOver;
            State.Until = State.Time + 2.7f;
            if(State.Rule==Rule.Survival) State.Phase=Phase.MatchOver;
            if (winner >= 0)
            {
                Fighter p = State.Fighters[winner];
                p.Score++;
                Emit(p, SoundKind.Capture, p.X, p.Z);
                if (p.Score >= State.TargetScore)
                    State.Phase = Phase.MatchOver;
            }
        }

        public bool ReturnToLobby()
        {
            if (State.Phase != Phase.MatchOver)
                return false;
            State.Phase = Phase.Lobby;
            State.Round = 0;
            State.Winner = State.Controller = -1;
            State.Control = 0;
            State.Events.Clear();
            foreach (var p in State.Fighters)
                if (p != null)
                    p.RematchReady = false;
            return true;
        }

        void ApplyMovement(Fighter p, Command c, float dt)
        {
            p.InputStamp = c.Stamp;
            if (Room.Finite(c.Yaw))
                p.Yaw = Room.Wrap(c.Yaw);
            if (Room.Finite(c.Pitch))
                p.Pitch = Room.Clamp(c.Pitch, -1.05f, 1.05f);
            int sight = Math.Max(0, Math.Min(3, c.Sight)), ear = Math.Max(0, Math.Min(3, c.Ear));
            UpdateGear(p, sight, ref p.Sight, ref p.SightPower, ref p.SightAt);
            UpdateGear(p, ear, ref p.Ear, ref p.EarPower, ref p.EarAt);
            if (p.Windup == Strike.None && State.Time >= p.GuardUntil && c.Weapon>=0 && c.Weapon<=2 && (p.Weapons & (1<<c.Weapon))!=0) p.Weapon=c.Weapon;
            UpdatePowers(p,c,dt);
            if (sight < 3 || ear < 3)
            {
                p.GambitSpent = false;
                if (p.Windup == Strike.Burst)
                    p.Windup = Strike.Blade;
            }
            float ox = p.X, oz = p.Z;
            Point2 direction = Motion.Direction(c, p.Yaw);
            bool guard = c.Guard != lastGuard[p.Id], dash = c.Dash != lastDash[p.Id];
            lastGuard[p.Id] = c.Guard;
            lastDash[p.Id] = p.SeenDash = c.Dash;
            if (p.Windup == Strike.None && State.Time >= p.GuardUntil && State.Time >= p.DashUntil && State.Time>=p.BrokenUntil && State.Time>=p.WhiffUntil)
            {
                if (dash && State.Time >= p.DashReady)
                {
                    Point2 heading = Motion.DashDirection(direction, p.Yaw);
                    p.DashX = heading.X;
                    p.DashZ = heading.Z;
                    p.DashUntil = State.Time + DashWindow;
                    p.DashReady = State.Time + DashCooldown * (Relics.Has(p, RelicId.IronPoise) ? .70f : 1f);
                    Emit(p, SoundKind.Dash, p.X, p.Z);
                    CheckPerfectDodge(p);
                }
                else if (guard && p.Weapon == 0 && State.Time >= p.GuardReady)
                {
                    float metaGrace = p.Bot ? 0f : Meta.ParryWindowBonus;
                    p.GuardUntil = State.Time + GuardWindow + metaGrace + (Relics.Has(p, RelicId.GaleRiposte) ? .08f : 0f);
                    p.GuardReady = State.Time + GuardCooldown;
                }
            }
            Parkour.Travel(p,direction,c.Quiet,State.Time,State.Site,dt);
            p.Moving = Room.Len(p.X - ox, p.Z - oz) > dt * .4f;
            p.Fast = p.Moving && (!c.Quiet || State.Time < p.DashUntil);
            if (p.Moving && p.Altitude<.10f && State.Time >= p.NextStep && State.Time >= p.DashUntil)
            {
                SoundKind footstep = Venue.Footstep(State.Site,p.X,p.Z);
                if (!c.Quiet || footstep == SoundKind.Metal)
                    Emit(p, footstep, p.X, p.Z);
                p.NextStep = State.Time + (c.Quiet ? .60f : .33f) / (1 + .09f * p.EarPower);
            }
        }

        void UpdateGear(Fighter p, int target, ref int level, ref int power, ref float ready)
        {
            if (target != level)
            {
                if (target > level)
                    ready = State.Time + Powers.Attune(target, p) * (p.Bot ? 1f : Meta.AttuneMult);
                else if (target <= power)
                    ready = State.Time;
                power = Math.Min(target, power);
                level = target;
            }

            if (State.Time >= ready)
                power = level;
        }

        void SeparateFighters()
        {
            for (int i = 0; i < State.Fighters.Length; i++)
            {
                Fighter a = State.Fighters[i];
                if (a == null || !a.Alive)
                    continue;
                for (int j = i + 1; j < State.Fighters.Length; j++)
                {
                    Fighter b = State.Fighters[j];
                    if (b == null || !b.Alive || Math.Abs(a.Altitude-b.Altitude)>1.72f)
                        continue;
                    float dx = b.X - a.X, dz = b.Z - a.Z, d = Room.Len(dx, dz);
                    if (d >= .57f)
                        continue;
                    float shift = (.57f - d) * .5f;
                    dx = (d < .001f ? 1 : dx / d) * shift;
                    dz = (d < .001f ? 0 : dz / d) * shift;
                    bool moveA = Room.CanStand(a.X - dx, a.Z - dz, .31f, State.Site);
                    bool moveB = Room.CanStand(b.X + dx, b.Z + dz, .31f, State.Site);
                    float left = moveB ? 1 : 2, right = moveA ? 1 : 2;
                    if (moveA && Room.CanStand(a.X - dx * left, a.Z - dz * left, .31f, State.Site))
                    { a.X -= dx * left; a.Z -= dz * left; }
                    if (moveB && Room.CanStand(b.X + dx * right, b.Z + dz * right, .31f, State.Site))
                    { b.X += dx * right; b.Z += dz * right; }
                }
            }
        }

        public static float WindupTime(Strike strike)
        {
            if(strike==Strike.Flame) return .36f;
            if(strike==Strike.Riposte) return .13f;
            if(strike==Strike.Dive) return .18f;
            return strike == Strike.Shot ? .34f : strike == Strike.Burst ? .19f : .24f;
        }

        void BeginStrike(Fighter p, bool deliberate)
        {
            bool gambit = p.SightPower == 3 && p.EarPower == 3 && !p.GambitSpent;
            p.Windup = gambit ? Strike.Burst : p.Weapon > 0 ? Strike.Shot : p.CounterUntil>State.Time ? Strike.Riposte : p.WingTier>0 && p.Altitude>.52f && p.Pitch<-.13f ? Strike.Dive : Strike.Blade;
            if(p.Windup==Strike.Riposte) p.CounterUntil=0;
            if(p.Windup==Strike.Blade) p.Combo=deliberate && State.Time-p.LastBlade<1.45f ? p.Combo%3+1 : 1;
            else p.Combo=0;
            p.StrikeAt = State.Time + WindupTime(p.Windup);
            p.StrikeYaw = p.Yaw;
            p.StrikePitch = p.Pitch;
            if (gambit)
                p.GambitSpent = true;
            Emit(p, gambit ? SoundKind.DrawBurst : p.Windup == Strike.Shot ? SoundKind.ChargeShot : SoundKind.DrawBlade, p.X, p.Z);
        }

        void ResolveStrike(Fighter p)
        {
            bool gambit = p.Windup == Strike.Burst, gun = p.Windup == Strike.Shot, counter=p.Windup==Strike.Riposte;
            bool dive=p.Windup==Strike.Dive && p.EarPower>0;
            if(dive) {p.WingTier=0;p.WingUntil=State.Time;}
            p.LastStrike = p.Windup;
            p.Windup = Strike.None;
            p.LastAttack = State.Time;
            p.LinkUntil=0;
            p.NextAttack = State.Time + (gun ? (p.Weapon==2 ? .82f : 1.15f) : gambit ? .65f : .36f);
            if(gun && p.Weapon==2) { ScatterShot(p);return; }
            Cue release = Emit(p, gambit ? SoundKind.Burst : gun ? SoundKind.Shot : counter ? SoundKind.Counter : SoundKind.Slash, p.X, p.Z, p.Altitude+(gun ? 1.55f : 1.12f), p.StrikeYaw);
            if(dive) release.Variant=p.EarPower;
            // 시각 2단 이상 검격 시 전방 화염 검기 추가 방출!
            if (!gun && !gambit && p.SightPower >= 2)
                ReleaseFlameSlash(p);
            float dx = Room.Sin(p.StrikeYaw), dz = Room.Cos(p.StrikeYaw);
            float slope=(float)Math.Tan(p.StrikePitch), eye=1.55f+p.Altitude;
            float wall = Powers.Obstacle(p.X,eye,p.Z,dx,slope,dz,State.Rule==Rule.Survival ? 38 : 23,State.Site);
            float nearest = gun ? wall + .01f : dive ? 2.65f : gambit ? 3.55f : 2.15f + p.SightPower * .14f + (counter || p.Combo==3 ? .34f:0);
            Fighter victim = null;
            foreach (var other in State.Fighters)
            {
                if (other == null || other == p || !other.Alive)
                    continue;
                float x = other.X - p.X, z = other.Z - p.Z, d = Room.Len(x, z);
                if (gun)
                {
                    float along = x * dx + z * dz, side = Math.Abs(x * dz - z * dx), y = eye+slope*along;
                    if (along <= 0 || along >= nearest || side > .42f || y < other.Altitude+.04f || y > other.Altitude+1.93f)
                        continue;
                    nearest = along;
                }
                else
                {
                    float height=other.Altitude-p.Altitude, length=Room.Len(d,height);
                    if((dive ? other.Altitude>p.Altitude+.85f : Math.Abs(other.Altitude-p.Altitude-slope*d)>1.15f) ||
                        length>.01f && Powers.Obstacle(p.X,p.Altitude+1.0f,p.Z,x/length,height/length,z/length,length,State.Site)<length-.08f) continue;
                    float angle = Math.Abs(Room.Wrap(Room.Angle(x, z) - p.StrikeYaw));
                    if (d > nearest || !(dive && d<1.25f) && angle > (gambit ? .88f : .74f + .05f * p.SightPower) || !dive && Math.Abs(p.StrikePitch) > .92f)
                        continue;
                    nearest = d;
                }

                victim = other;
            }

            if (gun)
            {
                float reach = victim == null ? wall : nearest;
                release.EndX = p.X + dx * reach;
                release.EndY = eye + reach * slope;
                release.EndZ = p.Z + dz * reach;
                if (victim == null)
                    Emit(p, SoundKind.Impact, release.EndX, release.EndZ, release.EndY);
            }
            if (victim != null)
            {
                float incoming = Room.Angle(p.X - victim.X, p.Z - victim.Z);
                if (!gun && !gambit && victim.GuardUntil > State.Time && Math.Abs(Room.Wrap(incoming - victim.Yaw)) <= 1.02f)
                {
                    victim.Parries++;
                    victim.LastParry = State.Time;
                    victim.CounterUntil=State.Time+1.15f;
                    int pHeal = (victim.Bot ? 0 : Meta.ParryHeal) + (Relics.Has(victim, RelicId.GaleRiposte) ? 18 : 0);
                    if (pHeal > 0) victim.Hp = Math.Min(victim.MaxHp, victim.Hp + pHeal);
                    p.NextAttack = State.Time + .88f;
                    p.Combo=0;p.LastBlade=-10;p.WhiffUntil=State.Time+.34f;
                    Emit(victim, SoundKind.Parry, victim.X, victim.Z);
                    if (!victim.Bot)
                    {
                        TriggerHitstop(.072f);
                        AwardStyle(victim, 220, Loc.T("완벽한 받아치기!", "PERFECT PARRY!"), 0x8AF7E8);
                    }
                    return;
                }
                int baseRaw;
                if (gambit)
                {
                    baseRaw = Relics.Has(p, RelicId.FinalSilence) ? 202 : 135;
                }
                else
                {
                    int core = gun ? (State.Rule==Rule.Survival ? 38 : 30) : dive ? 40 + 10 * p.EarPower : counter ? 62 : Powers.BladeDamage(p.Combo);
                    // 시각 단계별 강력한 공격력 증폭! (시각을 포기할수록 강해진다)
                    float dmgF = core * Powers.SightDamageMult[p.SightPower];
                    if (counter && Relics.Has(p, RelicId.GaleRiposte)) dmgF *= 1.40f;
                    if (dive && p.EarPower >= 3) dmgF *= 1.25f;
                    if (p.PhantomEmpoweredUntil > State.Time) { dmgF *= 1.50f; p.PhantomEmpoweredUntil = 0; }
                    if (Relics.Has(p, RelicId.EchoOverload))
                    {
                        int rank = StyleRank.Grade(State.StyleMeter);
                        if (rank >= 4) dmgF *= 1.40f;
                        else if (rank >= 3) dmgF *= 1.25f;
                    }
                    if (p.Bot && (State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless))
                        dmgF *= AscensionEnemyDmgMult();
                    baseRaw = (int)Math.Ceiling(dmgF);
                }
                if(counter) p.Stats.Counters++;
                bool heavyStrike = dive || counter || p.Combo == 3 || p.SightPower >= 3;
                int dealt = gambit ? baseRaw : GuardDamage(victim, p.X, p.Z, baseRaw, heavyStrike);
                if (Relics.Has(victim, RelicId.WindShield) && victim.WingTier > 0)
                    dealt = Math.Max(1, (int)Math.Ceiling(dealt * .55f));
                hits[p.Id,victim.Id]+=dealt;
                if (!gun && p.SightPower >= 1) ApplyBurn(p, victim, p.SightPower);
                if (!p.Bot) TriggerHitstop(gambit ? .105f : heavyStrike ? .054f : .034f);
                if (gambit)
                {
                    State.SlowmoUntil = State.Time + .32f;
                    Emit(p, SoundKind.BellToll, victim.X, victim.Z, victim.Altitude + 1.5f);
                    if (Relics.Has(p, RelicId.FinalSilence))
                    {
                        p.FlameReady = p.WingReady = p.DashReady = State.Time;
                        p.Hp = Math.Min(p.MaxHp, p.Hp + 40);
                    }
                    if (!p.Bot) AwardStyle(p, 600, Loc.T("잔향의 일섬!", "ABSOLUTE SILENCE!"), 0xD6A6FF);
                }
                else if (dive)
                {
                    QueuePush(p, victim, 10f, true);
                    if (!p.Bot) AwardStyle(p, 260, Loc.T("천공 급강하!", "SKY DIVE!"), 0x7DE2D1);
                }
                else if (counter && !p.Bot) AwardStyle(p, 240, Loc.T("반격 일격!", "RIPOSTE!"), 0xFFE39E);
                else if (p.Combo == 3 && !p.Bot) AwardStyle(p, 150, Loc.T("3연계 마무리", "FINISHER"), 0xF5A864);
                else if (p.SightPower == 3 && !p.Bot) AwardStyle(p, 280, Loc.T("암전 명중!", "BLIND STRIKE!"), 0xFF6B4A);

                if(p.LastStrike==Strike.Blade && dealt==baseRaw)
                {
                    p.LastBlade=State.Time;p.LinkUntil=State.Time+.42f;
                    if(p.Combo==3) QueuePush(p,victim,5.5f,false);
                }
                else if(p.LastStrike==Strike.Blade) {p.LastBlade=-10;p.Combo=0;}
            }
            else if(p.LastStrike==Strike.Blade)
            {
                p.LastBlade=-10;p.Combo=0;
                p.WhiffUntil=State.Time+.26f;p.NextAttack=State.Time+.54f;
                p.Stats.Whiffs++;
            }
        }

        void ApplyHits()
        {
            foreach (var victim in State.Fighters)
            {
                if (victim == null)
                    continue;
                int total = 0, strongest = 0, id = victim.Id;
                for (int i = 0; i < 3; i++)
                {
                    total += hits[i, id];
                    strongest = Math.Max(strongest, hits[i, id]);
                }
                if (total == 0)
                    continue;
                bool finalDrillHit = State.Lesson == Lesson.Gambit && victim.Id == 1 && hits[0, id] >= 120;
                int floor = State.Lesson != Lesson.None && State.Lesson!=Lesson.Pressure && !finalDrillHit ? 1 : 0;
                int taken = Math.Min(Math.Max(0, victim.Hp - floor), total), claimed = 0;
                victim.Hp -= taken;
                victim.LastHit = State.Time;
                Emit(victim, SoundKind.Hit, victim.X, victim.Z);
                if (taken > 0)
                {
                    bool bigHit = taken >= 55;
                    int noteColor = flameHits[0, id] > 0 ? 0xFF944D : bigHit ? 0xFFE38A : 0xF2F2E9;
                    AddDamageNote(victim.X, victim.Altitude + 1.95f, victim.Z, taken, noteColor, bigHit ? "강타!" : "");
                }
                for (int i = 0; i < 3; i++)
                    if (hits[i, id] > 0)
                    {
                        Fighter attacker = State.Fighters[i];
                        int previous = claimed * taken / total;
                        claimed += hits[i, id];
                        int credited = claimed * taken / total - previous;
                        attacker.Damage += credited;
                        attacker.Stats.Damage[attacker.SightPower]+=credited;
                        attacker.Stats.FireDamage+=Math.Min(credited,flameHits[i,id]);
                        attacker.LastContact = State.Time;
                        // 잔향의 흡혈 각인: 감각 차단 중 피해의 18% 체력 흡수
                        if (credited > 0 && Relics.Has(attacker, RelicId.SiphonEcho) && (attacker.SightPower > 0 || attacker.EarPower > 0))
                        {
                            int heal = Math.Max(1, (int)(credited * .18f));
                            attacker.Hp = Math.Min(attacker.MaxHp, attacker.Hp + heal);
                        }
                        if (!victim.Alive && hits[i, id] == strongest)
                        {
                            CreditKill(attacker, victim, attacker.LastStrike == Strike.Burst && hits[i, id] > flameHits[i, id]);
                        }
                    }
            }
        }

        Cue Emit(Fighter p, SoundKind kind, float x, float z, float height = -1, float? direction = null)
        {
            if (height < 0)
                height = p.Altitude+(kind == SoundKind.Step || kind == SoundKind.Metal || kind == SoundKind.WetStep ? .08f : 1.18f);
            var e = new Cue { Id = ++eventId, Actor = p.Id, Kind = kind, X = x, Y = height, Z = z, Yaw = direction ?? p.Yaw, Time = State.Time };
            State.Events.Add(e);
            return e;
        }

        Command BotCommand(Fighter p)
        {
            Fighter target = null;
            float best = State.Rule==Rule.Survival ? 42 : 22;
            BotMemory memory = memories[p.Id];
            foreach (var other in State.Fighters)
                if (other != null && other != p && other.Alive)
                {
                    float d = Room.Len(other.X - p.X, other.Z - p.Z);
                    bool canSee = p.Sight < 2 || (p.Sight == 2 && other.Fast && State.Time >= memory.NextTrace);
                    float range = p.Sight == 2 ? 9 : p.Sight == 1 ? 7.8f : State.Rule==Rule.Survival ? 42 : 22;
                    if (canSee && d < best && d<range && Math.Abs(Room.Wrap(Room.Angle(other.X-p.X,other.Z-p.Z)-p.Yaw))<.95f && Field.Clear(p.X,p.Altitude+1.55f,p.Z,other.X,other.Altitude+1.10f,other.Z,State.Site))
                    {
                        target = other;
                        best = d;
                    }
                }

            if (target != null)
            {
                memory.Height = target.Altitude;
                memory.X = target.X;
                memory.Z = target.Z;
                memory.At = State.Time;
                if (p.Sight == 2)
                    memory.NextTrace = State.Time + .48f;
            }
            else if (p.Ear == 0)
            {
                for (int i = State.Events.Count - 1; i >= 0; i--)
                {
                    Cue e = State.Events[i];
                    float d = Room.Len(e.X - p.X, e.Z - p.Z);
                    if (e.Actor == p.Id || e.Time < memory.At || !Perception.RevealsBody(e.Kind) || !Perception.Audible(p.Ear, e.Kind, d))
                        continue;
                    memory.Height = Math.Max(0,e.Y-1.18f);
                    memory.X = e.X;
                    memory.Z = e.Z;
                    memory.At = e.Time;
                    break;
                }
            }

            bool known = State.Time - memory.At < 1.8f;
            float ax = known ? memory.X - p.X : -p.X, az = known ? memory.Z - p.Z : -p.Z;
            if (known)
                best = Room.Len(ax, az);
            float rhythm=State.Time+botRhythm;
            float wobble = (.135f - .036f * State.Difficulty) * Room.Sin(rhythm * (1.8f + p.Id) + p.Id);
            float turn = .062f + .033f * State.Difficulty;
            float yaw = p.Yaw + Room.Clamp(Room.Wrap(Room.Angle(ax, az) + wobble - p.Yaw), -turn, turn);
            Point2 goal = new Point2(0, 0);
            bool dueling=State.Rule==Rule.Survival || State.Rule==Rule.Duel && State.Time<State.ObjectiveOpens;
            if(dueling && known) goal=new Point2(memory.X,memory.Z);
            bool foraging=false;
            if(State.Rule==Rule.Survival) goal=FieldRoute(p,memory,known,goal,out foraging);
            if (State.Rule == Rule.Courier)
            {
                if (State.Carrier >= 0) goal = Venue.Gate(State.Gate);
                else if (Perception.InView(p, State.CoreX, State.CoreZ, p.Yaw, p.Sight == 1 ? 7.8f : 22, State.Site) && p.Sight < 2)
                    goal = new Point2(State.CoreX, State.CoreZ);
            }
            if (State.Time >= memory.RouteAt || Room.Len(goal.X-memory.Goal.X,goal.Z-memory.Goal.Z)>.5f || Room.Len(p.X-memory.Waypoint.X,p.Z-memory.Waypoint.Z)<.22f)
            {
                memory.Goal=goal;
                memory.Waypoint=foraging && memory.Climbing ? goal : Venue.All[State.Site].Route(new Point2(p.X,p.Z),goal);
                memory.RouteAt=State.Time+.16f;
            }
            Point2 next=memory.Waypoint;
            if(State.Rule==Rule.Survival && !known) yaw=p.Yaw+Room.Clamp(Room.Wrap(Room.Angle(next.X-p.X,next.Z-p.Z)-p.Yaw),-turn,turn);
            float gx = next.X - p.X, gz = next.Z - p.Z;
            if (Room.Len(p.X - goal.X, p.Z - goal.Z) < (State.Rule == Rule.Control ? 1.15f : .68f))
            {
                gx = 0;
                gz = 0;
            }

            if (!foraging && State.Carrier != p.Id && target != null && best < 2.7f && Room.Len(p.X, p.Z) > Room.Goal)
            {
                gx = ax;
                gz = az;
            }

            float g = Room.Len(gx, gz);
            if (g > .01f)
            {
                gx /= g;
                gz /= g;
            }

            if (!(foraging && memory.Climbing) && !Room.CanStand(p.X + gx * .45f, p.Z + gz * .45f, .31f, State.Site,p.Altitude))
            {
                float sign = (p.Id % 2 == 0) ? 1 : -1, old = gx;
                gx = gz * sign;
                gz = -old * sign;
            }

            int cycle=(int)(rhythm / 3.7f + p.Id + State.Round*.5f) % 6;
            int style=BotStyle[p.Id];
            int tier=1+(State.Round+p.Id+(int)(rhythm/6))%3;
            int sight=style==1 || style==3 ? 0 : style==2 ? (known || State.Time-memory.At<3 ? tier : 0) :
                known && best<13 && cycle<3 ? Math.Min(tier,State.Difficulty+1) : 0;
            int ear=style==1 || style==2 ? 0 : style==3 ? tier : cycle>=3 ? Math.Min(tier,State.Difficulty+1) : 0;
            if (style!=1 && style!=3)
            {
                var outgoing=State.Flames.Find(b=>b.Owner==p.Id && !b.Returned);
                if (p.Windup==Strike.Flame) sight=p.CastTier;
                else if (outgoing!=null) sight=Math.Max(sight,outgoing.Tier);
                else if (p.FlameReady-State.Time>1.10f) sight=0;
            }
            bool aligned = Math.Abs(Room.Wrap(Room.Angle(ax, az) - yaw)) < .22f;
            if (sight>0 && known && best<3.5f && best>.3f && State.Carrier!=p.Id && State.Time+.65f>=p.FlameReady)
            {
                gx=-.80f*ax/best;
                gz=-.80f*az/best;
            }
            bool reads=target!=null && p.Sight<2;
            bool opening=reads && (target.WhiffUntil>State.Time || target.BrokenUntil>State.Time);
            bool inFight= !foraging && known && best>.20f && (dueling || State.Rule==Rule.Courier && State.Carrier>=0 && State.Carrier!=p.Id && best<3.7f);
            if(inFight && Room.Visible(p.X,p.Z,memory.X,memory.Z,State.Site))
            {
                float side=(cycle+p.Id)%2==0 ? 1 : -1;
                bool close=opening || p.CounterUntil>State.Time || (p.WingTier>0 && p.EarPower>=2) || (style==0 || style==1) && cycle%3==1;
                float range=close ? 1.43f : p.SightPower==1 ? 3.15f : 4.0f+(cycle%2)*1.4f;
                float inward=Room.Clamp((best-range)*.73f,-1,1);
                float orbit=close && best>1.9f ? .14f : best<8 ? .66f : .33f;
                float nx=ax/best,nz=az/best;
                gx=nx*inward+nz*orbit*side;gz=nz*inward-nx*orbit*side;
                if(!Room.CanStand(p.X+gx*.64f,p.Z+gz*.64f,.31f,State.Site,p.Altitude))
                {gx=nx*inward-nz*orbit*side;gz=nz*inward+nx*orbit*side;}
            }
            if(style==0 && State.Time>=memory.GambleUntil && known && best<4.35f && p.WingTier==0 && p.Windup!=Strike.Flame && State.Time+.5f>=p.FlameReady)
                sight=1;
            bool threat=reads && target.Windup!=Strike.None && target.StrikeAt>State.Time &&
                target.StrikeAt-State.Time<.12f+.025f*State.Difficulty && Math.Abs(Room.Wrap(Room.Angle(-ax,-az)-target.StrikeYaw))<.50f;
            bool incoming=p.Sight<2 && State.Difficulty>=2 && State.Flames.Exists(b=>b.Owner!=p.Id && Room.Len(b.X-p.X,b.Z-p.Z)<3.0f &&
                (b.X-p.X)*b.VX+(b.Z-p.Z)*b.VZ<0 && Perception.InView(p,b.X,b.Z,p.Yaw,8,State.Site));
            bool sidestep=threat && target.Windup==Strike.Blade && best<3.05f && (cycle+p.Id)%3!=0;
            bool evade=(sidestep || (incoming && p.EarPower<2 || threat && target.Windup==Strike.Shot) && cycle%2==0) && State.Time>=p.DashReady;
            bool guard=(incoming || threat && (target.Windup==Strike.Blade && best<2.85f || target.Windup==Strike.Flame && best<4.2f)) &&
                (State.Difficulty>=2 || (State.Difficulty==1 ? cycle!=1 : cycle==2)) && State.Time>=p.GuardReady;
            if (style==0 && p.Hp <= 48 && known && best < 2.5f && State.Time >= memory.NextGamble && p.Windup == Strike.None)
            {
                memory.GambleUntil = State.Time + 1.78f;
                memory.NextGamble = State.Time + 5.5f;
            }
            bool gamble = State.Time < memory.GambleUntil;
            bool fire=gamble ? p.SightPower==3 && p.EarPower==3 && !p.GambitSpent : Room.Sin(rhythm*2.9f+p.Id)>.44f-.46f*State.Difficulty;
            bool cast=!gamble && known && aligned && p.SightPower>0 && best<Powers.Range[p.SightPower] && State.Time>=p.FlameReady && State.Time>=p.NextAttack && p.Windup==Strike.None;
            if(State.Difficulty>=2 && known && p.SightPower==3 && p.Ear<3 && State.Time-memory.At<.75f)
                cast |= State.Flames.Exists(b=>b.Owner==p.Id && !b.Returned && b.Tier==3 &&
                    Room.Len(memory.X-b.X,memory.Z-b.Z)<1.55f && Math.Abs(memory.Height+1-b.Y)<1.45f);
            bool launch=!guard && p.EarPower>0 && ear>0 && State.Time>=p.WingReady && p.Altitude<.12f &&
                (threat || incoming || known && best<9 && (cycle%2==0 || style==3) && (Room.Len(p.X-goal.X,p.Z-goal.Z)>1.5f || best<3));
            bool cut=p.WingTier>=2 && !p.AirCutSpent && State.Time-p.WingAt>.23f && State.Time>=memory.NextCut && known && best<8 && (threat || cycle%2==0);
            if(cut) memory.NextCut=State.Time+.65f;
            if(cut && !threat && best>1.3f) {gx=ax/best;gz=az/best;}
            bool jump=p.WingTier==0 && State.Time>=memory.NextJump && p.Altitude<.04f && inFight &&
                ((threat && !guard && !evade) || dueling && best>3 && best<9 && cycle%3==1);
            bool climbJump=foraging && memory.Climbing && p.WingTier==0 && State.Time>=memory.NextJump && p.Altitude<2.89f && Math.Abs(p.Vertical)<.05f && Math.Abs(p.Altitude-Room.Support(p.X,p.Z,.31f,State.Site))<.04f;
            jump|=climbJump;
            if(jump) memory.NextJump=State.Time+(climbJump ? .44f : 1.48f+(p.Id%2)*.3f);
            if(p.WingTier>0 && !dueling && known && best>2.8f && best<8.5f)
            {
                float direction=(p.Id+State.Round)%2==0 ? -1 : 1;
                gx= .45f*gx+.78f*direction*az/best;
                gz= .45f*gz-.78f*direction*ax/best;
            }
            bool block=!evade && !gamble && (guard || reads && State.Difficulty>=2 && target.Windup!=Strike.None && best<3.3f && p.CounterUntil<=State.Time && cycle!=0);
            int nearby=State.Rule==Rule.Survival && (p.Sight<2 || memory.SupplyId>=0) ? Field.Nearby(State,p) : -1;
            int weapon=block || guard || opening && best<3.4f || best<(p.WingTier>0 ? 3.2f : 2.14f) ? 0 : (p.Weapons&4)!=0 && best<8 ? 2 : (p.Weapons&2)!=0 ? 1 : (p.Weapons&4)!=0 ? 2 : 0;
            bool mending=State.Rule==Rule.Survival && p.Kits>0 && (p.MendUntil>0 || p.Hp<=148 && State.Time-p.LastHit>1.1f && (!known || best>4.6f));
            if(mending) {cast=launch=cut=jump=guard=evade=block=false;}
            bool attack=!mending && !guard && !evade && known && aligned && fire && !(p.WingTier>=2 && best>3.2f && best<5.8f) && (weapon!=0 || best<2.9f || gamble);
            bool useTool=known && p.Tool==Supply.Wave && best<4.7f || p.Tool==Supply.Anchor && (p.AnchorUntil>State.Time ? State.Time-p.LastHit<.45f && Room.Len(p.X-p.AnchorX,p.Z-p.AnchorZ)>3.5f : known && best<12);
            return new Command
            {
                Yaw=yaw,
                Pitch=p.WingTier>0 && best<3.15f && known ? -.48f : known ? (float)Math.Atan2(memory.Height-p.Altitude-.18f,Math.Max(.8f,best)) : 0,
                Side = evade ? (p.Id % 2 == 0 ? -1 : 1) : gx * Room.Cos(yaw) - gz * Room.Sin(yaw),
                Forward = evade ? 0 : gx * Room.Sin(yaw) + gz * Room.Cos(yaw),
                Sight=gamble ? 3 : sight,
                Ear=gamble ? 3 : State.Flames.Exists(b=>b.Owner==p.Id && b.Returned) ? Math.Max(2,ear) : Math.Max(p.WingTier,ear),
                Weapon=weapon, Collect=p.SeenCollect+(nearby>=0 ? 1 : 0), Tool=p.SeenTool+(useTool && !mending ? 1 : 0), Mend=p.SeenMend+(mending && p.MendUntil<=0 ? 1 : 0),
                Cast=lastCast[p.Id]+(cast ? 1:0),
                Wing=p.SeenWing+(launch || cut ? 1:0),
                Jump=p.SeenJump+(jump ? 1:0),
                Trigger=lastTrigger[p.Id]+(attack && p.Windup==Strike.None && State.Time>=p.NextAttack ? 1:0),
                Block=block,
                Dash = lastDash[p.Id] + (evade ? 1 : 0),
                Guard = lastGuard[p.Id] + (guard ? 1 : 0),
                Decoy = lastDecoy[p.Id] + (!p.DecoySpent && known && best < 6 && cycle == 3 && State.Difficulty > 0 ? 1 : 0),
                Fire=attack
            };
        }
    }
}
