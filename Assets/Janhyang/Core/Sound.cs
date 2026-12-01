using System;
using System.Collections.Generic;

namespace Janhyang
{
    public sealed class Soundscape
    {
        public const int Rate = 24000;
        public volatile float Volume = 1;
        sealed class Voice
        {
            public Cue Event;
            public float[] Samples;
            public int At;
            public float Filter;
        }

        readonly float[][] bank = new float[(int)SoundKind.HitMarker + 1][];
        readonly float[] delay = new float[8192];
        int writeAt;
        bool active, hasTail;
        readonly List<Voice> voices = new List<Voice>();
        sealed class UiVoice
        {
            public float[] Samples;
            public int At;
            public float Gain;
        }
        readonly List<UiVoice> uiVoices = new List<UiVoice>();
        readonly object gate = new object ();
        int last, match = -1, round = -1, ear, sightLevel, wingActive;
        float x, z, yaw;
        int site, scoreAt, ambAt, bgmAt, lastSightPower;
        float previousTime, bgmFilter, leadBlend;
        public volatile bool TitleMusic, CombatAmbience;
        public volatile int CombatIntensity; // 0: 일반 전투, 1: 고스타일(B+), 2: 보스/극한 전투
        public SoundKind CaptionKind { get; private set; }
        public float CaptionTime = -20;
        static readonly float[] score = MakeScore();
        static readonly float[] fireBed = MakeFireBed();
        static readonly float[] combatBaseL = MakeCombatBase(0);
        static readonly float[] combatBaseR = MakeCombatBase(1);
        static readonly float[] combatLead = MakeCombatLead();
        static readonly float[][] uiBank = MakeUiBank();

        static float[] MakeScore()
        {
            // 동양풍 펜타토닉(D 마이너 5음계) 잔향 타이틀 사운드트랙 + 저음 드론 공명
            int[] melody = { 50, 0, 57, 0, 53, 55, 0, 62, 60, 0, 57, 0, 53, 0, 50, 0,
                             48, 0, 55, 0, 53, 0, 57, 0, 52, 0, 50, 0, 45, 0, 0, 0 };
            int[] bass =   { 38, 0, 0, 0, 38, 0, 0, 0, 36, 0, 0, 0, 38, 0, 0, 0,
                             36, 0, 0, 0, 33, 0, 0, 0, 38, 0, 0, 0, 33, 0, 0, 0 };
            const int beat = Rate / 2;
            var clip = new float[beat * melody.Length];
            for (int n = 0; n < melody.Length; n++)
            {
                if (melody[n] != 0)
                {
                    double hz = 440 * Math.Pow(2, (melody[n] - 69) / 12.0);
                    for (int k = 0; k < Rate * 2; k++)
                    {
                        double t = k / (double)Rate;
                        double env = Math.Min(1, t * 28) * Math.Exp(-2.1 * t) * Math.Min(1, (2 - t) * 8);
                        double bell = Math.Sin(Room.Tau * hz * t) + .26 * Math.Sin(Room.Tau * hz * 2.004 * t) + .09 * Math.Sin(Room.Tau * hz * 3.01 * t);
                        clip[(n * beat + k) % clip.Length] += (float)(bell * .048 * env);
                    }
                }
                if (bass[n] != 0)
                {
                    double hz = 440 * Math.Pow(2, (bass[n] - 69) / 12.0);
                    for (int k = 0; k < Rate * 3; k++)
                    {
                        double t = k / (double)Rate;
                        double env = Math.Min(1, t * 4) * Math.Exp(-1.15 * t) * Math.Min(1, (3 - t) * 4);
                        clip[(n * beat + k) % clip.Length] += (float)((Math.Sin(Room.Tau * hz * t) + .3 * Math.Sin(Room.Tau * hz * 2 * t)) * .036 * env);
                    }
                }
            }
            return clip;
        }

        static float[] MakeFireBed()
        {
            var bed = new float[Rate * 2];
            var rng = new Random(9012);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < bed.Length; i++)
            {
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += .045f * (n - lp);
                lp2 += .012f * (lp - lp2);
                double t = i / (double)Rate;
                float crackle = rng.NextDouble() > .9982 ? (float)(rng.NextDouble() * .42) : 0f;
                bed[i] = (float)(lp2 * .55 + Math.Sin(Room.Tau * 62 * t) * .04 + crackle) * .18f;
            }
            return bed;
        }

