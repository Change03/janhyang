using System;

namespace Janhyang
{
    public enum Lesson : byte
    {
        None,
        Echo,
        Parry,
        Gambit,
        Complete,
        PowerLab,
        Reflection,
        ReflectionComplete,
        Pressure,
        PressureResult
    }

    public partial class Arena
    {
        float lessonAt;

        public void StartTraining(bool powerLab = false,bool reflection = false,bool pressure = false)
        {
            if(reflection || pressure) Configure(Venue.BellCourt,Rule.Duel,1);
            State.Lesson = pressure ? Lesson.Pressure : reflection ? Lesson.Reflection : powerLab ? Lesson.PowerLab : Lesson.Echo;
            Add(1, true);
            Start();
            Fighter me = State.Fighters[0], partner = State.Fighters[1];
            me.X = partner.X = 0;
            me.Z = -3.95f;
            partner.Z = pressure ? 2.4f : reflection ? 4.6f : powerLab ? .15f : -2.05f;
            me.Yaw = 0;
            partner.Yaw = (float)Math.PI;
            commands[0].Yaw = me.Yaw;
            commands[1].Yaw = partner.Yaw;
            lessonAt = State.Until;
        }

        Command TrainingPartner(Fighter partner)
        {
            Fighter me = State.Fighters[0];
            float dx = me.X - partner.X, dz = me.Z - partner.Z;
            float distance = Room.Len(dx, dz), yaw = Room.Angle(dx, dz);
            var c = new Command { Yaw = yaw };
            if(State.Lesson==Lesson.Pressure)
            {
                var next=Venue.All[State.Site].Route(new Point2(partner.X,partner.Z),new Point2(me.X,me.Z));
                float target=distance<2.2f ? yaw : Room.Angle(next.X-partner.X,next.Z-partner.Z);
                c.Yaw=Room.Wrap(partner.Yaw+Room.Clamp(Room.Wrap(target-partner.Yaw),-.09f,.09f));
                c.Forward=State.Time-lessonAt>.7f && distance>.82f ? 1 : 0;
                c.Fire=distance<2.8f;c.Pitch=0;
                return c;
            }
            if(State.Lesson==Lesson.Reflection)
            {
                c.Sight=2;
                c.Pitch=(float)Math.Atan2(me.Altitude-partner.Altitude,Math.Max(distance,.2f));
                bool ready=partner.SightPower==2 && State.Time>=partner.FlameReady && partner.Windup==Strike.None;
                c.Cast=lastCast[partner.Id]+(ready && State.Time-lessonAt>2.3f ? 1 : 0);
                return c;
            }
            if (State.Lesson == Lesson.PowerLab)
            {
                c.Side = .31f * Room.Cos((State.Time-lessonAt)*1.4f);
            }
            else if (State.Lesson == Lesson.Echo)
            {
                c.Side = Room.Cos((State.Time - lessonAt) * 1.9f) * .48f;
                c.Forward = Room.Clamp((distance - 2.35f) * .8f, -.35f, .65f);
            }
            else if (State.Lesson == Lesson.Parry)
            {
                c.Forward = Room.Clamp((distance - 1.65f) * 1.2f, -.35f, .75f);
                c.Fire = distance < 2.25f && State.Time - lessonAt > 1.4f && State.Time - partner.LastAttack > 1.95f;
            }
            return c;
        }

        void UpdateTraining()
        {
            Fighter me = State.Fighters[0], partner = State.Fighters[1];
            if(State.Lesson==Lesson.Pressure)
            {
                if(!me.Alive || !partner.Alive || State.Time>=State.Until)
                {
                    State.Winner=me.Alive && !partner.Alive ? 0 : partner.Alive && !me.Alive ? 1 : -1;
                    State.Lesson=Lesson.PressureResult;State.Phase=Phase.MatchOver;
                }
                return;
            }
            if(State.Lesson==Lesson.Reflection)
            {
                if(me.Stats.ReturnHits>0)
                {
                    State.Lesson=Lesson.ReflectionComplete;
                    State.Winner=0;
                    State.Phase=Phase.MatchOver;
                }
                else if(State.Time-me.LastHit>1.5f) me.Hp=100;
                return;
            }
            if (State.Lesson == Lesson.PowerLab)
            {
                if (State.Time-partner.LastHit>1.6f) partner.Hp=100;
                return;
            }
            if (State.Lesson == Lesson.Echo && me.Sight == 2 && me.Ear == 0 && me.SightPower == 2)
            {
                foreach (var cue in State.Events)
                    if (cue.Actor == 1 && (cue.Kind == SoundKind.Metal || cue.Kind == SoundKind.Step) && State.Time - cue.Time < .20f &&
                        Perception.InView(me, cue.X, cue.Z, me.Yaw, 9))
                    {
                        State.Lesson = Lesson.Parry;
                        lessonAt = State.Time;
                        break;
                    }
            }
            else if (State.Lesson == Lesson.Parry && me.Parries > 0)
            {
                State.Lesson = Lesson.Gambit;
                me.Hp = partner.Hp = 100;
            }
            else if (State.Lesson == Lesson.Gambit && !partner.Alive)
            {
                State.Lesson = Lesson.Complete;
                State.Winner = 0;
                State.Phase = Phase.MatchOver;
            }
        }
    }
}
