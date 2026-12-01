using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace Janhyang
{
    public enum Role
    {
        Menu,
        Practice,
        Training,
        Host,
        Joining,
        Guest,
        Dedicated
    }

    public static class Wire
    {
        public const int Port = 39467;
        public const byte Protocol = 7;
        public const int InternetPort = 39468;
        public const byte Welcome = 1, Input = 2, Snapshot = 3, Reject = 4, Knock = 5;
        public static byte[] Packet(byte type, Action<BinaryWriter> fill)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(type);
                fill(w);
                w.Flush();
                return ms.ToArray();
            }
        }

        public static byte[] InputPacket(int match, int round, Command c)
        {
            return Packet(Input, delegate (BinaryWriter w)
            {
                w.Write(match);
                w.Write(round);
                w.Write(c.Side);
                w.Write(c.Forward);
                w.Write(c.Yaw);
                w.Write(c.Pitch);
                w.Write((byte)c.Sight);
                w.Write((byte)c.Ear);
                w.Write((byte)c.Weapon);
                w.Write(c.Quiet);
                w.Write(c.Fire);
                w.Write(c.Trigger);
                w.Write(c.Guard);
                w.Write(c.Dash);
                w.Write(c.Rematch);
                w.Write(c.Decoy);
                w.Write(c.LobbyAction);
                w.Write(c.SiteChoice);
                w.Write(c.RuleChoice);
                w.Write(c.Stamp);
                w.Write(c.Cast);w.Write(c.Wing);w.Write(c.Block);
                w.Write(c.TargetChoice);w.Write(c.Jump);w.Write(c.Collect);w.Write(c.Tool);w.Write(c.Mend);w.Write(c.Pulse);w.Write(c.Ultimate);
            });
        }

        public static Command ReadCommand(BinaryReader r)
        {
            return new Command
            {
                Side = r.ReadSingle(),
                Forward = r.ReadSingle(),
                Yaw = r.ReadSingle(),
                Pitch = r.ReadSingle(),
                Sight = r.ReadByte(),
                Ear = r.ReadByte(),
                Weapon = r.ReadByte(),
                Quiet = r.ReadBoolean(),
                Fire = r.ReadBoolean(),
                Trigger = r.ReadInt32(),
                Guard = r.ReadInt32(),
                Dash = r.ReadInt32(),
                Rematch = r.ReadBoolean(),
                Decoy = r.ReadInt32(),
                LobbyAction = r.ReadByte(),
                SiteChoice = r.ReadByte(),
                RuleChoice = r.ReadByte(),
                Stamp = r.ReadInt32(), Cast=r.ReadInt32(),Wing=r.ReadInt32(),Block=r.ReadBoolean(),TargetChoice=r.ReadByte(),Jump=r.ReadInt32(),Collect=r.ReadInt32(),Tool=r.ReadInt32(),Mend=r.ReadInt32(),Pulse=r.ReadInt32(),Ultimate=r.ReadInt32()
            };
        }

        public static byte[] SnapshotOf(RoundState s)
        {
            return Packet(Snapshot, delegate (BinaryWriter w)
            {
                w.Write((byte)s.Phase);
                w.Write(s.Time);
                w.Write(s.Until);
                w.Write(s.Control);
                w.Write(s.Round);
                w.Write(s.Match);
                w.Write((sbyte)s.Controller);
                w.Write((sbyte)s.Winner);
                w.Write(s.ByGoal);
                w.Write((byte)s.Site);
                w.Write((byte)s.Rule);
                w.Write((byte)s.Difficulty);
                w.Write((byte)s.Gate);
                w.Write((sbyte)s.Carrier);
                w.Write((byte)s.Leader);
                w.Write(s.CoreX);
                w.Write(s.CoreZ);
                w.Write((byte)s.TargetScore);w.Write(s.ObjectiveOpens);w.Write(s.Taken);
                foreach (var p in s.Fighters)
                {
                    w.Write(p != null);
                    if (p == null)
                        continue;
                    w.Write((byte)p.Id);
                    w.Write((byte)p.Score);
                    w.Write((short)p.Hp);
                    w.Write((short)p.MaxHp);
                    w.Write((byte)p.Sight);
                    w.Write((byte)p.Ear);
                    w.Write((byte)p.SightPower);
                    w.Write((byte)p.EarPower);
                    w.Write((byte)p.Weapon);
                    w.Write(p.Bot);
                    w.Write(p.Moving);
                    w.Write(p.Fast);
                    w.Write(p.GambitSpent);
                    w.Write(p.X);
                    w.Write(p.Z);
                    w.Write(p.Yaw);
                    w.Write(p.Pitch);
                    w.Write(p.SightAt);
                    w.Write(p.EarAt);
                    w.Write(p.NextAttack);
                    w.Write(p.LastAttack);
                    w.Write(p.LastHit);
                    w.Write((byte)p.Windup);
                    w.Write((byte)p.LastStrike);
                    w.Write(p.StrikeAt);
                    w.Write(p.StrikeYaw);
                    w.Write(p.StrikePitch);
                    w.Write(p.GuardUntil);
                    w.Write(p.GuardReady);
                    w.Write(p.DashUntil);
                    w.Write(p.DashReady);
                    w.Write(p.LastContact);
                    w.Write(p.LastParry);
                    w.Write(p.Damage);
                    w.Write(p.Knockouts);
                    w.Write(p.Parries);
                    w.Write(p.HoldSeconds);
                    w.Write(p.RematchReady);
                    w.Write(p.DecoySpent);
                    w.Write(p.DecoyUntil);
                    w.Write(p.DecoyX);
                    w.Write(p.DecoyZ);
                    w.Write(p.Bursts);
                    w.Write(p.Deliveries);
                    w.Write(p.InputStamp);
                    w.Write(p.DashX);
                    w.Write(p.DashZ);
                    w.Write(p.Altitude);w.Write(p.WingAt);w.Write(p.WingUntil);w.Write(p.WingReady);w.Write(p.FlameReady);
                    w.Write(p.Poise);w.Write(p.BrokenUntil);w.Write(p.CounterUntil);w.Write(p.LastBlade);
                    w.Write((byte)p.WingTier);w.Write((byte)p.CastTier);w.Write((byte)p.Combo);w.Write(p.Blocking);
                    w.Write(p.VelX);w.Write(p.VelZ);w.Write(p.Vertical);w.Write(p.PushX);w.Write(p.PushZ);
                    w.Write(p.TravelPhase);w.Write(p.LastLanding);w.Write(p.WingBase);w.Write(p.LastGround);
                    w.Write(p.AirCutUntil);w.Write(p.AirX);w.Write(p.AirZ);w.Write(p.WhiffUntil);w.Write(p.LinkUntil);
                    w.Write(p.WallSpent);w.Write(p.AirCutSpent);w.Write(p.SeenJump);w.Write(p.SeenWing);w.Write(p.SeenDash);
                    w.Write((byte)p.Weapons);w.Write((byte)p.Tool);w.Write((byte)p.Charges);w.Write((byte)p.LastFind);w.Write(p.FoundAt);
                    w.Write(p.AnchorUntil);w.Write(p.AnchorX);w.Write(p.AnchorY);w.Write(p.AnchorZ);
                    w.Write(p.Finds);w.Write(p.Healed);w.Write(p.ToolUses);w.Write((byte)p.Kits);w.Write(p.MendUntil);
                    w.Write(p.BurnUntil);w.Write((byte)p.AirCutsLeft);
                    w.Write(p.ParryPerfectUntil);w.Write(p.StunUntil);w.Write(p.MarkedUntil);w.Write(p.SlowUntil);w.Write(p.PulseReady);w.Write(p.UltCharge);w.Write(p.UltUntil);
                    p.Stats.Write(w);
                }
                w.Write((byte)s.Flames.Count);
                foreach(var b in s.Flames)
                {
                    w.Write(b.Id);w.Write((byte)b.Owner);w.Write((byte)b.Tier);
                    w.Write(b.X);w.Write(b.Y);w.Write(b.Z);w.Write(b.VX);w.Write(b.VY);w.Write(b.VZ);
                    w.Write(b.Left);w.Write(b.Returned);
                }
                w.Write((ushort)s.Events.Count);
                foreach (var e in s.Events)
                {
                    w.Write(e.Id);
                    w.Write((byte)e.Actor);
                    w.Write((byte)e.Kind);
                    w.Write(e.X);
                    w.Write(e.Y);
                    w.Write(e.Z);
                    w.Write(e.Yaw);
                    w.Write(e.Time);
                    w.Write((byte)e.Variant);
                    if (e.Kind == SoundKind.Shot || e.Kind==SoundKind.FireCast || e.Kind==SoundKind.Recall || e.Kind==SoundKind.Scatter || e.Kind==SoundKind.FlameSlash || e.Kind==SoundKind.EchoPulse)
                    {
                        w.Write(e.EndX);
                        w.Write(e.EndY);
                        w.Write(e.EndZ);
                    }
                }
            });
        }

        public static RoundState ReadState(BinaryReader r)
        {
            var s = new RoundState
            {
                Phase = (Phase)r.ReadByte(),
                Time = r.ReadSingle(),
                Until = r.ReadSingle(),
                Control = r.ReadSingle(),
                Round = r.ReadInt32(),
                Match = r.ReadInt32(),
                Controller = r.ReadSByte(),
                Winner = r.ReadSByte(),
                ByGoal = r.ReadBoolean(),
                Site = r.ReadByte(),
                Rule = (Rule)r.ReadByte(),
                Difficulty = r.ReadByte(),
                Gate = r.ReadByte(),
                Carrier = r.ReadSByte(),
                Leader = r.ReadByte(),
                CoreX = r.ReadSingle(),
                CoreZ = r.ReadSingle(),TargetScore=r.ReadByte(),ObjectiveOpens=r.ReadSingle(),Taken=r.ReadUInt32()
            };
            if (s.Site >= Venue.All.Length || s.Rule > Rule.Survival || (s.Rule==Rule.Survival)!=(s.Site==Venue.Harbor) || s.Difficulty > 3 || (s.Rule==Rule.Survival ? s.TargetScore!=1 : s.TargetScore!=3 && s.TargetScore!=5 && s.TargetScore!=7) || s.Gate > 2 ||
                s.Carrier < -1 || s.Carrier > 2 || s.Leader > 2 || s.Winner < -1 || s.Winner > 2 ||
                s.Controller < -1 || s.Controller > 2 || s.Phase > Phase.MatchOver || (s.Phase == Phase.MatchOver && s.Rule!=Rule.Survival && s.Winner < 0))
                throw new InvalidDataException();
            for (int i = 0; i < 3; i++)
                if (r.ReadBoolean())
                {
                    var p = new Fighter
                    {
                        Id = r.ReadByte(),
                        Score = r.ReadByte(),
                        Hp = r.ReadInt16(),
                        MaxHp = r.ReadInt16(),
                        Sight = r.ReadByte(),
                        Ear = r.ReadByte(),
                        SightPower = r.ReadByte(),
                        EarPower = r.ReadByte(),
                        Weapon = r.ReadByte(),
                        Bot = r.ReadBoolean(),
                        Moving = r.ReadBoolean(),
                        Fast = r.ReadBoolean(),
                        GambitSpent = r.ReadBoolean(),
                        X = r.ReadSingle(),
                        Z = r.ReadSingle(),
                        Yaw = r.ReadSingle(),
                        Pitch = r.ReadSingle(),
                        SightAt = r.ReadSingle(),
                        EarAt = r.ReadSingle(),
                        NextAttack = r.ReadSingle(),
                        LastAttack = r.ReadSingle(),
                        LastHit = r.ReadSingle(),
                        Windup = (Strike)r.ReadByte(),
                        LastStrike = (Strike)r.ReadByte(),
                        StrikeAt = r.ReadSingle(),
                        StrikeYaw = r.ReadSingle(),
                        StrikePitch = r.ReadSingle(),
                        GuardUntil = r.ReadSingle(),
                        GuardReady = r.ReadSingle(),
                        DashUntil = r.ReadSingle(),
                        DashReady = r.ReadSingle(),
                        LastContact = r.ReadSingle(),
                        LastParry = r.ReadSingle(),
                        Damage = r.ReadInt32(),
                        Knockouts = r.ReadInt32(),
                        Parries = r.ReadInt32(),
                        HoldSeconds = r.ReadSingle(),
                        RematchReady = r.ReadBoolean(),
                        DecoySpent = r.ReadBoolean(),
                        DecoyUntil = r.ReadSingle(),
                        DecoyX = r.ReadSingle(),
                        DecoyZ = r.ReadSingle(),
                        Bursts = r.ReadInt32(),
                        Deliveries = r.ReadInt32(),
                        InputStamp = r.ReadInt32(),
                        DashX = r.ReadSingle(),
                        DashZ = r.ReadSingle(),
                        Altitude=r.ReadSingle(),WingAt=r.ReadSingle(),WingUntil=r.ReadSingle(),WingReady=r.ReadSingle(),FlameReady=r.ReadSingle(),
                        Poise=r.ReadSingle(),BrokenUntil=r.ReadSingle(),CounterUntil=r.ReadSingle(),LastBlade=r.ReadSingle(),
                        WingTier=r.ReadByte(),CastTier=r.ReadByte(),Combo=r.ReadByte(),Blocking=r.ReadBoolean(),
                        VelX=r.ReadSingle(),VelZ=r.ReadSingle(),Vertical=r.ReadSingle(),PushX=r.ReadSingle(),PushZ=r.ReadSingle(),
                        TravelPhase=r.ReadSingle(),LastLanding=r.ReadSingle(),WingBase=r.ReadSingle(),LastGround=r.ReadSingle(),
                        AirCutUntil=r.ReadSingle(),AirX=r.ReadSingle(),AirZ=r.ReadSingle(),WhiffUntil=r.ReadSingle(),LinkUntil=r.ReadSingle(),
                        WallSpent=r.ReadBoolean(),AirCutSpent=r.ReadBoolean(),SeenJump=r.ReadInt32(),SeenWing=r.ReadInt32(),SeenDash=r.ReadInt32(),
                        Weapons=r.ReadByte(),Tool=(Supply)r.ReadByte(),Charges=r.ReadByte(),LastFind=(Supply)r.ReadByte(),FoundAt=r.ReadSingle(),
                        AnchorUntil=r.ReadSingle(),AnchorX=r.ReadSingle(),AnchorY=r.ReadSingle(),AnchorZ=r.ReadSingle(),
                        Finds=r.ReadInt32(),Healed=r.ReadInt32(),ToolUses=r.ReadInt32(),Kits=r.ReadByte(),MendUntil=r.ReadSingle(),
                        BurnUntil=r.ReadSingle(),AirCutsLeft=r.ReadByte(),
                        ParryPerfectUntil=r.ReadSingle(),StunUntil=r.ReadSingle(),MarkedUntil=r.ReadSingle(),SlowUntil=r.ReadSingle(),PulseReady=r.ReadSingle(),UltCharge=r.ReadSingle(),UltUntil=r.ReadSingle(),
                        Stats=SenseStats.Read(r)
                    };
                    if (p.Id != i || p.Sight > 3 || p.Ear > 3 || p.EarPower>3 || p.SightPower>3 || p.WingTier>3 || p.CastTier>3 || p.Combo>3 ||
                        p.Tool>Supply.Anchor || p.LastFind>Supply.Anchor || p.Kits>1 || !Room.Finite(p.MendUntil) || p.Weapons>7 || p.Weapon>2 || p.Charges>2 || p.Hp<0 || p.MaxHp<1 || p.Hp>p.MaxHp || !Room.Finite(p.AnchorUntil) || !Room.Finite(p.AnchorX) || !Room.Finite(p.AnchorY) || !Room.Finite(p.AnchorZ) ||
                        !Room.Finite(p.Altitude) || !Room.Finite(p.X) || !Room.Finite(p.Z) || !Room.Finite(p.VelX) || !Room.Finite(p.VelZ) || !Room.Finite(p.Vertical) || !Room.Finite(p.PushX) || !Room.Finite(p.PushZ) || !Room.Finite(p.TravelPhase))
                        throw new InvalidDataException();
                    s.Fighters[i] = p;
                }

            int flames=r.ReadByte();
            if(flames>12) throw new InvalidDataException();
            for(int i=0;i<flames;i++)
            {
                var b=new Fireball {Id=r.ReadInt32(),Owner=r.ReadByte(),Tier=r.ReadByte(),X=r.ReadSingle(),Y=r.ReadSingle(),Z=r.ReadSingle(),VX=r.ReadSingle(),VY=r.ReadSingle(),VZ=r.ReadSingle(),Left=r.ReadSingle(),Returned=r.ReadBoolean()};
                if(b.Owner>2 || b.Tier<2 || b.Tier>3 || !Room.Finite(b.X) || !Room.Finite(b.Y) || !Room.Finite(b.Z) ||
                    !Room.Finite(b.VX) || !Room.Finite(b.VY) || !Room.Finite(b.VZ) || !Room.Finite(b.Left) || b.Left<-.001f || b.Left>Powers.Range[b.Tier]+.001f) throw new InvalidDataException();
                s.Flames.Add(b);
            }
            int count = r.ReadUInt16();
            if (count > 256)
                throw new InvalidDataException();
            for (int i = 0; i < count; i++)
            {
                var e = new Cue
                {
                    Id = r.ReadInt32(),
                    Actor = r.ReadByte(),
                    Kind = (SoundKind)r.ReadByte(),
                    X = r.ReadSingle(),
                    Y = r.ReadSingle(),
                    Z = r.ReadSingle(),
                    Yaw = r.ReadSingle(),
                    Time = r.ReadSingle(), Variant=r.ReadByte()
                };
                if (e.Actor > 2 || e.Kind > SoundKind.HitMarker || e.Variant>(e.Kind==SoundKind.Pickup ? 5 : 3))
                    throw new InvalidDataException();
                if (e.Kind == SoundKind.Shot || e.Kind==SoundKind.FireCast || e.Kind==SoundKind.Recall || e.Kind==SoundKind.Scatter || e.Kind==SoundKind.FlameSlash || e.Kind==SoundKind.EchoPulse)
                {
                    e.EndX = r.ReadSingle();
                    e.EndY = r.ReadSingle();
                    e.EndZ = r.ReadSingle();
                }
                s.Events.Add(e);
            }

            return s;
        }
    }

    sealed class Peer : IDisposable
    {
        readonly TcpClient socket;
        readonly Stream transport;
        readonly ConcurrentQueue<byte[]> messages = new ConcurrentQueue<byte[]>();
        readonly AutoResetEvent ready = new AutoResetEvent(false);
        readonly object gate = new object ();
        byte[] pending;
        int queued;
        volatile bool closed;
        public bool Closed
        {
            get
            {
                return closed;
            }
        }

        public Peer(TcpClient client, Stream secured = null)
        {
            socket = client;
            transport = secured ?? client.GetStream();
            if (socket != null)
            {
                socket.NoDelay = true;
                socket.ReceiveTimeout = 15000;
                socket.SendTimeout = 2500;
            }
            Background(Read);
            Background(Write);
        }

        internal static void Background(ThreadStart f)
        {
            var t = new Thread(f);
            t.IsBackground = true;
            t.Start();
        }

        internal static void ReadAll(Stream s, byte[] b, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int n = s.Read(b, offset, count - offset);
                if (n == 0)
                    throw new EndOfStreamException();
                offset += n;
            }
        }

        void Read()
        {
            try
            {
                var stream = transport;
                byte[] head = new byte[2];
                while (!closed)
                {
                    ReadAll(stream, head, 2);
                    int n = head[0] + head[1] * 256;
                    if (n == 0 || n > 16384)
                        break;
                    var data = new byte[n];
                    ReadAll(stream, data, n);
                    if (Interlocked.Increment(ref queued) > 180)
                        break;
                    messages.Enqueue(data);
                }
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                Dispose();
            }
        }

        void Write()
        {
            try
            {
                var stream = transport;
                while (!closed)
                {
                    ready.WaitOne(500);
                    byte[] data;
                    lock (gate)
                    {
                        data = pending;
                        pending = null;
                    }

                    if (data != null)
                    {
                        byte[] frame = new byte[data.Length + 2];
                        frame[0] = (byte)data.Length;
                        frame[1] = (byte)(data.Length >> 8);
                        Buffer.BlockCopy(data, 0, frame, 2, data.Length);
                        stream.Write(frame, 0, frame.Length);
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                Dispose();
                ready.Dispose();
            }
        }

        public static void Immediate(TcpClient c, byte[] data, Stream secured = null)
        {
            c.SendTimeout = 600;
            byte[] frame = new byte[data.Length + 2];
            frame[0] = (byte)data.Length;
            frame[1] = (byte)(data.Length >> 8);
            Buffer.BlockCopy(data, 0, frame, 2, data.Length);
            (secured ?? c.GetStream()).Write(frame, 0, frame.Length);
        }

        public void Send(byte[] data)
        {
            lock (gate)
            {
                if (closed)
                    return;
                pending = data;
                ready.Set();
            }
        }

        public bool Next(out byte[] data)
        {
            if (messages.TryDequeue(out data))
            {
                Interlocked.Decrement(ref queued);
                return true;
            }

            return false;
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (closed)
                    return;
                closed = true;
                try
                {
                    if (socket != null) socket.Close();
                    transport.Dispose();
                }
                catch (SocketException)
                {
                }
                catch (IOException) { }

                ready.Set();
            }
        }
    }

    public partial class Session : IDisposable
    {
        const float Step = 1f / 60;
        public Role RoleNow { get; private set; }
        public int LocalId { get; private set; }
        public RoundState State { get; private set; }

        public string Notice = "";
        public int Port { get; private set; }
        public string Code { get; private set; }
        public bool IsLeader { get { return RoleNow == Role.Host || (RoleNow == Role.Guest && !string.IsNullOrEmpty(Code) && State != null && State.Leader == LocalId); } }

        public Command Local = new Command();
        public readonly LanRooms Rooms = new LanRooms();
        public bool Suspended;
        public bool Offline { get { return RoleNow == Role.Practice || RoleNow == Role.Training; } }
        Arena arena;
        readonly Peer[] peers = new Peer[3];
        TcpListener listener;
        Peer server;
        float accumulator, networkTimer;
        RoundState previousSnapshot, display;
        readonly GuestMotion motion = new GuestMotion();
        float sinceSnapshot;
        int seenRound = -1, seenMatch = -1;
        sealed class Dial
        {
            public TcpClient Socket;
            public Stream Transport;
            public string Error;
            public int Version;
        }

        readonly ConcurrentQueue<Dial> dials = new ConcurrentQueue<Dial>();
        int version;
        readonly object dialLock = new object ();
        public Fighter Me
        {
            get
            {
                return LocalId >= 0 && State != null ? State.Fighters[LocalId] : null;
            }
        }

        public RoundState DisplayState()
        {
            if (RoleNow != Role.Guest || display == null)
                return State;
            if (previousSnapshot != null)
            {
                float interval = State.Time - previousSnapshot.Time;
                float t = Room.Clamp(sinceSnapshot / interval, 0, 1);
                display.Time = State.Time + Math.Min(sinceSnapshot, interval);
                for (int i = 0; i < display.Fighters.Length; i++)
                {
                    Fighter before = previousSnapshot.Fighters[i], after = State.Fighters[i], shown = display.Fighters[i];
                    if (before == null || after == null || before.Alive != after.Alive || Room.Len(after.X - before.X, after.Z - before.Z) > 2.5f)
                        continue;
                    shown.X = before.X + (after.X - before.X) * t;
                    shown.Z = before.Z + (after.Z - before.Z) * t;
                    shown.Altitude=before.Altitude+(after.Altitude-before.Altitude)*t;
                    shown.TravelPhase=before.TravelPhase+(after.TravelPhase-before.TravelPhase)*t;
                    shown.Yaw = Room.Wrap(before.Yaw + Room.Wrap(after.Yaw - before.Yaw) * t);
                }
                for(int i=0;i<display.Flames.Count;i++)
                {
                    var after=State.Flames[i];
                    var shown=display.Flames[i];
                    foreach(var before in previousSnapshot.Flames)
                    {
                        if(before.Id!=after.Id || before.Owner!=after.Owner || before.Returned!=after.Returned) continue;
                        shown.X=before.X+(after.X-before.X)*t;
                        shown.Y=before.Y+(after.Y-before.Y)*t;
                        shown.Z=before.Z+(after.Z-before.Z)*t;
                        shown.Left=before.Left+(after.Left-before.Left)*t;
                        break;
                    }
                }
            }
            if (motion.Active)
                motion.Present(display.Fighters[LocalId],State.Site);
            return display;
        }

        void AcceptSnapshot(RoundState next)
        {
            if(friend!=null) friend.Heartbeat.Restart();
            if (Local.LobbyAction == 3 && next.Site == Local.SiteChoice && (byte)next.Rule == Local.RuleChoice && next.TargetScore==Local.TargetChoice)
                Local.LobbyAction = 0;
            if (State != null && (State.Leader != next.Leader || State.Phase != next.Phase)) Local.LobbyAction = 0;
            previousSnapshot = State != null && State.Match == next.Match && State.Round == next.Round &&
                State.Phase == Phase.Playing && next.Phase == Phase.Playing &&
                next.Time > State.Time && next.Time - State.Time <= .2f ? State : null;
            State = next;
            display = next.Phase == Phase.Playing ? next.ForDisplay() : null;
            sinceSnapshot = 0;
            ResetInputForRound();
            motion.Accept(next, Me, Local, previousSnapshot != null);
        }

        public Session()
        {
            RoleNow = Role.Menu;
            LocalId = -1;
        }

        public static string Address()
        {
            try
            {
                foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback || adapter.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;
                    var info = adapter.GetIPProperties();
                    bool routed = false;
                    foreach (var gateway in info.GatewayAddresses)
                        if (gateway.Address.AddressFamily == AddressFamily.InterNetwork && !gateway.Address.Equals(IPAddress.Any))
                            routed = true;
                    if (!routed)
                        continue;
                    foreach (var v in info.UnicastAddresses)
                        if (v.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(v.Address))
                            return v.Address.ToString();
                }
            }
            catch (NetworkInformationException)
            {
            }
            catch (NotImplementedException)
            {
            }
            catch (PlatformNotSupportedException)
            {
            }

            try
            {
                foreach (var a in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a) && !a.ToString().StartsWith("169.254."))
                        return a.ToString();
            }
            catch (SocketException)
            {
            }

            return "127.0.0.1";
        }

        void CreateLocalArena(Role role)
        {
            arena = new Arena(Guid.NewGuid().GetHashCode());
            if(role==Role.Host) arena.Configure(Venue.Harbor,Rule.Survival,1,1);
            State = arena.State;
            arena.Add(0, false);
            RoleNow = role;
            LocalId = 0;
            Local = new Command();
        }

        public void Practice(int site = 0, Rule rule = Rule.Control, int difficulty = 1,int target=3,int opponents=2)
        {
            Leave();
            CreateLocalArena(Role.Practice);
            arena.Configure(site, rule, difficulty,target);
            arena.Add(1, true);
            if(opponents>1) arena.Add(2, true);
            Start();
        }

        public void Train(bool powerLab = false,bool relayDrill = false,bool pressure=false)
        {
            Leave();
            CreateLocalArena(Role.Training);
            arena.StartTraining(powerLab,relayDrill,pressure);
            ResetInputForRound();
        }

        public void StartGauntlet(MetaBonuses? bonuses = null)
        {
            Leave();
            CreateLocalArena(Role.Practice);
            arena.StartGauntlet(bonuses);
            ResetInputForRound();
        }

        public void StartEndless(int site = Venue.BellCourt, MetaBonuses? bonuses = null)
        {
            Leave();
            CreateLocalArena(Role.Practice);
            arena.StartEndless(site, bonuses);
            ResetInputForRound();
        }

        public bool PickRelic(int slot)
        {
            if (arena == null) return false;
            bool ok = arena.PickRelic(slot);
            if (ok) ResetInputForRound();
            return ok;
        }

        public bool Host(int port)
        {
            Leave();
            try
            {
                for(int attempt=0; ;attempt++)
                {
                    listener=new TcpListener(IPAddress.Any,port);
                    listener.Start(4);
                    Port=((IPEndPoint)listener.LocalEndpoint).Port;
                    if(Rooms.Advertise(Port) || port!=0) break;
                    listener.Stop();
                    if(attempt==9) throw new SocketException((int)SocketError.AddressAlreadyInUse);
                }
                CreateLocalArena(Role.Host);
                return true;
            }
            catch (SocketException error)
            {
                Leave();
                Notice = "방을 열 수 없습니다. 네트워크 오류 " + error.NativeErrorCode + ". 같은 PC에서 이미 방을 열었는지 확인하세요.";
                return false;
            }
        }

        public void Join(string address)
        {
            Leave();
            string raw = (address ?? "").Trim();
            int port = Wire.Port;
            string host = raw;
            int colon = raw.LastIndexOf(':');
            if (colon >= 0)
            {
                host = raw.Substring(0, colon);
                if (!int.TryParse(raw.Substring(colon + 1), out port))
                    port = 0;
            }

            if (string.IsNullOrWhiteSpace(host) || host.Length > 253 || port < 1 || port > 65535)
            {
                Notice = "방장 화면에 표시된 주소를 입력하세요.";
                return;
            }

            Connect(host, port, null, "");
        }

        public void JoinOnline(string address, string code, bool create)
        {
            Leave();
            Uri endpoint;
            code = (code ?? "").Trim().ToUpperInvariant();
            if (!RoomInvite.Endpoint(address, out endpoint)) { Notice = "전용 서버의 주소를 입력하세요."; return; }
            if (!create && !RoomInvite.Valid(code)) { Notice = "초대 코드 여섯 자리를 확인하세요."; return; }
            Connect(endpoint.DnsSafeHost, endpoint.Port < 0 ? Wire.InternetPort : endpoint.Port, endpoint, create ? "" : code);
        }

        void Connect(string host, int port, Uri endpoint, string code)
        {
            int my = version;
            RoleNow = Role.Joining;
            Port = port;
            Peer.Background(delegate
            {
                var result = new Dial
                {
                    Version = my
                };
                var c = new TcpClient(endpoint != null && endpoint.HostNameType == UriHostNameType.IPv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork);
                try
                {
                    var ar = c.BeginConnect(host, port, null, null);
                    using (var handle = ar.AsyncWaitHandle)
                    {
                        if (!handle.WaitOne(4000))
                            throw new TimeoutException();
                        c.EndConnect(ar);
                    }

                    if (endpoint != null) result.Transport = RoomInvite.Open(c, endpoint, code);
                    result.Socket = c;
                }
                catch (SocketException ex)
                {
                    c.Close();
                    result.Error = "방에 연결하지 못했습니다. 주소와 네트워크를 확인하세요. (" + ex.ErrorCode + ")";
                }
                catch (System.Security.Authentication.AuthenticationException)
                {
                    c.Close();
                    result.Error = "서버 인증서를 확인할 수 없습니다. 주소와 TLS 설정을 확인하세요.";
                }
                catch (Exception)
                {
                    c.Close();
                    result.Error = "연결하지 못했습니다. 방 주소와 네트워크를 확인하세요.";
                }

                lock (dialLock)
                {
                    if (my == version)
                        dials.Enqueue(result);
                    else if (result.Socket != null)
                        result.Socket.Close();
                }
            });
        }

        public bool Start()
        {
            if (RoleNow == Role.Guest && IsLeader && State.Count >= 2 && State.Phase == Phase.Lobby)
            {
                if (Local.LobbyAction != 3) { Local.SiteChoice = (byte)State.Site; Local.RuleChoice = (byte)State.Rule;Local.TargetChoice=(byte)State.TargetScore; }
                Local.LobbyAction = 1;
                return true;
            }
            if (arena == null)
                return false;
            bool ok = arena.Start();
            if (ok)
            {
                Suspended = false;
                ResetInputForRound();
            }

            return ok;
        }

        public void ToggleRematch()
        {
            if (State != null && State.Phase == Phase.MatchOver)
                Local.Rematch = !Local.Rematch;
        }

        public void ReturnToLobby()
        {
            if (RoleNow == Role.Host && arena.ReturnToLobby())
                ResetInputForRound();
            else if (RoleNow == Role.Guest && IsLeader && State.Phase == Phase.MatchOver)
                Local.LobbyAction = 2;
        }

        public void Choose(int site, Rule rule,int target=0)
        {
            if (!IsLeader || State.Phase != Phase.Lobby) return;
            if(target==0) target=Local.LobbyAction==3 ? Local.TargetChoice : State.TargetScore;
            site=rule==Rule.Survival ? Venue.Harbor : Math.Min(Venue.BellCourt,site);
            target=rule==Rule.Survival ? 1 : target==5 || target==7 ? target : 3;
            if (RoleNow == Role.Host) arena.Configure(site, rule, 1,target);
            else { Local.SiteChoice = (byte)site; Local.RuleChoice = (byte)rule;Local.TargetChoice=(byte)target; Local.LobbyAction = 3; }
        }

        internal void OpenDedicated(string code)
        {
            arena = new Arena();
            arena.Configure(Venue.Harbor,Rule.Survival,1,1);
            State = arena.State;
            RoleNow = Role.Dedicated;
            Code = code;
        }

        internal void AcceptSeat(TcpClient c, Stream transport)
        {
            int first = RoleNow == Role.Dedicated ? 0 : 1;
            int id = Array.FindIndex(peers, first, p => p == null);
            if (id < 0 || State.Phase != Phase.Lobby)
            {
                try { Peer.Immediate(c, Wire.Packet(Wire.Reject, w => w.Write((byte)(id < 0 ? 1 : 2))), transport); }
                finally { c.Close(); }
                return;
            }
            try
            {
                Peer.Immediate(c, Wire.Packet(Wire.Welcome, w => { w.Write(Wire.Protocol); w.Write((byte)id); w.Write(Code ?? ""); }), transport);
                if (State.Count == 0) State.Leader = id;
                peers[id] = new Peer(c, transport);
                arena.Add(id, false);
            }
            catch { c.Close(); throw; }
        }

        void ResetInputForRound()
        {
            if (State == null || Me == null || (seenMatch == State.Match && seenRound == State.Round))
                return;
            seenMatch = State.Match;
            seenRound = State.Round;
            Local = new Command
            {
                Yaw = Me.Yaw,
                Pitch = Me.Pitch
            };
        }

        public void Update(float dt)
        {
            UpdateFriends();
            dt = Room.Clamp(dt, 0, .16f);
            sinceSnapshot += dt;
            if (RoleNow == Role.Guest || RoleNow == Role.Joining) motion.TickClock(dt);
            Rooms.Update(dt, State);
            if (RoleNow == Role.Host || RoleNow == Role.Dedicated)
                ReadHostInputs();
            if (RoleNow == Role.Guest || RoleNow == Role.Joining)
                ReadServerUpdates();
            if (arena != null && !(Offline && Suspended))
            {
                accumulator += dt;
                while (accumulator >= Step)
                {
                    ResetInputForRound();
                    if (RoleNow != Role.Dedicated) arena.Set(0, Local);
                    arena.Tick(Step);
                    accumulator -= Step;
                }
            }

            ResetInputForRound();
            if (RoleNow == Role.Guest) motion.Advance(State, Me, Local, sinceSnapshot, dt);
            networkTimer += dt;
            if (networkTimer >= .045f)
            {
                networkTimer = 0;
                if (RoleNow == Role.Host || RoleNow == Role.Dedicated)
                {
                    byte[] packet = Wire.SnapshotOf(State);
                    foreach (var p in peers)
                        if (p != null)
                            p.Send(packet);
                }

                if (RoleNow == Role.Guest && server != null && State != null)
                {
                    Local.Stamp = motion.Stamp;
                    server.Send(Wire.InputPacket(State.Match, State.Round, Local));
                }
            }
        }

        void ReadHostInputs()
        {
            try
            {
                if (listener != null && listener.Pending()) AcceptSeat(listener.AcceptTcpClient(), null);
            }
            catch (SocketException)
            {
            }
            catch (IOException)
            {
            }

            for (int i = RoleNow == Role.Dedicated ? 0 : 1; i <= 2; i++)
            {
                var peer = peers[i];
                if (peer == null)
                    continue;
                byte[] data;
                try
                {
                    while (peer.Next(out data))
                        using (var r = new BinaryReader(new MemoryStream(data)))
                        {
                            byte kind = r.ReadByte();
                            if (kind == Wire.Knock && IsFriendRoom && r.ReadByte()==Wire.Protocol) continue;
                            if (kind != Wire.Input)
                                throw new InvalidDataException();
                            int m = r.ReadInt32(), round = r.ReadInt32();
                            var cmd = Wire.ReadCommand(r);
                            if (m == State.Match && round == State.Round)
                            {
                                arena.Set(i, cmd);
                                if (RoleNow == Role.Dedicated && i == State.Leader)
                                {
                                    if ((cmd.LobbyAction == 1 || cmd.LobbyAction == 3) && State.Phase == Phase.Lobby)
                                    {
                                        arena.Configure(cmd.SiteChoice, (Rule)cmd.RuleChoice, 1,cmd.TargetChoice);
                                        if (cmd.LobbyAction == 1) arena.Start();
                                    }
                                    else if (cmd.LobbyAction == 2) arena.ReturnToLobby();
                                }
                            }
                        }
                }
                catch (InvalidDataException)
                {
                    peer.Dispose();
                }
                catch (IOException)
                {
                    peer.Dispose();
                }

                if (peer.Closed)
                {
                    peer.Dispose();
                    peers[i] = null;
                    arena.Remove(i);
                    if (RoleNow == Role.Dedicated && i == State.Leader && State.Count > 0)
                        State.Leader = Array.FindIndex(State.Fighters, f => f != null);
                    Notice = Room.Names[i] + " 참가자가 방을 나갔습니다.";
                }
            }
        }

        void ReadServerUpdates()
        {
            Dial d;
            while (dials.TryDequeue(out d))
            {
                if (d.Version != version)
                {
                    if (d.Socket != null)
                        d.Socket.Close();
                    continue;
                }

                if (d.Error != null)
                {
                    Leave();
                    Notice = d.Error;
                    return;
                }

                server = new Peer(d.Socket, d.Transport);
            }

            if (server == null)
                return;
            byte[] data;
            try
            {
                while (server.Next(out data))
                    using (var r = new BinaryReader(new MemoryStream(data)))
                    {
                        byte type = r.ReadByte();
                        if (type == Wire.Welcome)
                        {
                            if (r.ReadByte() != Wire.Protocol)
                            {
                                Leave();
                                Notice = "게임 버전이 다릅니다. 모두 같은 잔향 실행 파일로 방에 참가하세요.";
                                return;
                            }
                            LocalId = r.ReadByte();
                            Code = r.ReadString();
                            if ((Code.Length != 0 && !RoomInvite.Valid(Code)) || (LocalId == 0 && Code.Length == 0) || LocalId > 2)
                                throw new InvalidDataException();
                            RoleNow = Role.Guest;
                        }
                        else if (type == Wire.Snapshot && LocalId >= 0)
                        {
                            AcceptSnapshot(Wire.ReadState(r));
                        }
                        else if (type == Wire.Reject)
                        {
                            byte reason = r.ReadByte();
                            string msg = reason == 1 ? "이미 세 명이 있는 방입니다." : reason == 3 ? "이 코드로 열린 방이 없습니다." : reason == 4 ? "현재 전용 서버의 모든 방이 사용 중입니다." : "경기가 진행 중입니다. 대기실에서 다시 참가하세요.";
                            Leave();
                            Notice = msg;
                            return;
                        }
                        else
                            throw new InvalidDataException();
                    }
            }
            catch (InvalidDataException)
            {
                Leave();
                Notice = "연결 형식이 맞지 않습니다.";
                return;
            }
            catch (IOException)
            {
                Leave();
                Notice = "연결 데이터를 읽을 수 없습니다.";
                return;
            }

            if (server != null && server.Closed)
            {
                Leave();
                Notice = "방장과의 연결이 종료되었습니다.";
            }
        }

        public void Leave()
        {
            Rooms.Dispose();
            lock (dialLock)
            {
                version++;
                Dial d;
                while (dials.TryDequeue(out d))
                    if (d.Socket != null)
                        d.Socket.Close();
            }

            if (listener != null)
            {
                listener.Stop();
                listener = null;
            }

            if (server != null)
            {
                server.Dispose();
                server = null;
            }

            for (int i = 0; i < 3; i++)
            {
                if (peers[i] != null)
                    peers[i].Dispose();
                peers[i] = null;
            }

            State = previousSnapshot = display = null;
            motion.Reset();
            if (friend != null) { friend.Dispose(); friend=null; }
            arena = null;
            RoleNow = Role.Menu;
            LocalId = -1;
            Port = 0;
            Code = "";
            Suspended = false;
            Notice = "";
            seenRound = seenMatch = -1;
            accumulator = networkTimer = 0;
            Local = new Command();
        }

        public void Dispose()
        {
            Leave();
        }
    }
}