        // 동양풍 타악(대북·장구·저음 펄스) 기반 적응형 전투 BGM 리듬 트랙 (128 BPM, 16박 = 7.5초 루프)
        static float[] MakeCombatBase(int channel)
        {
            const int stepSamples = Rate * 15 / 64; // 16분음표 x 2 = 8분음표 약 0.234초
            const int steps = 32;
            var clip = new float[stepSamples * steps];
            var rng = new Random(channel == 0 ? 4101 : 4109);
            int[] drum = { 2, 0, 1, 0, 0, 1, 2, 0,  2, 0, 1, 1, 0, 1, 2, 1,
                           2, 0, 1, 0, 2, 0, 1, 0,  2, 1, 0, 1, 2, 1, 1, 0 };
            int[] sub =  { 38, 0, 0, 0, 38, 0, 41, 0, 43, 0, 0, 0, 41, 0, 38, 0,
                           36, 0, 0, 0, 36, 0, 38, 0, 33, 0, 0, 0, 38, 0, 45, 0 };
            for (int st = 0; st < steps; st++)
            {
                int start = st * stepSamples;
                int hit = drum[st];
                if (hit > 0)
                {
                    int len = hit == 2 ? Rate * 28 / 100 : Rate * 12 / 100;
                    float lp = 0;
                    for (int k = 0; k < len; k++)
                    {
                        double t = k / (double)Rate;
                        float n = (float)(rng.NextDouble() * 2 - 1);
                        lp += (hit == 2 ? .08f : .26f) * (n - lp);
                        double body = hit == 2
                            ? Math.Sin(Room.Tau * (96 * t - 42 * t * t)) * .75 + lp * .85
                            : Math.Sin(Room.Tau * (260 * t - 120 * t * t)) * .32 + lp * .72;
                        double env = Math.Min(1, t * 80) * Math.Exp((hit == 2 ? -11.5 : -24.0) * t);
                        double panGain = hit == 1 ? (channel == 0 ? (st % 2 == 0 ? 1.12 : .85) : (st % 2 == 0 ? .85 : 1.12)) : 1.0;
                        clip[(start + k) % clip.Length] += (float)(body * env * panGain * .055);
                    }
                }
                if (sub[st] != 0)
                {
                    double hz = 440 * Math.Pow(2, (sub[st] - 69) / 12.0);
                    int len = stepSamples * 2;
                    for (int k = 0; k < len; k++)
                    {
                        double t = k / (double)Rate;
                        double env = Math.Min(1, t * 24) * Math.Exp(-3.8 * t);
                        clip[(start + k) % clip.Length] += (float)((Math.Sin(Room.Tau * hz * t) + .25 * Math.Sin(Room.Tau * hz * 2 * t)) * env * .030);
                    }
                }
            }
            return clip;
        }

        // 보스전 / 고스타일(B+ 이상) 시 겹쳐지는 5음계 긴박 전투 선율
        static float[] MakeCombatLead()
        {
            const int stepSamples = Rate * 15 / 64;
            const int steps = 32;
            var clip = new float[stepSamples * steps];
            int[] notes = { 62, 0, 65, 62, 69, 0, 67, 65,  62, 0, 60, 57, 62, 0, 0, 0,
                            65, 0, 69, 67, 74, 0, 72, 69,  67, 65, 62, 60, 62, 0, 57, 0 };
            for (int st = 0; st < steps; st++)
            {
                if (notes[st] == 0) continue;
                int start = st * stepSamples;
                double hz = 440 * Math.Pow(2, (notes[st] - 69) / 12.0);
                int len = Rate * 36 / 100;
                for (int k = 0; k < len; k++)
                {
                    double t = k / (double)Rate;
                    double env = Math.Min(1, t * 90) * Math.Exp(-7.5 * t);
                    double pluck = Math.Sin(Room.Tau * hz * t) * .65 + Math.Sin(Room.Tau * hz * 2.002 * t) * .28 + Math.Sin(Room.Tau * hz * 3.005 * t) * .12;
                    clip[(start + k) % clip.Length] += (float)(pluck * env * .038);
                }
            }
            return clip;
        }

