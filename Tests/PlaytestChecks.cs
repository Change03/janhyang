using System;
using System.Diagnostics;
using System.Threading;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static void WaitFriend(string label, Func<bool> done, params Session[] sessions)
        {
            var watch = Stopwatch.StartNew();
            while (!done() && watch.Elapsed.TotalSeconds < 36)
            {
                foreach (var s in sessions)
                {
                    s.Update(.016f);
                    if (s.RoleNow == Role.Menu)
                        throw new Exception(label + " " + s.Notice);
                }

                Thread.Sleep(7);
            }

            Check(done(), label);
        }

        static void FinishFriendMatch(Session host, Session one, Session two)
        {
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalSeconds < 95 && (host.State.Phase != Phase.MatchOver || one.State.Phase != Phase.MatchOver || two.State.Phase != Phase.MatchOver))
            {
                if (host.State.Phase == Phase.Playing)
                {
                    var state = host.State;
                    var me = host.Me;
                    var goal = state.Rule == Rule.Courier && state.Carrier == 0 ? Venue.Gate(state.Gate) : new Point2(state.Rule == Rule.Courier ? state.CoreX : 0, state.Rule == Rule.Courier ? state.CoreZ : 0);
                    var next = Venue.All[state.Site].Route(new Point2(me.X, me.Z), goal);
                    host.Local.Yaw = Room.Angle(next.X - me.X, next.Z - me.Z);
                    host.Local.Forward = Room.Len(me.X - goal.X, me.Z - goal.Z) > .25f ? 1 : 0;
                }

                host.Update(.025f);
                one.Update(.025f);
                two.Update(.025f);
                Thread.Sleep(6);
                if (one.RoleNow == Role.Menu || two.RoleNow == Role.Menu)
                    throw new Exception("room ended during a match");
            }

            Check(host.Me.Score == 3 && one.State.Winner == 0 && two.State.Winner == 0, "three clients see the complete match");
        }

        static void LiveInvites()
        {
            Console.WriteLine("Opening private room using the public relay.");
            using (var host = new Session())
            using (var one = new Session())
            using (var two = new Session())
            {
                Check(host.OpenFriends(), "game opens a private internet room");
                WaitFriend("published route", () => FriendInvite.Valid(host.FriendCode), host);
                string code = host.FriendCode;
                one.JoinFriends(code);
                two.JoinFriends(code);
                WaitFriend("two players join using the code only", () => host.State.Count == 3 && one.State != null && two.State != null && one.State.Count == 3 && two.State.Count == 3, host, one, two);
                Check(host.State.Rule==Rule.Survival && one.State.Site==Venue.Harbor && two.State.TargetScore==1,"code room defaults to one-life shipyard");
                host.Start();
                WaitFriend("field start",()=>one.State.Phase==Phase.Playing && two.State.Phase==Phase.Playing,host,one,two);
                int seat=one.LocalId;
                int sector=seat==1 ? 2 : 4;
                var firstBox=Field.Location(sector*5);
                var visitor=host.State.Fighters[seat];
                one.Local.Yaw=Room.Angle(firstBox.X-visitor.X,firstBox.Z-visitor.Z);
                one.Local.Forward=1;
                WaitFriend("guest walks across new map",()=>Room.Len(visitor.X-firstBox.X,visitor.Z-firstBox.Z)<1.0f,host,one,two);
                one.Local.Forward=0;one.Local.Collect++;
                WaitFriend("guest pickup replicated to third seat",()=>two.State.Fighters[seat].Finds==1 && one.Me.Weapons>1 && two.State.Taken==host.State.Taken,host,one,two);
                one.Local.Jump++;
                WaitFriend("guest jump replicated to third seat",()=>two.State.Fighters[seat].Altitude>.38f,host,one,two);
                for(int i=0;i<2300 && (one.State.Phase!=Phase.MatchOver || two.State.Phase!=Phase.MatchOver);i++)
                {host.Update(.10f);one.Update(.10f);two.Update(.10f);Thread.Sleep(3);}
                Check(host.State.Phase==Phase.MatchOver && two.State.Phase==Phase.MatchOver && one.State.Phase==Phase.MatchOver && two.State.Winner==-1,
                    "all three seats complete a timed field draw");
                host.ReturnToLobby();
                WaitFriend("same room after survival",()=>one.State.Phase==Phase.Lobby && two.State.Phase==Phase.Lobby,host,one,two);
                host.Choose(Venue.BellCourt, Rule.Courier,3);
                host.Start();
                WaitFriend("start", () => one.State.Phase == Phase.Playing && two.State.Phase == Phase.Playing, host, one, two);
                Check(one.State.Site == Venue.BellCourt && two.State.Site == Venue.BellCourt, "both invited clients joined Bell Court");
                one.Local.Ear = 2;
                two.Local.Sight = 2;
                WaitFriend("inputs synchronize", () => host.State.Fighters[one.LocalId].EarPower == 2 && host.State.Fighters[two.LocalId].SightPower == 2, host, one, two);
                one.Local.Wing++;
                two.Local.Cast++;
                WaitFriend("abilities replicated", () => one.Me.Stats.Flights[2] > 0 && host.State.Fighters[two.LocalId].Stats.Casts[2] > 0, host, one, two);
                FinishFriendMatch(host, one, two);
                host.ToggleRematch();
                one.ToggleRematch();
                two.ToggleRematch();
                WaitFriend("rematch with same invitation", () => host.State.Match == 3 && one.State.Match == 3 && two.State.Match == 3, host, one, two);
                FinishFriendMatch(host, one, two);
                host.Leave();
                var watch = Stopwatch.StartNew();
                while ((one.RoleNow != Role.Menu || two.RoleNow != Role.Menu) && watch.Elapsed.TotalSeconds < 10)
                {
                    one.Update(.016f);
                    two.Update(.016f);
                    Thread.Sleep(8);
                }

                Check(one.RoleNow == Role.Menu && two.RoleNow == Role.Menu, "host exit closes invitation");
                Console.WriteLine("PASS public route, two code-only guests, survival pickup and jump replication, timed survival, two courier matches and host exit. Invite length: " + code.Length);
            }
        }
    }
}
