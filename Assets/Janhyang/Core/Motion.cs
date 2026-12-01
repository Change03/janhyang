using System;

namespace Janhyang
{
    internal static class Motion
    {
        public static Point2 Direction(Command input, float yaw)
        {
            float side = Room.Finite(input.Side) ? Room.Clamp(input.Side, -1, 1) : 0;
            float forward = Room.Finite(input.Forward) ? Room.Clamp(input.Forward, -1, 1) : 0;
            float scale = Math.Max(1, Room.Len(side, forward));
            float sin = Room.Sin(yaw), cos = Room.Cos(yaw);
            return new Point2((side * cos + forward * sin) / scale, (forward * cos - side * sin) / scale);
        }

        public static Point2 DashDirection(Point2 direction, float yaw)
        {
            float length = Room.Len(direction.X, direction.Z);
            return length > .01f ? new Point2(direction.X / length, direction.Z / length) : new Point2(Room.Sin(yaw), Room.Cos(yaw));
        }

        public static float Speed(bool quiet, int earPower, bool slowed)
        {
            return (quiet ? 2.15f : 6.25f) * (1 + .13f * earPower) * (slowed ? .88f : 1);
        }

        public const float DashSpeed = 27.5f;
        public static Point2 Slide(Point2 at, float dx, float dz, int site,float altitude=0)
        {
            if (Room.CanStand(at.X + dx, at.Z, .31f, site,altitude))
                at.X += dx;
            if (Room.CanStand(at.X, at.Z + dz, .31f, site,altitude))
                at.Z += dz;
            return at;
        }
    }

    internal sealed class GuestMotion
    {
        struct Travel
        {
            public double End;
            public float Duration;
            public Command Input;
        }

        readonly Travel[] history=new Travel[40];
        int write,count,acknowledged;
        double clock;
        float roundTrip,offsetX,offsetZ,offsetY;
        Fighter body;
        public bool Active {get{return body!=null;}}
        public Point2 Position {get{return body==null ? new Point2() : new Point2(body.X+offsetX,body.Z+offsetZ);}}
        public int Stamp {get{return (int)(clock*1000);}}

        public void Reset()
        {
            body=null;clock=0;roundTrip=offsetX=offsetZ=offsetY=0;
            acknowledged=count=write=0;
        }

        public void TickClock(float dt){clock+=dt;}

        static void Predict(Fighter f,Command c,float now,int site,float dt)
        {
            f.Yaw=c.Yaw;f.Pitch=c.Pitch;
            int target=Math.Max(0,Math.Min(3,c.Ear));
            if(target!=f.Ear)
            {
                if(target>f.Ear)f.EarAt=now+Powers.Attune(target);
                f.EarPower=Math.Min(f.EarPower,target);f.Ear=target;
            }
            if(now>=f.EarAt)f.EarPower=target;
            bool launch;
            Parkour.VerticalStep(f,c,now,dt,site,out launch);
            Point2 axis=Motion.Direction(c,c.Yaw);
            if(c.Dash!=f.SeenDash && now>=f.DashReady && now>=f.GuardUntil && now>=f.BrokenUntil && now>=f.WhiffUntil && f.Windup==Strike.None)
            {
                var h=Motion.DashDirection(axis,c.Yaw);
                f.DashX=h.X;f.DashZ=h.Z;f.DashUntil=now+Arena.DashWindow;f.DashReady=now+Arena.DashCooldown;
            }
            f.SeenDash=c.Dash;
            Parkour.Travel(f,axis,c.Quiet,now,site,dt);
        }

        public void Accept(RoundState state,Fighter player,Command local,bool continuous)
        {
            if(player==null || !player.Alive || state.Phase!=Phase.Playing){body=null;return;}
            if(player.InputStamp>acknowledged && player.InputStamp<=Stamp)
            {
                float elapsed=Math.Min(.7f,(Stamp-player.InputStamp)*.001f);
                roundTrip=roundTrip==0 ? elapsed : roundTrip+(elapsed-roundTrip)*.2f;
                acknowledged=player.InputStamp;
            }
            Fighter old=body; body=player.ForDisplay();
            if(old==null || !continuous)
            {
                count=write=0;offsetX=offsetY=offsetZ=0;return;
            }
            double boundary=clock-Math.Min(.16f,roundTrip*.5f);
            float time=state.Time;
            for(int i=0;i<count;i++)
            {
                var step=history[(write-count+i+history.Length)%history.Length];
                if(step.End<=boundary)continue;
                float dt=Math.Min(step.Duration,(float)(step.End-boundary));
                time+=dt;Predict(body,step.Input,time,state.Site,dt);
            }
            offsetX+=old.X-body.X;offsetZ+=old.Z-body.Z;offsetY+=old.Altitude-body.Altitude;
            if(Room.Len(offsetX,offsetZ)>1.35f || Math.Abs(offsetY)>1.05f)offsetX=offsetY=offsetZ=0;
        }

        public void Advance(RoundState state,Fighter player,Command local,float age,float dt)
        {
            if(!Active || age>.3f || dt<=0)return;
            float elapsed=0;
            var command=local.Copy();
            while(elapsed<dt)
            {
                float step=Math.Min(dt-elapsed,1f/60);
                elapsed+=step;
                Predict(body,command,state.Time+age-dt+elapsed,state.Site,step);
                history[write]=new Travel{End=clock-dt+elapsed,Duration=step,Input=command};
                write=(write+1)%history.Length;count=Math.Min(count+1,history.Length);
            }
            float fade=(float)Math.Exp(-dt*18);
            offsetX*=fade;offsetY*=fade;offsetZ*=fade;
        }

        public void Present(Fighter shown,int site)
        {
            var at=Motion.Slide(new Point2(body.X,body.Z),offsetX,offsetZ,site,body.Altitude);
            shown.X=at.X;shown.Z=at.Z;
            shown.Altitude=Math.Max(Room.Support(at.X,at.Z,.31f,site),body.Altitude+offsetY);
            shown.VelX=body.VelX;shown.VelZ=body.VelZ;shown.Vertical=body.Vertical;
            shown.TravelPhase=body.TravelPhase;shown.AirCutUntil=body.AirCutUntil;
            shown.LastLanding=body.LastLanding;shown.WingTier=body.WingTier;
        }
    }
}