        // UI 클릭(0), 업적/구매 차임(1), 불가 알림(2)
        static float[][] MakeUiBank()
        {
            var ui = new float[3][];
            // 0: 정갈한 목탁/클릭음
            ui[0] = new float[Rate * 9 / 100];
            for (int i = 0; i < ui[0].Length; i++)
            {
                double t = i / (double)Rate;
                ui[0][i] = (float)((Math.Sin(Room.Tau * 680 * t) * .55 + Math.Sin(Room.Tau * 1020 * t) * .25) * Math.Min(1, t * 240) * Math.Exp(-42 * t) * .24);
            }
            // 1: 업적 해금 / 서고 업그레이드 영롱한 황금 화음
            ui[1] = new float[Rate * 65 / 100];
            for (int i = 0; i < ui[1].Length; i++)
            {
                double t = i / (double)Rate;
                double w = Math.Sin(Room.Tau * 587.33 * t) * Math.Exp(-5.5 * t) * .45
                         + (t > .07 ? Math.Sin(Room.Tau * 739.99 * (t - .07)) * Math.Exp(-5.5 * (t - .07)) * .42 : 0)
                         + (t > .14 ? Math.Sin(Room.Tau * 880.0 * (t - .14)) * Math.Exp(-4.8 * (t - .14)) * .48 : 0);
                ui[1][i] = (float)(w * Math.Min(1, t * 140) * .28);
            }
            // 2: 낮은 거부음
            ui[2] = new float[Rate * 14 / 100];
            for (int i = 0; i < ui[2].Length; i++)
            {
                double t = i / (double)Rate;
                ui[2][i] = (float)((Math.Sin(Room.Tau * 175 * t) * .6 + Math.Sin(Room.Tau * 131 * t) * .4) * Math.Min(1, t * 120) * Math.Exp(-24 * t) * .22);
            }
            return ui;
        }

