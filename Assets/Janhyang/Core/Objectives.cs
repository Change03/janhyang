using System;

namespace Janhyang
{
    public partial class Arena
    {
        readonly int[] lastDecoy = new int[3], decoyBeats = new int[3];
        float corePing;
        public void Configure(int site, Rule rule, int difficulty,int target=3)
        {
            if (State.Phase != Phase.Lobby)
                return;
            State.Site = rule==Rule.Survival ? Venue.Harbor : Math.Max(0, Math.Min(Venue.BellCourt, site));
            State.Rule = rule<=Rule.Survival ? rule : Rule.Control;
            State.Difficulty = Math.Max(0, Math.Min(3, difficulty));
            State.TargetScore=State.Rule==Rule.Survival ? 1 : target==5 || target==7 ? target : 3;
        }

        void UpdateDecoys()
        {
            foreach (var p in State.Fighters)
            {
                if (p == null)
                    continue;
                int action = commands[p.Id].Decoy;
                if (p.Alive && !p.DecoySpent && action != lastDecoy[p.Id])
                {
                    float dx = Room.Sin(p.Yaw), dz = Room.Cos(p.Yaw);
                    float reach = Math.Max(0, Room.Obstacle(p.X, p.Z, dx, dz, 5.4f, State.Site) - .19f);
                    p.DecoyX = p.X + dx * reach;
                    p.DecoyZ = p.Z + dz * reach;
                    p.DecoyUntil = State.Time + 1.90f;
                    p.DecoySpent = true;
                }

                lastDecoy[p.Id] = action;
                if (p.DecoyUntil <= State.Time || decoyBeats[p.Id] >= 3)
                    continue;
                float age = 1.90f - (p.DecoyUntil - State.Time);
                if (age < .22f + decoyBeats[p.Id] * .49f)
                    continue;
                decoyBeats[p.Id]++;
                Emit(p, Venue.Footstep(State.Site, p.DecoyX, p.DecoyZ), p.DecoyX, p.DecoyZ, .085f);
            }
        }

        void DropCore(Fighter p)
        {
            if (State.Carrier != p.Id)
                return;
            var drop=new Point2(p.X,p.Z);
            if(!Room.CanStand(drop.X,drop.Z,.32f,State.Site))
            {
                bool found=false;
                for(int ring=1;!found && ring<=18;ring++)
                    for(int ray=0;ray<24 && !found;ray++)
                    {
                        float angle=p.Yaw+Room.Tau*ray/24;
                        float x=p.X+Room.Sin(angle)*ring*.25f,z=p.Z+Room.Cos(angle)*ring*.25f;
                        if(Room.CanStand(x,z,.32f,State.Site)){drop=new Point2(x,z);found=true;}
                    }
            }
            State.CoreX=drop.X;
            State.CoreZ=drop.Z;
            State.Carrier = State.Controller = -1;
            State.Control = 0;
            Emit(p, SoundKind.Transfer, drop.X, drop.Z,.65f);
            corePing = State.Time + .5f;
        }

        void UpdateCourier(float dt)
        {
            if (State.Carrier >= 0)
            {
                var carrier = State.Fighters[State.Carrier];
                if (!carrier.Alive)
                {
                    DropCore(carrier);
                    return;
                }

                State.CoreX = carrier.X;
                State.CoreZ = carrier.Z;
                Point2 gate = Venue.Gate(State.Gate);
                if (carrier.Altitude<.22f && Room.Len(carrier.X - gate.X, carrier.Z - gate.Z) < 1.25f)
                {
                    carrier.Deliveries++;
                    Finish(carrier.Id, true);
                    return;
                }

                if (State.Time >= corePing)
                {
                    Emit(carrier, SoundKind.CorePing, carrier.X, carrier.Z, carrier.Altitude+.98f);
                    corePing = State.Time + 1.05f;
                }

                return;
            }

            Fighter lone = null;
            foreach (var p in State.Fighters)
                if (p != null && p.Alive && p.Altitude<.22f && Room.Len(p.X - State.CoreX, p.Z - State.CoreZ) < 1.12f)
                {
                    if (lone != null)
                    {
                        lone = null;
                        break;
                    }

                    lone = p;
                }

            int owner = lone == null ? -1 : lone.Id;
            if (State.Controller != owner)
            {
                State.Controller = owner;
                State.Control = 0;
            }

            if (lone == null)
                return;
            State.Control += dt;
            if (State.Control < .65f)
                return;
            State.Carrier = owner;
            State.Control = 0;
            State.Controller = -1;
            corePing = State.Time + .85f;
            Emit(lone, SoundKind.Transfer, lone.X, lone.Z);
        }
    }
}