        public void PlayUi(int kind)
        {
            if (kind < 0 || kind >= uiBank.Length) return;
            lock (gate)
            {
                if (active && ear >= 3) return;
                if (uiVoices.Count >= 4) uiVoices.RemoveAt(0);
                uiVoices.Add(new UiVoice { Samples = uiBank[kind], At = 0, Gain = 1f });
            }
        }
        public Soundscape()
        {
            for (int i = 0; i < bank.Length; i++)
            {
                SoundKind k = (SoundKind)i;
                float length = (k == SoundKind.Burst || k == SoundKind.Capture) ? .62f : k == SoundKind.ChargeShot ? .38f : k == SoundKind.Shot ? .33f : .26f;
                if(k==SoundKind.FireImpact || k==SoundKind.FireCast || k==SoundKind.Kindle || k==SoundKind.Lift || k==SoundKind.FlameSlash) length=.54f;
                if(k==SoundKind.WindReturn || k==SoundKind.BoltClash || k==SoundKind.Airburst || k==SoundKind.BossPulse || k==SoundKind.StageClear) length=.74f;
                if(k==SoundKind.BellToll) length=1.45f;
                if(k==SoundKind.RelicPick || k==SoundKind.StyleUp || k==SoundKind.PerfectDodge || k==SoundKind.GaleSlash || k==SoundKind.EchoPulse || k==SoundKind.MeteorSlam) length=.48f;
                if(k==SoundKind.UltActivate) length=1.15f;
                if(k==SoundKind.BurnTick) length=.18f;
                if(k==SoundKind.HitMarker) length=.09f;
                var samples = new float[(int)(Rate * length)];
                var rng = new Random(713 + 29 * i);
                float smooth = 0;
                for (int j = 0; j < samples.Length; j++)
                {
                    float t = j / (float)Rate, noise = (float)(rng.NextDouble() * 2 - 1);
                    smooth += .20f * (noise - smooth);
                    double wave = 0, tau = Room.Tau;
                    switch (k)
                    {
                        case SoundKind.Step:
                            wave = (Math.Sin(tau * (89 * t - 53 * t * t)) * .7 + smooth * .9) * Math.Exp(-24 * t);
                            break;
                        case SoundKind.Metal:
                            wave = (Math.Sin(tau * 443 * t) * .42 + Math.Sin(tau * 819 * t) * .19 + Math.Sin(tau * 89 * t) * .5 + smooth * .45) * Math.Exp(-17 * t);
                            break;
                        case SoundKind.Shot:
                            wave = noise * Math.Exp(-50 * t) * .65 + Math.Sin(tau * (145 * t - 105 * t * t)) * Math.Exp(-18 * t) * .8;
                            break;
                        case SoundKind.Impact:
                            wave = (smooth + Math.Sin(tau * 592 * t) * .25) * Math.Exp(-33 * t);
                            break;
                        case SoundKind.Slash:
                            wave = (smooth * 1.8 + noise * .12) * Math.Sin(Math.PI * t / length) * Math.Exp(-8 * t);
                            break;
                        case SoundKind.Hit:
                            wave = (smooth * 1.1 + Math.Sin(tau * 96 * t) * .7) * Math.Exp(-24 * t);
                            break;
                        case SoundKind.Burst:
                            wave = (Math.Sin(tau * (132 * t - 67 * t * t)) * .85 + smooth * .9 + Math.Sin(tau * 237 * t) * .2) * Math.Exp(-6 * t);
                            break;
                        case SoundKind.Capture:
                            wave = (Math.Sin(tau * 220 * t) * .65 + Math.Sin(tau * 330 * t) * .38) * Math.Exp(-5 * t);
                            break;
                        case SoundKind.DrawBlade:
                            wave = (Math.Sin(tau * (490 * t + 430 * t * t)) * .41 + smooth * 1.2) * Math.Sin(Math.PI * t / length);
                            break;
                        case SoundKind.ChargeShot:
                            wave = (Math.Sin(tau * (196 * t + 560 * t * t)) + .23 * Math.Sin(tau * 588 * t)) * (.18 + .58 * t / length);
                            break;
                        case SoundKind.DrawBurst:
                            wave = (Math.Sin(tau * (290 * t - 390 * t * t)) * .7 + smooth * .38) * Math.Sin(Math.PI * t / length);
                            break;
                        case SoundKind.Dash:
                            wave = (smooth * 1.8 + .25 * Math.Sin(tau * (140 * t - 130 * t * t))) * Math.Exp(-12 * t);
                            break;
                        case SoundKind.Parry:
                            wave = (Math.Sin(tau * 661 * t) * .55 + Math.Sin(tau * 1059 * t) * .32 + noise * Math.Exp(-110 * t)) * Math.Exp(-13 * t);
                            break;
                        case SoundKind.Plate:
                            wave = (Math.Sin(tau * 174.6 * t) * .75 + Math.Sin(tau * 349.2 * t) * .19 + Math.Sin(tau * 524 * t) * .13) * Math.Exp(-12 * t);
                            break;
                        case SoundKind.CorePing:
                            wave = (Math.Sin(tau*392*t)*.53 + Math.Sin(tau*587.3*t)*.23)*Math.Exp(-11*t);
                            break;
                        case SoundKind.Transfer:
                            wave = (Math.Sin(tau*(233*t+620*t*t))*.50 + Math.Sin(tau*466*t)*.24)*Math.Exp(-7*t);
                            break;
                        case SoundKind.WetStep:
                            wave = Math.Sin(tau*(90*t-71*t*t))*.5*Math.Exp(-20*t) +
                                (smooth*.9+noise*.25)*Math.Sin(Math.PI*t/length)*Math.Exp(-9*t);
                            break;
                        case SoundKind.Kindle:
                            wave=(.45*Math.Sin(tau*(126*t+510*t*t))+.65*smooth)*Math.Sin(Math.PI*t/length);
                            break;
                        case SoundKind.FireCast:
                            wave=(smooth*2.1+.52*Math.Sin(tau*(109*t-72*t*t))+.12*noise)*Math.Exp(-4*t);
                            break;
                        case SoundKind.FireImpact:
                            wave=(.80*Math.Sin(tau*(75*t-61*t*t))+smooth*1.68+noise*.28*Math.Exp(-31*t))*Math.Exp(-7*t);
                            break;
                        case SoundKind.Lift:
                            wave=(.40*Math.Sin(tau*(230*t+290*t*t))+.22*Math.Sin(tau*(345*t+300*t*t))+.65*smooth)*Math.Sin(Math.PI*t/length)*Math.Exp(-2*t);
                            break;
                        case SoundKind.Land:
                            wave=(smooth*1.13+.62*Math.Sin(tau*(110*t-98*t*t)))*Math.Exp(-20*t);
                            break;
                        case SoundKind.Shield:
                            wave=(.59*Math.Sin(tau*191*t)+.27*Math.Sin(tau*395*t)+.28*noise)*Math.Exp(-18*t);
                            break;
                        case SoundKind.Shatter:
                            wave=(noise*.73+.38*Math.Sin(tau*(577*t-610*t*t))+.28*Math.Sin(tau*1031*t))*Math.Exp(-9*t);
                            break;
                        case SoundKind.WindReturn:
                            wave=(.58*Math.Sin(tau*(315*t+610*t*t))+.24*Math.Sin(tau*792*t)+smooth*.94)*Math.Exp(-5.8*t);
                            break;
                        case SoundKind.BoltClash:
                            wave=(.50*Math.Sin(tau*175*t)+.32*Math.Sin(tau*427*t)+.21*Math.Sin(tau*791*t)+noise*.47*Math.Exp(-24*t))*Math.Exp(-6.5*t);
                            break;
                        case SoundKind.EmberBeat:
                            wave=(.42*Math.Sin(tau*(510*t-270*t*t))+.09*Math.Sin(tau*853*t))*Math.Exp(-20*t);
                            break;
                        case SoundKind.Airburst:
                            wave=(.83*Math.Sin(tau*(101*t-72*t*t))+.31*Math.Sin(tau*207*t)+smooth*1.59)*Math.Exp(-6*t);
                            break;
                        case SoundKind.Jump:
                            wave=(.39*Math.Sin(tau*(104*t-95*t*t))+.71*smooth)*Math.Exp(-20*t);
                            break;
                        case SoundKind.WallKick:
                            wave=(.49*Math.Sin(tau*183*t)+.24*Math.Sin(tau*399*t)+noise*.57*Math.Exp(-32*t))*Math.Exp(-13*t);
                            break;
                        case SoundKind.AirCut:
                            wave=(.31*Math.Sin(tau*(590*t-1250*t*t))+smooth*1.4)*Math.Sin(Math.PI*Math.Min(1,t/.26))*Math.Exp(-6*t);
                            break;
                        case SoundKind.FireJet:
                            wave=(.47*Math.Sin(tau*(76*t+290*t*t))+smooth*1.6)*Math.Exp(-7*t);
                            break;
                        case SoundKind.Pickup:
                            wave=(.35*Math.Sin(tau*462*t)+.26*Math.Sin(tau*693*t)*Math.Min(1,t*16))*Math.Exp(-14*t);
                            break;
                        case SoundKind.Anchor:
                        case SoundKind.Recall:
                            wave=(.43*Math.Sin(tau*(k==SoundKind.Anchor ? 260*t+260*t*t : 490*t-420*t*t))+.42*smooth)*Math.Exp(-10*t);
                            break;
                        case SoundKind.Shockwave:
                        case SoundKind.Scatter:
                            wave=(.76*Math.Sin(tau*(98*t-115*t*t))+1.3*smooth+.45*noise*Math.Exp(-48*t))*Math.Exp(-13*t);
                            break;
                        case SoundKind.GustHit:
                            wave=(.58*Math.Sin(tau*(286*t-390*t*t))+.94*smooth)*Math.Exp(-14*t);
                            break;
                        case SoundKind.Repel:
                            wave=(.37*Math.Sin(tau*(176*t-350*t*t))+.60*smooth)*Math.Exp(-11*t);
                            break;
                        case SoundKind.Attunement:
                            wave=(Math.Sin(tau*523.25*t)*Math.Exp(-18*t)+.7*Math.Sin(tau*783.99*t)*Math.Exp(-18*Math.Abs(t-.087)))*.45;
                            break;
                        case SoundKind.Counter:
                            wave=(smooth*1.55+.43*Math.Sin(tau*(780*t-1200*t*t)))*Math.Exp(-12*t);
                            break;
                        case SoundKind.BurnTick:
                            wave=(noise*.48*Math.Exp(-42*t)+smooth*.75+Math.Sin(tau*310*t)*.18)*Math.Exp(-22*t);
                            break;
                        case SoundKind.FlameSlash:
                            wave=(smooth*2.2+Math.Sin(tau*(420*t-320*t*t))*.48+Math.Sin(tau*145*t)*.45)*Math.Sin(Math.PI*Math.Min(1,t/.52))*Math.Exp(-4.5*t);
                            break;
                        case SoundKind.BellToll:
                            {
                                double beatEnv = 1.0 + .16 * Math.Sin(tau * 2.4 * t);
                                wave = (Math.Sin(tau * 110 * t) * .68 + Math.Sin(tau * 220.6 * t) * .42 +
                                    Math.Sin(tau * 304 * t) * .24 + Math.Sin(tau * 438 * t) * .14) * beatEnv * Math.Exp(-2.1 * t);
                                break;
                            }
                        case SoundKind.RelicPick:
                            wave = (Math.Sin(tau * 523.25 * t) * .42 * Math.Exp(-7 * t) +
                                Math.Sin(tau * 659.25 * t) * .38 * Math.Exp(-7 * Math.Abs(t - .06)) +
                                Math.Sin(tau * 783.99 * t) * .44 * Math.Exp(-6 * Math.Abs(t - .12)));
                            break;
                        case SoundKind.StyleUp:
                            wave = (Math.Sin(tau * 587.33 * t) * .35 + Math.Sin(tau * 880 * t) * .32 * Math.Min(1, t * 24)) * Math.Exp(-9 * t);
                            break;
                        case SoundKind.StageClear:
                            wave = (Math.Sin(tau * 293.66 * t) * .50 + Math.Sin(tau * 440 * t) * .42 + Math.Sin(tau * 587.33 * t) * .30 * Math.Min(1, t * 14)) * Math.Exp(-4.2 * t);
                            break;
                        case SoundKind.BossPulse:
                            wave = (Math.Sin(tau * (88 * t - 36 * t * t)) * .92 + Math.Sin(tau * 196 * t) * .38 + smooth * 1.65) * Math.Exp(-4.8 * t);
                            break;
                        case SoundKind.PerfectDodge:
                            // 잔상 회피: 날카로운 시공 감속 스윕 + 수정처럼 맑은 반향
                            wave = (Math.Sin(tau * (980 * t - 1150 * t * t)) * .46 + Math.Sin(tau * 1318.5 * t) * .30 * Math.Exp(-9 * t) + smooth * 1.35 * Math.Exp(-14 * t)) * Math.Exp(-5.5 * t);
                            break;
                        case SoundKind.EchoPulse:
                            // 잔향 충격파: 묵직한 저음 진동 + 맑은 공명 파동
                            wave = (Math.Sin(tau * (160 * t - 80 * t * t)) * .75 + Math.Sin(tau * 660 * t) * .35 * Math.Exp(-8 * t) + smooth * 1.15) * Math.Exp(-5.8 * t);
                            break;
                        case SoundKind.GaleSlash:
                            // 질풍참: 날카롭게 공기를 가르는 초고속 검풍 스윕
                            wave = (smooth * 2.4 + Math.Sin(tau * (820 * t - 1400 * t * t)) * .52 + noise * .32 * Math.Exp(-24 * t)) * Math.Sin(Math.PI * Math.Min(1, t / .36)) * Math.Exp(-5.2 * t);
                            break;
                        case SoundKind.UltActivate:
                            // 천화난무 궁극기 각성: 웅장한 범종 화음 + 화염 폭발 상승음
                            wave = (Math.Sin(tau * 146.83 * t) * .55 + Math.Sin(tau * 293.66 * t) * .45 + Math.Sin(tau * 440 * t) * .35 * Math.Min(1, t * 8) + smooth * 1.45 * Math.Exp(-3.5 * t)) * Math.Exp(-2.2 * t);
                            break;
                        case SoundKind.MeteorSlam:
                            // 공중 강습 찍기: 강렬한 지면 충격파 폭발
                            wave = (Math.Sin(tau * (92 * t - 55 * t * t)) * 1.05 + smooth * 2.1 + noise * .45 * Math.Exp(-28 * t)) * Math.Exp(-5.8 * t);
                            break;
                        case SoundKind.HitMarker:
                            // 오버워치 스타일 초경쾌 타격 확인 "틱!"
                            wave = (Math.Sin(tau * 1480 * t) * .52 + Math.Sin(tau * 2240 * t) * .34 + noise * .22) * Math.Exp(-48 * t);
                            break;
                    }

                    samples[j] = (float)(wave * Math.Min(1, j / 38.0) * Math.Min(1, (samples.Length - j) / 90.0));
                }

                bank[i] = samples;
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                voices.Clear();
                ClearTails();
                active = false;
                CaptionTime = -20;
                last = 0;
                match = round = -1;
            }
        }

        public void ChangeListener(RoundState state)
        {
            lock (gate)
            {
                voices.Clear();
                ClearTails();
                CaptionTime = -20;
                last = state.Events.Count == 0 ? 0 : state.Events[state.Events.Count - 1].Id;
                match = state.Match;
                round = state.Round;
                lastSightPower=0; previousTime=state.Time;
            }
        }

        public void Update(RoundState s, Fighter me, float viewYaw, int hearing)
        {
            lock (gate)
            {
                if (s == null || me == null)
                {
                    active = false;
                    ClearTails();
                    CaptionTime = -20;
                    voices.Clear();
                    last = 0;
                    round = match = -1;
                    return;
                }

                if (round != s.Round || match != s.Match)
                {
                    ClearTails();
                    CaptionTime = -20;
                    voices.Clear();
                    last = 0;
                    round = s.Round;
                    match = s.Match;
                    lastSightPower=0; previousTime=s.Time;
                }

                x = me.X;
                site = s.Site;
                z = me.Z;
                yaw = viewYaw;
                sightLevel = me.SightPower;
                wingActive = me.WingTier;
                active = true;
                if (ear != hearing) { CaptionTime = -20; ClearTails(); }
                ear = hearing;
                if (ear >= 3)
                {
                    voices.Clear();
                    uiVoices.Clear();
                }
                if(hearing<3 && me.Alive && s.Phase==Phase.Playing && me.SightPower==3 && me.Sight==3 &&
                    (lastSightPower<3 || previousTime<me.FlameReady && s.Time>=me.FlameReady) && s.Time>=me.FlameReady)
                    voices.Add(new Voice{Event=new Cue{Actor=me.Id, Kind=SoundKind.Attunement,X=x,Z=z,Time=s.Time},Samples=bank[(int)SoundKind.Attunement]});
                lastSightPower=me.SightPower;
                previousTime=s.Time;
                foreach (var e in s.Events)
                {
                    if (e.Id <= last)
                        continue;
                    last = e.Id;
                    if (s.Time - e.Time > .26f || !Perception.Audible(ear, e.Kind, Room.Len(e.X - x, e.Z - z)))
                        continue;
                    if (voices.Count >= 24)
                        voices.RemoveAt(0);
                    voices.Add(new Voice { Event = e, Samples = bank[(int)e.Kind] });
                    CaptionKind = e.Kind;
                    CaptionTime = e.Time;
                }
            }
        }

        public void Fill(float[] stereo)
        {
            Array.Clear(stereo, 0, stereo.Length);
            lock (gate)
            {
                if (TitleMusic)
                    for (int n = 0; n+1 < stereo.Length; n+=2)
                    {
                        float sample = score[scoreAt++] * Volume;
                        if (scoreAt == score.Length) scoreAt = 0;
                        stereo[n] = stereo[n+1] = sample;
                    }
                else if (CombatAmbience && active && ear < 3 && Volume > 0)
                {
                    // 적응형 전투 BGM (청각 0단 풀 스테레오 -> 1단 모노 -> 2단 먹먹한 로우패스 -> 3단 완전 진공 무음)
                    float targetLead = CombatIntensity >= 2 ? 1f : CombatIntensity == 1 ? .62f : .0f;
                    float bgmGain = Volume * (ear == 2 ? .52f : ear == 1 ? .74f : 1.0f);
                    float bedGain = (sightLevel > 0 || wingActive > 0)
                        ? Volume * (ear == 2 ? .32f : ear == 1 ? .62f : 1f) * (.18f * sightLevel + .16f * wingActive)
                        : 0f;
                    for (int n = 0; n + 1 < stereo.Length; n += 2)
                    {
                        leadBlend += .00025f * (targetLead - leadBlend);
                        float leadSample = combatLead[bgmAt] * leadBlend;
                        float bl = (combatBaseL[bgmAt] + leadSample) * bgmGain;
                        float br = (combatBaseR[bgmAt] + leadSample) * bgmGain;
                        bgmAt++;
                        if (bgmAt >= combatBaseL.Length) bgmAt = 0;
                        if (ear == 1)
                        {
                            float mono = (bl + br) * .5f;
                            bl = br = mono;
                        }
                        else if (ear == 2)
                        {
                            float mono = (bl + br) * .5f;
                            bgmFilter += .085f * (mono - bgmFilter);
                            bl = br = bgmFilter;
                        }
                        if (bedGain > 0)
                        {
                            float sVal = fireBed[ambAt++] * bedGain;
                            if (ambAt >= fireBed.Length) ambAt = 0;
                            bl += sVal;
                            br += sVal;
                        }
                        stereo[n] += bl;
                        stereo[n + 1] += br;
                    }
                }
                if (Volume > 0 && (!active || ear < 3))
                {
                    for (int u = uiVoices.Count - 1; u >= 0; u--)
                    {
                        var uv = uiVoices[u];
                        float ug = uv.Gain * Volume;
                        for (int n = 0; n + 1 < stereo.Length && uv.At < uv.Samples.Length; n += 2)
                        {
                            float sample = uv.Samples[uv.At++] * ug;
                            stereo[n] += sample;
                            stereo[n + 1] += sample;
                        }
                        if (uv.At >= uv.Samples.Length)
                            uiVoices.RemoveAt(u);
                    }
                }
                for (int k = voices.Count - 1; k >= 0; k--)
                {
                    var v = voices[k];
                    float dx = v.Event.X - x, dz = v.Event.Z - z, dis = Room.Len(dx, dz);
                    if (!Perception.Audible(ear, v.Event.Kind, dis))
                    {
                        voices.RemoveAt(k);
                        continue;
                    }

                    float pan = ear == 0 ? Room.Clamp((dx * Room.Cos(yaw) - dz * Room.Sin(yaw)) / Math.Max(.5f, dis), -1, 1) : 0;
                    float gain = ear == 0 ? .46f / (1 + dis * .14f) : .32f;
                    float tone = 1;
                    if (ear == 0 && dis > .5f)
                    {
                        float front = (dx * Room.Sin(yaw) + dz * Room.Cos(yaw)) / dis;
                        tone -= .56f * Math.Max(0, -front);
                        if (!Room.Visible(x, z, v.Event.X, v.Event.Z, site))
                        {
                            tone *= .49f;
                            gain *= .77f;
                        }
                    }
                    if (ear == 2)
                    {
                        gain *= .7f;
                        tone = .12f;
                    }
                    gain *= Volume;
                    float left = gain * (float)Math.Sqrt((1 - pan) * .5f), right = gain * (float)Math.Sqrt((1 + pan) * .5f);
                    for (int n = 0; n + 1 < stereo.Length && v.At < v.Samples.Length; n += 2)
                    {
                        float sample = v.Samples[v.At++];
                        v.Filter += tone * (sample - v.Filter);
                        sample = v.Filter;

                        stereo[n] += sample * left;
                        stereo[n + 1] += sample * right;
                    }

                    if (v.At >= v.Samples.Length)
                        voices.RemoveAt(k);
                }
                if (active && ear==0 && Volume>0) Reflections(stereo);
                else ClearTails();
            }
        }

        void ClearTails()
        {
            if (hasTail) Array.Clear(delay,0,delay.Length);
            hasTail=false;
        }

        void Reflections(float[] stereo)
        {
            int tap = site==Venue.BellCourt ? 3340 : site==1 ? 692 : site==2 ? 2892 : 1738;
            float wet = site==Venue.BellCourt ? .038f : site==1 ? .065f : site==2 ? .25f : .155f;
            for (int i=0;i+1<stereo.Length;i+=2)
            {
                float l=delay[(writeAt-tap)&8191], r=delay[(writeAt-tap-212+1)&8191];
                delay[writeAt] = stereo[i] + r*.17f;
                delay[writeAt+1] = stereo[i+1] + l*.17f;
                stereo[i] += (l*.80f+r*.20f)*wet;
                stereo[i+1] += (r*.80f+l*.20f)*wet;
                writeAt=(writeAt+2)&8191;
            }
            hasTail=true;
        }
    }
}
