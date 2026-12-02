using System;
using System.Collections.Generic;

namespace Janhyang
{
    public interface ISurface
    {
        void Fill(float x, float y, float w, float h, int rgb, int alpha);
        void Text(string value, float x, float y, float w, float h, float size, int color, bool bold, int align);
        void Line(float x1, float y1, float x2, float y2, int color, float width);
        void Image(float x, float y, float w, float h);
        void Art(float x, float y, float w, float h);
    }

    public enum ScreenId
    {
        Home,
        Join,
        Help,
        Connecting,
        Lobby,
        Play,
        Solo,
        Multiplayer,
        Online,
        Records,
        Sanctum,
        Achievements
    }

    public partial class Client : IDisposable
    {
        const int White = 0xF2F2E9, Ink = 0x1A201F, Panel = 0x212A28, Muted = 0xB0BCB4, Orange = 0xEE7956, Edge = 0x48534F, Gold = 0xF5CE7A;
        public readonly Session Net = new Session();
        public readonly Scene Scene;
        public readonly Soundscape Sound = new Soundscape();
        public readonly PlayerProfile Profile = new PlayerProfile();
        public ScreenId Screen = ScreenId.Home;
        public bool Paused, OptionsOpen, ShowFps;
        public float CurrentFps;
        public int Volume { get; private set; }
        public int Sensitivity { get; private set; }
        public Action<int, int> SaveOptions;
        public string JoinAddress = "", Address = "", Toast = "";
        public Action<string> Copy;
        public Action Exit;
        float time, toastEnd;
        float hpTrail = 1f, hpTrailHold, bossHpTrail = 1f, bossTrailHold, stylePopUntil;
        int lastStyleGrade;
        int lastRound = -1, lastMatch = -1, roomPage, syncedAchievesMask, lastAwardedMatch = -1;
        AchieveToast activeToast;
        int watched = -1;
        public bool Spectating { get { return watched >= 0; } }
        readonly List<Button> buttons = new List<Button>();
        class Button
        {
            public float X, Y, W, H;
            public Action Click;
        }

        public Client(int width, int height)
        {
            Scene = new Scene(width, height);
            LoadOptions(8, 3);
        }

        public void LoadOptions(int volume, int sensitivity)
        {
            Volume = Math.Max(0, Math.Min(10, volume));
            Sensitivity = Math.Max(1, Math.Min(10, sensitivity));
            Sound.Volume = Volume / 10f;
        }

        void ChangeOption(bool audio, int step)
        {
            LoadOptions(Volume + (audio ? step : 0), Sensitivity + (audio ? 0 : step));
            if (SaveOptions != null)
                SaveOptions(Volume, Sensitivity);
        }

        public bool InGame
        {
            get
            {
                return Screen == ScreenId.Play && !Paused && !OptionsOpen && Net.State != null && !Net.State.AwaitingRelic && (Net.State.Phase == Phase.Playing || Net.State.Phase == Phase.Ready) && Net.Me != null && Net.Me.Alive;
            }
        }

        public void Practice()
        {
            activeTrial = -1;
            Net.Practice(selectedSite, freeRule, freeDifficulty,freePlay?freeTarget:3);
            EnterArena();
        }

        public void Train()
        {
            activeTrial = -1;
            Net.Train();
            EnterArena();
        }

        public void FieldRun()
        {
            activeTrial=-1; Net.Practice(Venue.Harbor,Rule.Survival,2,1,2); EnterArena();
        }

        public void BellDuel()
        {
            activeTrial=-1;
            Net.Practice(Venue.BellCourt,Rule.Duel,2,5,1);
            EnterArena();
        }

        public void PressureDrill()
        {
            activeTrial=-1;Net.Train(false,false,true);EnterArena();
        }

        public void ReturnDrill()
        {
            activeTrial=-1;
            Net.Train(false,true);
            EnterArena();
        }

        public void PowerLab()
        {
            activeTrial=-1;
            Net.Train(true);
            EnterArena();
        }

        void EnterArena()
        {
            watched = -1;
            balanceOpen=false;
            Scene.ResetPerception();
            Scene.Theme = Profile.ActiveTheme;
            Sound.TitleMusic = false;
            Sound.Clear();
            Paused = false;
            Screen = ScreenId.Play;
            recordedMatch = -1;
            syncedAchievesMask = 0;
        }

        public void Host()
        {
#if JANHYANG_WEB
            Net.Notice = Loc.T("브라우저 버전은 싱글플레이 전용입니다. 멀티플레이는 상단의 Windows 풀버전을 다운로드하세요!", "Browser build is singleplayer-only. Download the Windows build above for Multiplayer!");
            return;
#else
            activeTrial = -1; recordedMatch = -1;
            if (Net.Host(Wire.Port))
            {
                Address = Session.Address() + ":" + Net.Port;
                Screen = ScreenId.Lobby;
            }
            else
                Screen = ScreenId.Home;
#endif
        }

        public void Join()
        {
#if JANHYANG_WEB
            Net.Notice = Loc.T("브라우저 버전은 싱글플레이 전용입니다. 멀티플레이는 상단의 Windows 풀버전을 다운로드하세요!", "Browser build is singleplayer-only. Download the Windows build above for Multiplayer!");
            return;
#else
            activeTrial = -1; recordedMatch = -1;
            connectionPage = ScreenId.Join;
            Net.Join(JoinAddress);
            Screen = Net.RoleNow == Role.Joining ? ScreenId.Connecting : ScreenId.Join;
#endif
        }

        public void Home()
        {
            watched = -1;
            Net.Leave();
            Sound.Clear();
            Scene.ResetPerception();
            Paused = false;
            OptionsOpen = false;
            Screen = ScreenId.Home;
            lastRound = lastMatch = -1;
            activeTrial = -1;
            recordedMatch = -1;
            balanceOpen=false;
            Book.Flush();
        }

        public void Esc()
        {
            if(guideOpen){guideOpen=false;return;}
            if(balanceOpen){balanceOpen=false;return;}
            if (OptionsOpen)
                OptionsOpen = false;
            else if (Screen == ScreenId.Play)
            {
                Paused = !Paused;
                Net.Suspended = Paused;
                Net.Local.Fire = false;
                Net.Local.Side = Net.Local.Forward = 0;
            }
            else if (Screen == ScreenId.Join || Screen == ScreenId.Online)
            {
                Net.Leave();
                Screen = ScreenId.Multiplayer;
            }
            else if (Screen != ScreenId.Home)
                Home();
            else if (Exit != null)
                Exit();
        }

        public void Ability(int axis, bool down)
        {
            if (!InGame || Net.State.Phase != Phase.Playing)
                return;
            int v = axis == 0 ? Net.Local.Sight : Net.Local.Ear;
            v = Math.Max(0, Math.Min(3, v + (down ? -1 : 1)));
            if (axis == 0)
                Net.Local.Sight = v;
            else
                Net.Local.Ear = v;
        }

        public void Restore()
        {
            if (InGame)
            {
                Net.Local.Sight = Net.Local.Ear = 0;
            }
        }

        public void Aim(float dx, float dy)
        {
            if (InGame)
            {
                Net.Local.Yaw = Room.Wrap(Net.Local.Yaw + dx);
                Net.Local.Pitch = Room.Clamp(Net.Local.Pitch + dy, -1.03f, 1.03f);
            }
        }

        public void AimMouse(float dx, float dy)
        {
            float factor = .12f + Sensitivity * Sensitivity * .008f + .042f * Sensitivity;
            Aim(dx * factor, dy * factor);
        }

        public void Attack(bool down)
        {
            if (InGame && Net.State.Phase == Phase.Playing && down)
            {
                Net.Local.Fire = true;
                unchecked
                {
                    Net.Local.Trigger++;
                }
            }
            else
                Net.Local.Fire = false;
        }

        public void Weapon(int n)
        {
            if (Screen == ScreenId.Play && !Paused && !OptionsOpen && Net.State != null && Net.State.AwaitingRelic)
            {
                PickRelic(n);
                return;
            }
            if (InGame && n>=0 && n<=2 && (Net.Me.Weapons & (1<<n))!=0)
                Net.Local.Weapon = n;
        }

        public void PickRelic(int slot)
        {
            if (Net.State != null && Net.State.AwaitingRelic && Net.PickRelic(slot))
                Scene.ResetPerception();
        }

        public bool MapHeld;
        public void Collect() { if(InGame && Net.State.Phase==Phase.Playing) unchecked {Net.Local.Collect++;} }
        public void UseSupply() { if(InGame && Net.State.Phase==Phase.Playing) unchecked {Net.Local.Tool++;} }
        public void Mend() { if(InGame && Net.State.Phase==Phase.Playing) unchecked {Net.Local.Mend++;} }

        public void Guard()
        {
            if (InGame && Net.State.Phase == Phase.Playing)
                unchecked { Net.Local.Guard++; }
        }
        public void CastFlame()
        {
            if(!InGame || Net.State.Phase!=Phase.Playing) return;
            if(Net.Local.Sight==0 && Net.State.Rule==Rule.Survival) Net.Local.Sight=1;
            unchecked {Net.Local.Cast++;}
        }

        public void TakeFlight()
        {
            if(!InGame || Net.State.Phase!=Phase.Playing) return;
            if(Net.Local.Ear==0 && Net.State.Rule==Rule.Survival) Net.Local.Ear=1;
            unchecked {Net.Local.Wing++;}
        }

        public void EchoPulse()
        {
            if (InGame && Net.State.Phase == Phase.Playing)
                unchecked { Net.Local.Pulse++; }
        }

        public void Ultimate()
        {
            if (InGame && Net.State.Phase == Phase.Playing)
                unchecked { Net.Local.Ultimate++; }
        }

        public void Jump()
        {
            if (!InGame || Net.State.Phase != Phase.Playing) return;
            unchecked { Net.Local.Jump++; }
            // 공중에서 점프를 한 번 더 누르면 청각 차단 상태일 때 자연스럽게 비행 발동
            var me = Net.Me;
            if (me != null && me.WingTier == 0 && me.EarPower > 0 && Net.State.Time >= me.WingReady)
            {
                float ground = Room.Support(me.X, me.Z, .31f, Net.State.Site);
                if (me.Altitude > ground + .36f && me.Vertical < 4.8f)
                    unchecked { Net.Local.Wing++; }
            }
        }

        public void Dash()
        {
            if (InGame && Net.State.Phase == Phase.Playing)
                unchecked { Net.Local.Dash++; }
        }

        public void Decoy()
        {
            if (InGame && Net.State.Phase == Phase.Playing && Net.State.Lesson == Lesson.None)
                unchecked { Net.Local.Decoy++; }
        }

        public void Update(float dt)
        {
            time += dt;
            Net.Update(dt);
            if ((Screen == ScreenId.Connecting || Screen == ScreenId.Lobby || Screen == ScreenId.Play) && Net.RoleNow == Role.Menu)
            {
                Screen = Screen == ScreenId.Connecting ? connectionPage : ScreenId.Multiplayer;
                Paused = OptionsOpen = false;
            }

            if (Net.State != null && Net.Me != null)
            {
                Scene.Theme = Profile.ActiveTheme;
                if (Net.State.Phase == Phase.Lobby)
                {
                    Screen = ScreenId.Lobby;
                    Paused = OptionsOpen = false;
                    Net.Suspended = false;
                }
                else if (Screen == ScreenId.Lobby || Screen == ScreenId.Connecting)
                    Screen = ScreenId.Play;
                if (lastRound != Net.State.Round || lastMatch != Net.State.Match)
                {
                    watched = -1;
                    Scene.ResetPerception();
                    balanceOpen=false;
                    hpTrail = 1f; hpTrailHold = 0;
                    bossHpTrail = 1f; bossTrailHold = 0;
                    lastStyleGrade = 0;
                    if (lastMatch != Net.State.Match) syncedAchievesMask = 0;
                    lastRound = Net.State.Round;
                    lastMatch = Net.State.Match;
                }

                // 플레이어 & 보스 체력 지연 피격 잔상(Damage Trail) 부드러운 추적
                float curHpR = Room.Clamp(Net.Me.Hp / (float)Math.Max(1, Net.Me.MaxHp), 0, 1);
                if (curHpR < hpTrail - .002f)
                {
                    if (hpTrailHold <= 0) hpTrailHold = .20f;
                    else
                    {
                        hpTrailHold -= dt;
                        if (hpTrailHold <= 0) hpTrail = Math.Max(curHpR, hpTrail - dt * .62f);
                    }
                }
                else
                {
                    hpTrail = curHpR;
                    hpTrailHold = 0;
                }
                Fighter activeBoss = null;
                for (int bi = 1; bi < Net.State.Fighters.Length; bi++)
                    if (Net.State.Fighters[bi] != null && Net.State.Fighters[bi].Alive && Campaign.IsBoss(Net.State.Fighters[bi].Archetype))
                        activeBoss = Net.State.Fighters[bi];
                if (activeBoss != null)
                {
                    float bR = Room.Clamp(activeBoss.Hp / (float)Math.Max(1, activeBoss.MaxHp), 0, 1);
                    if (bR < bossHpTrail - .002f)
                    {
                        if (bossTrailHold <= 0) bossTrailHold = .16f;
                        else
                        {
                            bossTrailHold -= dt;
                            if (bossTrailHold <= 0) bossHpTrail = Math.Max(bR, bossHpTrail - dt * .52f);
                        }
                    }
                    else { bossHpTrail = bR; bossTrailHold = 0; }
                }
                else { bossHpTrail = 1f; bossTrailHold = 0; }

                int curGrade = StyleRank.Grade(Net.State.StyleMeter);
                if (curGrade > lastStyleGrade) stylePopUntil = time + .42f;
                lastStyleGrade = curGrade;

                // 실시간 업적 해금 동기화 (스팀 도전과제 토스트 즉시 연동)
                int runAch = Net.State.RunAchieves;
                int freshAch = runAch & ~syncedAchievesMask;
                if (freshAch != 0)
                {
                    syncedAchievesMask |= freshAch;
                    for (int ai = 0; ai < PlayerProfile.AchieveCount; ai++)
                        if ((freshAch & (1 << ai)) != 0)
                            Profile.Unlock((AchieveId)ai);
                }

                if (Net.State.Phase == Phase.MatchOver)
                {
                    if (Net.State.Lesson == Lesson.None && recordedMatch != Net.State.Match)
                    {
                        lastRecord = Book.Finish(Net.State,Net.Me,!Net.Offline,activeTrial);
                        recordedMatch = Net.State.Match;
                    }
                    if (Net.State.Lesson == Lesson.None && lastAwardedMatch != Net.State.Match)
                    {
                        lastAwardedMatch = Net.State.Match;
                        int shards = Net.State.ShardsAwarded;
                        if (shards <= 0 && (Net.State.Rule != Rule.Gauntlet && Net.State.Rule != Rule.Endless))
                            shards = (Net.State.Winner == Net.Me.Id ? 45 : 20) + Net.Me.Knockouts * 8;
                        Profile.GrantShards(shards);
                        Profile.LifetimeParries += Net.Me.Parries;
                        Profile.LifetimePerfectDodges += Net.Me.PerfectDodges;
                        if (Profile.LifetimeParries >= 5) Profile.Unlock(AchieveId.ParryMaster);
                        if (Net.State.Rule == Rule.Gauntlet && Net.State.Winner == Net.Me.Id)
                        {
                            if (Net.State.Ascension > 0) Profile.Unlock(AchieveId.AscensionClear);
                            if (Net.State.Ascension + 1 > Profile.MaxAscensionUnlocked && Profile.MaxAscensionUnlocked < PlayerProfile.MaxAscension)
                                Profile.MaxAscensionUnlocked = Net.State.Ascension + 1;
                        }
                        Profile.Save();
                    }
                    Paused = OptionsOpen = false;
                    Net.Suspended = false;
                }

                if (Spectating && (Net.Me.Alive || Net.State.Phase != Phase.Playing)) SelectViewer(-1);
                if (Spectating && (Net.State.Fighters[watched] == null || !Net.State.Fighters[watched].Alive)) NextViewer();
                Fighter listener = Spectating ? Net.State.Fighters[watched] : Net.Me;
                bool bossPresent = false;
                for (int bi = 1; bi < Net.State.Fighters.Length; bi++)
                    if (Net.State.Fighters[bi] != null && Net.State.Fighters[bi].Alive && Campaign.IsBoss(Net.State.Fighters[bi].Archetype))
                        bossPresent = true;
                Sound.CombatIntensity = bossPresent ? 2 : StyleRank.Grade(Net.State.StyleMeter) >= 2 ? 1 : 0;
                Sound.TitleMusic = Music && Screen != ScreenId.Play;
                Sound.CombatAmbience = Music && Screen == ScreenId.Play && Net.State.Phase == Phase.Playing && !Net.State.AwaitingRelic;
                Sound.Update(Net.Suspended && Net.Offline ? null : Net.State, listener, Spectating ? listener.Yaw : Net.Local.Yaw, Spectating ? listener.Ear : Net.Local.Ear);
            }
            else
            {
                Sound.TitleMusic = Music && Screen != ScreenId.Play;
                Sound.CombatAmbience = false;
                Sound.CombatIntensity = 0;
                Sound.Update(null, null, 0, 3);
            }

            // 업적 토스트 큐 갱신
            if (activeToast != null && time >= activeToast.Until)
                activeToast = null;
            if (activeToast == null && Profile.PendingToasts.Count > 0)
            {
                activeToast = new AchieveToast { Id = Profile.PendingToasts.Dequeue(), Until = time + 4.0f };
                Sound.PlayUi(1);
            }
        }

        public void RenderWorld()
        {
            if (Screen == ScreenId.Play && Net.Me != null)
            {
                RoundState frame = Net.DisplayState();
                Fighter viewer = frame.Fighters[Spectating ? watched : Net.LocalId];
                Scene.Game(frame, viewer, Spectating ? viewer.Yaw : Net.Local.Yaw, Spectating ? viewer.Pitch : Net.Local.Pitch,
                    Spectating ? viewer.Sight : Net.Local.Sight, Spectating ? viewer.Ear : Net.Local.Ear);
            }
            else if (Screen == ScreenId.Solo)
                Scene.Tour(selectedSite, Steady ? 0 : time, false);
        }

        void SelectViewer(int id)
        {
            if (watched == id) return;
            watched = id;
            Scene.ResetPerception();
            Sound.ChangeListener(Net.State);
        }

        void NextViewer()
        {
            if (Net.Me == null || Net.Me.Alive || Net.State.Phase != Phase.Playing) return;
            int origin = Spectating ? watched : Net.LocalId;
            for (int i = 1; i <= Net.State.Fighters.Length; i++)
            {
                int id = (origin + i) % Net.State.Fighters.Length;
                Fighter target = Net.State.Fighters[id];
                if (target == null || !target.Alive) continue;
                SelectViewer(id);
                return;
            }
            SelectViewer(-1);
        }

        public void Click(float x, float y)
        {
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                var b = buttons[i];
                if (x >= b.X && x <= b.X + b.W && y >= b.Y && y <= b.Y + b.H)
                {
                    focusIndex = -1;
                    Sound.PlayUi(0);
                    b.Click();
                    return;
                }
            }
        }

        public bool OverButton(float x, float y)
        {
            foreach (var b in buttons)
                if (x >= b.X && x <= b.X + b.W && y >= b.Y && y <= b.Y + b.H)
                    return true;
            return false;
        }

        void Feedback(string t)
        {
            Toast = t;
            toastEnd = time + 2.3f;
        }

        public void Append(string value)
        {
            if (!EditingText)
                return;
            if (Screen == ScreenId.Online)
            {
                if(!ownServer)
                {
                    foreach(char ch in (value??"").Trim()) if(FriendInput.Length<160 && (char.IsLetterOrDigit(ch) || ".-_".IndexOf(ch)>=0)) FriendInput+=ch;
                    return;
                }
                foreach (char raw in value)
                {
                    char c = char.ToUpperInvariant(raw);
                    if (codeField && InviteCode.Length < 6 && RoomInvite.Alphabet.IndexOf(c) >= 0) InviteCode += c;
                    if (!codeField && ServerAddress.Length < 250 && (char.IsLetterOrDigit(raw) || ".:/-[]".IndexOf(raw) >= 0)) ServerAddress += raw;
                }
                return;
            }
            foreach (char ch in value)
                if (JoinAddress.Length < 100 && (char.IsLetterOrDigit(ch) || ".:-".IndexOf(ch) >= 0))
                    JoinAddress += ch;
        }

        public void Backspace()
        {
            if (Screen == ScreenId.Online)
            {
                if(!ownServer) { if(FriendInput.Length>0) FriendInput=FriendInput.Substring(0,FriendInput.Length-1);return; }
                if (codeField && InviteCode.Length > 0) InviteCode = InviteCode.Substring(0,InviteCode.Length-1);
                if (!codeField && ServerAddress.Length > 0) ServerAddress = ServerAddress.Substring(0,ServerAddress.Length-1);
                return;
            }
            if (Screen == ScreenId.Join && JoinAddress.Length > 0)
                JoinAddress = JoinAddress.Substring(0, JoinAddress.Length - 1);
        }

        public void Enter()
        {
            if (focusIndex >= 0 && focusIndex < buttons.Count && !InGame)
                buttons[focusIndex].Click();
            else if (Screen == ScreenId.Online)
                OnlineStart(false);
            else if (Screen == ScreenId.Join)
                Join();
            else if (Screen == ScreenId.Lobby && Net.IsLeader)
                Net.Start();
            else if (Screen == ScreenId.Play && !Paused && !OptionsOpen && Net.Me != null && !Net.Me.Alive)
                NextViewer();
        }

        static void DrawText(ISurface canvas, string t, float x, float y, float w, float h, float size, int col, bool b = false, int align = 0)
        {
            canvas.Text(t, x, y, w, h, size, col, b, align);
        }

        static void FillRect(ISurface canvas, float x, float y, float w, float h, int color, int a = 255)
        {
            canvas.Fill(x, y, w, h, color, a);
        }

        void DrawButton(ISurface canvas, string label, float x, float y, float w, float h, Action click, bool primary = false, bool enabled = true)
        {
            bool selected = enabled && (focusIndex == buttons.Count || (pointerX >= x && pointerX <= x+w && pointerY >= y && pointerY <= y+h));
            // 입체 드롭 섀도우
            FillRect(canvas, x + 1, y + 2, w, h, 0x05090B, 145);
            int bg = enabled
                ? (primary ? (selected ? 0xFFA574 : Orange) : (selected ? 0x2F4744 : 0x1A292B))
                : 0x1E2626;
            FillRect(canvas, x, y, w, h, bg, enabled ? 245 : 210);
            // 상단 1px 베벨 하이라이트 + 외곽 테두리
            if (enabled)
            {
                FillRect(canvas, x + 1, y + 1, w - 2, 1, primary ? 0xFFD0AE : (selected ? 0x6AA39A : 0x3D5755), primary ? 165 : 150);
                int border = primary ? (selected ? 0xFFE3C8 : 0xF59672) : (selected ? Orange : 0x324A48);
                canvas.Line(x, y, x + w, y, border, selected ? 1.5f : 1f);
                canvas.Line(x, y + h, x + w, y + h, primary ? 0xA84B2E : 0x101A1B, 1.4f);
                canvas.Line(x, y, x, y + h, border, 1f);
                canvas.Line(x + w, y, x + w, y + h, border, 1f);
                if (selected)
                {
                    FillRect(canvas, x, y, 4, h, primary ? White : Orange);
                    float b = Math.Min(8f, h * .24f);
                    canvas.Line(x + w - b, y, x + w, y, primary ? White : Orange, 2);
                    canvas.Line(x + w, y, x + w, y + b, primary ? White : Orange, 2);
                }
            }
            else
            {
                canvas.Line(x, y, x + w, y, 0x2B3635, 1);
                canvas.Line(x, y + h, x + w, y + h, 0x151D1C, 1);
            }
            DrawText(canvas, label, x + 14, y, w - 28, h, h <= 38 ? 15 : 17, enabled ? (primary ? Ink : White) : 0x7A8983, true, 1);
            if (enabled)
                buttons.Add(new Button { X = x, Y = y, W = w, H = h, Click = click });
        }

        void Logo(ISurface canvas, float x, float y)
        {
            canvas.Line(x, y + 17, x + 9, y + 6, Orange, 3);
            canvas.Line(x + 7, y + 22, x + 19, y + 7, Orange, 3);
            canvas.Line(x + 17, y + 22, x + 26, y + 11, Orange, 3);
        }

        public void Paint(ISurface canvas)
        {
            PaintBody(canvas);
            DrawGlobalOverlays(canvas);
        }

        void DrawGlobalOverlays(ISurface c)
        {
            // FPS 카운터 (전 화면 겹침 제로 위치 배치)
            if (ShowFps && CurrentFps > .5f)
            {
                if (Screen == ScreenId.Home && !OptionsOpen && !guideOpen)
                {
                    FillRect(c, 240, 20, 74, 24, 0x0B1416, 190);
                    DrawText(c, ((int)Math.Round(CurrentFps)) + " FPS", 242, 20, 70, 24, 12, 0x9DE1D3, true, 1);
                }
                else
                {
                    FillRect(c, 562, 1, 76, 16, 0x0B1416, 195);
                    DrawText(c, ((int)Math.Round(CurrentFps)) + " FPS", 564, 0, 72, 17, 11, 0x9DE1D3, true, 1);
                }
            }
            // 스팀 스타일 도전과제 달성 실시간 토스트 팝업 (HUD·스타일 랭크·카드 겹침 제로 배치)
            if (activeToast != null)
            {
                float remain = activeToast.Until - time;
                float fade = Room.Clamp(Math.Min((4.0f - remain) / .25f, remain / .45f), 0, 1);
                bool inLiveCombat = Screen == ScreenId.Play && Net.State != null && !Net.State.AwaitingRelic && Net.State.Phase == Phase.Playing;
                float tx = inLiveCombat ? 24 : (Screen == ScreenId.Play ? 846 : 24);
                float ty = inLiveCombat ? 476 : (Screen == ScreenId.Play ? 626 : 636);
                float tw = inLiveCombat ? 324 : 332;
                int aBg = (int)(238 * fade), aBar = (int)(255 * fade);
                DrawFrame(c, tx, ty, tw, 72, 0x0E191C, aBg, Gold, true);
                FillRect(c, tx, ty, 5, 72, Gold, aBar);
                DrawText(c, Loc.T("★ 도전과제 달성  (+35 잔향석)", "★ ACHIEVEMENT (+35 Shards)"), tx + 16, ty + 6, tw - 24, 20, 12, Gold, true);
                DrawText(c, PlayerProfile.AchieveName(activeToast.Id), tx + 16, ty + 26, tw - 24, 22, 16, White, true);
                DrawText(c, PlayerProfile.AchieveDesc(activeToast.Id), tx + 16, ty + 48, tw - 24, 18, 11, Muted);
            }
        }

        void PaintBody(ISurface canvas)
        {
            if (focusScreen != Screen || focusOptions != OptionsOpen)
            { focusIndex = -1; focusScreen = Screen; focusOptions = OptionsOpen; }
            buttons.Clear();
            FillRect(canvas, 0, 0, 1200, 720, Ink);
            if(guideOpen){ PowerGuide(canvas);return; }
            if (OptionsOpen)
            {
                canvas.Art(0, 0, 1200, 720);
                FillRect(canvas, 0, 0, 1200, 720, 0x141C19, 215);
                Settings(canvas);
                return;
            }
            if (Screen == ScreenId.Play && Net.State != null)
            {
                GameHud(canvas);
                return;
            }

            if (FrontPage(canvas)) return;

            canvas.Art(0, 0, 1200, 720);
            FillRect(canvas, 0, 0, 1200, 720, 0x141C19, 210);
            if (Screen == ScreenId.Help)
            {
                FillRect(canvas, 170, 58, 860, 604, Ink);
                Logo(canvas, 214, 95);
                DrawText(canvas, "조작법", 253, 80, 580, 58, 34, White, true);
                string[] keys =
                {
                    "W A S D  /  Space (2회)",
                    "좌클릭  /  우클릭",
                    "Shift (또는 F)",
                    "C  /  X  /  V",
                    "Z (궁극기 100%)",
                    "Q  /  E   (Ctrl+Q/E)",
                    "R  /  Esc"
                };
                string[] descriptions =
                {
                    "이동 · 시점 전환 / 점프 · 2단 점프 · 벽차기",
                    "3연격 잔향검(3타 검기) / 정밀 패링·튕겨내기 (성공 시 쿨 초기화!)",
                    "질풍참 — 바라보는 3D 방향 관통 돌진 베기 (처치 시 쿨 즉시 초기화!)",
                    "업화 파동·화염탄 / 천공 도약·강습 찍기 / 잔향 충격파(가드붕괴+표식+35%)",
                    "천화난무 · 잔향 해방 (7.5초 각성, 재입력 시 필살 잔향의 일섬!)",
                    "시각·청각 차단 올리기 / Ctrl(또는 Alt)+Q·E 한 단계 회복 (Shift와 완전 분리)",
                    "두 감각 즉시 모두 회복 / 일시 정지 메뉴"
                };
                for (int i = 0; i < keys.Length; i++)
                {
                    float y = 141 + i * 37;
                    DrawText(canvas, keys[i], 219, y, 265, 39, 17, Orange, true);
                    DrawText(canvas, descriptions[i], 491, y, 493, 39, 17, White);
                    canvas.Line(220, y + 39, 980, y + 39, 0x35423B, 1);
                }

                DrawText(canvas, "서바이벌     T  줍기     B  장비 스킬     H  구급함     M 누르기  보급 지도", 220, 448, 765, 35, 17, White);
                DrawText(canvas, "시각 1·2·3단은 공격력 +25/+50/+85% 및 분사·화염탄·태양 폭발탄(2단부터 화염 검기)을 엽니다. 청각 1·2·3단은 이동 가속과 도약·활공·자유 비행을 엽니다. 공중에서 Space를 다시 누르거나 X로 비행합니다. 양쪽 3단 공명 시 잔향의 일섬(135 피해)!", 220, 482, 761, 74, 15, Muted);
                DrawButton(canvas, "감각 훈련 시작", 220, 568, 234, 49, Train);
                DrawButton(canvas, "능력표", 468, 568, 118, 49, delegate { guideOpen=true; });
                DrawButton(canvas, "능력 연습장", 597, 568, 174, 49, PowerLab);
                DrawButton(canvas, "돌아가기", 787, 568, 192, 49, Home, true);
                return;
            }

            FillRect(canvas, 255, 103, 690, 507, Ink);
            Logo(canvas, 299, 142);
            bool lobby = Screen == ScreenId.Lobby;
            DrawText(canvas, lobby ? "대기실" : Screen == ScreenId.Connecting ? "방에 연결 중" : "방 참가", 338, 132, 540, 65, 37, White, true);
            if (Screen == ScreenId.Join)
            {
                var rooms = Net.Rooms.Found;
                DrawText(canvas, "같은 네트워크의 대기실", 303, 211, 365, 36, 19, White, true);
                if (rooms.Count > 2)
                    DrawButton(canvas, "다음 방", 620, 212, 99, 34, delegate { roomPage = (roomPage + 1) % ((rooms.Count + 1) / 2); });
                DrawButton(canvas, Net.Rooms.Searching ? "찾는 중" : "다시 찾기", 736, 212, 157, 34, delegate
                {
                    roomPage = 0;
                    Net.Rooms.Search(Wire.Port);
                }, false, !Net.Rooms.Searching);
                if (rooms.Count == 0)
                    DrawText(canvas, Net.Rooms.Searching ? "열려 있는 방을 찾고 있습니다…" : "찾은 방이 없습니다. 아래에 방 주소를 입력할 수 있습니다.", 303, 261, 590, 64, 16, Muted);
                for (int i = roomPage * 2; i < rooms.Count && i < roomPage * 2 + 2; i++)
                {
                    ListedRoom room = rooms[i];
                    DrawButton(canvas, room.Address + "     ·     " + room.Seats + " / 3명     ·     참가", 303, 254 + i % 2 * 42, 590, 38, delegate { JoinAddress = room.Address; Join(); });
                }
                DrawText(canvas, "주소로 직접 참가", 303, 350, 585, 35, 18, White, true);
                FillRect(canvas, 303, 390, 590, 55, 0x303A36);
                DrawText(canvas, JoinAddress == "" ? "예: 192.168.0.12:39467" : JoinAddress, 319, 390, 557, 55, 21, JoinAddress == "" ? Muted : White);
                canvas.Line(303, 445, 893, 445, Orange, 2);
                DrawText(canvas, Net.Notice == "" ? "방장 주소를 붙여넣고 Enter를 누르세요." : Net.Notice, 303, 454, 590, 41, 15, Net.Notice == "" ? Muted : Orange);
                DrawButton(canvas, "이 주소로 참가", 573, 508, 321, 56, Join, true, JoinAddress.Length > 0);
                DrawButton(canvas, "돌아가기", 302, 508, 251, 56, Home);
            }
            else if (lobby)
            {
                bool host = Net.IsLeader;
                bool online = !string.IsNullOrEmpty(Net.Code);
                bool coded = Net.IsFriendRoom;
                int count = Net.State == null ? 0 : Net.State.Count;
                DrawText(canvas, coded ? "친구에게 초대 코드만 보내세요. 방장이 나가면 방이 닫힙니다." : online ? "같은 전용 서버에 접속한 친구에게 코드를 알려 주세요." : host ? "친구에게 방 주소를 보내세요." : "방장이 경기를 시작하면 함께 입장합니다.", 303, 210, 590, 38, 18, White);
                if (host || online || coded)
                {
                    FillRect(canvas, 303, 270, 590, 56, 0x303A36);
                    DrawText(canvas, coded ? Net.FriendCode==null ? "인터넷 경로 준비 중…" : "JH4 · "+Net.FriendCode.Substring(Net.FriendCode.Length-8) : online ? Net.Code : Address, 319, 270, 410, 56, 24, White, true);
                    DrawButton(canvas, time < toastEnd ? Toast : coded || online ? "코드 복사" : "주소 복사", 765, 278, 118, 40, delegate
                    {
                        if (Copy != null)
                        {
                            Copy(coded ? Net.FriendCode : online ? Net.Code : Address);
                            Feedback("복사됨");
                        }
                    },false,!coded || Net.FriendCode!=null);
                }

                DrawText(canvas, "참가자  " + count + " / 3", 303, 344, 570, 42, 20, White, true);
                if (Net.State != null)
                    for (int i = 0; i < 3; i++)
                    {
                        float bx = 304 + i * 198;
                        var player = Net.State.Fighters[i];
                        FillRect(canvas, bx, 401, 183, 44, 0x303935);
                        if (player != null)
                            FillRect(canvas, bx, 401, 4, 44, Room.Colors[i]);
                        DrawText(canvas, player == null ? "빈자리" : Room.Names[i] + (i == Net.LocalId ? "  ·  나" : ""), bx + 11, 401, 166, 44, 16, player == null ? Muted : White);
                    }

                if (Net.State != null)
                {
                    int site = Net.Local.LobbyAction == 3 && host ? Net.Local.SiteChoice : Net.State.Site;
                    Rule rule = Net.Local.LobbyAction == 3 && host ? (Rule)Net.Local.RuleChoice : Net.State.Rule;
                    int target=Net.Local.LobbyAction==3 && host ? Net.Local.TargetChoice:Net.State.TargetScore;
                    DrawButton(canvas,rule==Rule.Survival ? "단판 생존" : target+"점 선승"+(host?"   ›":""),709,347,184,39,delegate{Net.Choose(site,rule,target==7 ? 3:target+2);},false,host && rule!=Rule.Survival);
                    DrawButton(canvas,Venue.All[site].Name+(host ? "   ›" : ""),303,457,294,38,delegate { int next=(site+1)%Venue.All.Length;Net.Choose(next,next==Venue.Harbor ? Rule.Survival : rule==Rule.Survival ? Rule.Control : rule); },false,host);
                    DrawButton(canvas,Challenge.RuleName(rule)+(host ? "   ›" : ""),611,457,282,38,delegate { Net.Choose(site,(Rule)(((int)rule+1)%4)); },false,host);
                }
                DrawButton(canvas, host ? (count >= 2 ? "경기 시작" : "친구를 기다리는 중") : "방장 시작 대기", 565, 516, 329, 56, delegate
                {
                    Net.Start();
                }, true, host && count >= 2);
                DrawButton(canvas, "방 나가기", 303, 516, 243, 56, Home);
            }
            else
            {
                DrawText(canvas, Net.IsFriendRoom ? "초대 코드로 방장을 찾고 있습니다…" : connectionPage == ScreenId.Online ? ServerAddress : JoinAddress, 303, 270, 590, 56, 22, Muted);
                DrawButton(canvas, "취소", 303, 507, 590, 55, Home);
            }
        }

        void GameHud(ISurface canvas)
        {
            RoundState s = Net.State;
            Fighter player = Net.Me;
            if (player == null)
                return;
            canvas.Image(0, 0, 1200, 720);
            bool outcome = s.Phase == Phase.MatchOver || s.Phase == Phase.RoundOver;
            if (Paused)
            {
                FillRect(canvas, 0, 0, 1200, 720, 0x091012, 212);
                DrawFrame(canvas, 376, 154, 448, 412, 0x101A1D, 246, Orange, true);
                DrawText(canvas, Net.Offline ? Loc.T("일시 정지", "PAUSED") : Loc.T("경기 메뉴", "MATCH MENU"), 396, 178, 408, 62, 40, White, true, 1);
                canvas.Line(430, 248, 770, 248, 0x324B48, 1);
                DrawText(canvas, Net.Offline ? Loc.T("Q 시각→화염 · E 청각→비행 · R 모두 회복", "Q Sight→Flame · E Hear→Flight · R Restore") : Loc.T("다른 참가자의 경기는 계속됩니다.", "The match continues for other players."), 396, 260, 408, 42, 15, Muted, false, 1);
                DrawButton(canvas, Loc.T("계속하기", "Resume"), 416, 326, 368, 56, Esc, true);
                DrawButton(canvas, Loc.T("설정", "Settings"), 416, 396, 368, 50, delegate { OptionsOpen = true; });
                DrawButton(canvas, Loc.T("메인으로", "Main Menu"), 416, 460, 368, 50, Home);
                return;
            }

            if (s.AwaitingRelic)
            {
                DrawRelicOverlay(canvas, s, player);
                return;
            }

            if (outcome)
            {
                FillRect(canvas, 0, 0, 1200, 720, 0x101915, 205);
                if(s.Lesson==Lesson.PressureResult)
                {
                    FillRect(canvas,255,154,690,412,Ink,248);
                    DrawText(canvas,"수련장  /  돌진 대처",302,190,580,44,20,Muted,true);
                    DrawText(canvas,s.Winner==0 ? "돌진 격파" : s.Winner<0 ? "무승부" : "다시 일어서기",300,249,610,84,46,s.Winner==0 ? 0xF3C58F : White,true);
                    DrawText(canvas,"내 남은 체력  "+player.Hp+"     상대 체력  "+s.Fighters[1].Hp+"     화염 적중  "+(player.Stats.Contacts[1]+player.Stats.Contacts[2]+player.Stats.Contacts[3]),303,350,590,57,20,White);
                    DrawButton(canvas,"다시 대련",303,459,212,55,PressureDrill);
                    DrawButton(canvas,"종루 1대1 결투",531,459,361,55,BellDuel,true);
                    return;
                }
                if(s.Lesson==Lesson.ReflectionComplete)
                {
                    FillRect(canvas,255,154,690,412,Ink,248);
                    DrawText(canvas,"낙조의 종루  /  반사 연습",303,192,580,42,18,Muted,true);
                    DrawText(canvas,"반사탄 적중",300,254,610,83,47,0xA1E9D3,true);
                    DrawText(canvas,"청각을 걸고 받아친 화염탄이 상대에게 돌아갔습니다.",302,352,580,57,20,White);
                    DrawButton(canvas,"다시 연습",303,459,212,55,ReturnDrill);
                    DrawButton(canvas,"종루 1대1 결투",531,459,361,55,BellDuel,true);
                    return;
                }
                if (s.Lesson == Lesson.Complete)
                {
                    FillRect(canvas, 255, 154, 690, 412, Ink, 248);
                    Logo(canvas, 299, 193);
                    DrawText(canvas, "감각 훈련", 343, 178, 460, 58, 21, Muted, true);
                    DrawText(canvas, "이중 차단 일격 성공", 300, 255, 605, 87, 45, White, true);
                    DrawText(canvas, "잔상으로 위치를 잡고 검을 받아친 뒤, 기억해 둔 자리에서 일격을 맞혔습니다.", 303, 353, 585, 63, 18, White);
                    DrawButton(canvas, "메인으로", 303, 459, 190, 55, Home);
                    DrawButton(canvas, "시련의 종루 시작", 509, 459, 383, 55, GauntletRun, true);
                    return;
                }
                if (s.Phase == Phase.MatchOver)
                {
                    MatchResults(canvas, s, player);
                    return;
                }
                string label = s.Winner < 0 ? "무승부" : (s.Winner == player.Id ? "승리" : Room.Names[s.Winner] + " 승리");
                DrawText(canvas, "라운드 결과", 300, 143, 600, 42, 20, Muted, false, 1);
                DrawText(canvas, label, 180, 187, 840, 98, 65, White, true, 1);
                string reason = s.ByGoal ? (s.Rule==Rule.Courier ? "공명핵을 반출했습니다." : "중앙을 3초 지켰습니다.") : "마지막까지 살아남았습니다.";
                if (s.Winner < 0)
                    reason = Array.TrueForAll(s.Fighters, f => f == null || !f.Alive) ? "동시에 쓰러졌습니다." : "제한 시간이 끝났습니다.";
                DrawText(canvas, reason, 200, 296, 800, 42, 21, White, false, 1);
                Scores(canvas, s, 458, 362, player.Id);
                DrawText(canvas, "다음 라운드  " + Math.Max(1, (int)Math.Ceiling(s.Until - s.Time)), 330, 459, 540, 49, 22, Muted, false, 1);
                return;
            }

            if (s.Phase == Phase.Playing && Net.Local.Sight == 3 && player.Alive)
            {
                DrawBlackoutHud(canvas, s, player);
                return;
            }
            int sec = Math.Max(0, (int)Math.Ceiling(s.Until - s.Time));
            if (s.Phase == Phase.Playing && player.Alive && Net.Local.Sight < 2)
                DrawWorldOverlay(canvas, s, player);
            if(s.Rule==Rule.Survival && s.Lesson==Lesson.None) FieldHud(canvas,s,player,sec);
            else if (s.Rule == Rule.Gauntlet || s.Rule == Rule.Endless)
            {
                DrawCampaignHeader(canvas, s, player, sec);
            }
            else if(s.Lesson==Lesson.None && s.Rule==Rule.Duel)
            {
                FillRect(canvas,425,18,350,44,0x142329,214);
                Scores(canvas,s,439,19,player.Id);
                DrawText(canvas,sec+"초",688,21,70,36,17,Orange,true,2);
                if(s.Phase==Phase.Playing && s.Time>=s.ObjectiveOpens && s.Controller<0)
                    DrawText(canvas,"중앙 점거 개방",471,65,258,29,15,White,true,1);
            }
            else if (s.Lesson == Lesson.None)
            {
                FillRect(canvas, 24, 19, 306, 51, Ink, 222);
                Scores(canvas, s, 39, 24, player.Id);
                FillRect(canvas, 874, 19, 302, 51, Ink, 222);
                DrawText(canvas, "라운드 " + s.Round, 888, 21, 157, 46, 18, White, true);
                DrawText(canvas, sec.ToString() + "초", 1050, 21, 108, 46, 20, Orange, true, 2);
            }
            else if (s.Phase == Phase.Playing)
                TrainingHud(canvas, s.Lesson);
            if (s.Phase == Phase.Ready)
            {
                DrawFrame(canvas, 330, 228, 540, 224, 0x0E181B, 240, Orange, true);
                FillRect(canvas, 330, 228, 540, 3, Orange);
                string readyTitle = (s.Rule == Rule.Gauntlet || s.Rule == Rule.Endless) ? s.StageTitle : s.Lesson == Lesson.None ? Challenge.RuleName(s.Rule) : s.Lesson==Lesson.Pressure ? "돌진 대처" : s.Lesson==Lesson.Reflection ? "역풍 반사" : s.Lesson==Lesson.PowerLab ? "능력 연습장" : "감각 훈련";
                string readySub = (s.Rule == Rule.Gauntlet || s.Rule == Rule.Endless) ? s.StageSubtitle : s.Rule==Rule.Survival ? "체력 200  ·  T로 물자 획득  ·  마지막 생존자 승리" : s.Lesson == Lesson.None ? (s.Rule==Rule.Courier ? "중앙의 핵을 "+(s.Gate+1)+"번 반출구로 옮기세요." : s.Rule==Rule.Duel ? "상대를 먼저 쓰러뜨리세요" : "3초 점거 또는 마지막 생존")+"   ·   "+s.TargetScore+"점 선승" : s.Lesson==Lesson.Pressure ? "검을 들고 다가오는 상대를 쓰러뜨리세요." : s.Lesson==Lesson.Reflection ? "E 두 번  ·  검 1  ·  닿기 직전 우클릭" : s.Lesson==Lesson.PowerLab ? "화염 C   ·   비행 X   ·   감각 회복 R" : "잔상 읽기  ·  검 받아치기  ·  이중 차단";
                DrawText(canvas, readyTitle, 350, 250, 500, 56, 28, White, true, 1);
                canvas.Line(420, 314, 780, 314, 0x35504D, 1);
                DrawText(canvas, readySub, 350, 324, 500, 50, 15, Muted, false, 1);
                DrawText(canvas, Math.Max(1, sec).ToString(), 350, 382, 500, 54, 38, Orange, true, 1);
            }
            else if (!player.Alive)
            {
                if (Spectating)
                {
                    Fighter target = s.Fighters[watched];
                    FillRect(canvas,338,590,524,105,Ink,236);
                    DrawText(canvas,Room.Names[watched]+" 관전    ·    시각 "+target.Sight+"단    청각 "+target.Ear+"단",348,594,504,42,20,White,true,1);
                    DrawButton(canvas,"다음 생존자",357,644,233,40,NextViewer);
                    DrawButton(canvas,"관전 종료",609,644,233,40,delegate { SelectViewer(-1); });
                }
                else
                {
                    FillRect(canvas,405,278,390,169,Ink,232);
                    DrawText(canvas,"이번 라운드 탈락",415,285,370,49,27,White,true,1);
                    DrawText(canvas,s.Rule==Rule.Survival ? "남은 생존자들의 경기를 관전할 수 있습니다." : "다음 라운드에서 다시 시작합니다.",415,333,370,35,16,Muted,false,1);
                    DrawButton(canvas,"생존자 관전",460,381,280,48,NextViewer,true);
                }
                return;
            }
            else
            {
                // 저체력 심장박동 진홍 비네트 경고
                DrawLowHpVignette(canvas, player);

                if (Net.Local.Sight < 2)
                    DrawDynamicReticle(canvas, s, player);

                if (s.Rule != Rule.Courier && s.Controller >= 0 && (s.Controller == player.Id || Net.Local.Sight == 0))
                {
                    FillRect(canvas, 480, 93, 240, 43, Ink, 208);
                    DrawText(canvas, s.Controller == player.Id ? "중앙 점거 중" : Room.Names[s.Controller] + " 점거 중", 486, 94, 226, 31, 15, White, true, 1);
                    FillRect(canvas, 491, 128, 217, 3, Edge);
                    FillRect(canvas, 491, 128, 217 * Room.Clamp(s.Control / 3, 0, 1), 3, Orange);
                }
                if (s.Rule == Rule.Courier)
                {
                    string objective = "공명핵 반출구  0"+(s.Gate+1);
                    if (s.Carrier==player.Id) objective="핵 운반 중   →   0"+(s.Gate+1)+"번 반출구";
                    else if (s.Controller==player.Id) objective="핵 확보 중";
                    FillRect(canvas,443,86,314,40,Ink,209);
                    DrawText(canvas,objective,450,87,300,37,17,White,true,1);
                    if (s.Carrier == player.Id && Net.Local.Sight == 0)
                    {
                        Point2 gate = Venue.Gate(s.Gate);
                        float dx = gate.X - player.X, dz = gate.Z - player.Z;
                        float angle = Room.Wrap(Room.Angle(dx, dz) - Net.Local.Yaw);
                        string bearing = Math.Abs(angle) < .30f ? "정면" : Math.Abs(angle) > 2.52f ? "뒤쪽" : angle < 0 ? "왼쪽" : "오른쪽";
                        FillRect(canvas,504,126,192,28,Ink,205);
                        DrawText(canvas,bearing+"   ·   "+Math.Ceiling(Room.Len(dx,dz))+" m",508,124,184,30,15,0xFFDB93,true,1);
                    }
                    else if (s.Controller == player.Id)
                        FillRect(canvas,445,124,310*Room.Clamp(s.Control/.65f,0,1),3,Orange);
                }
                if (Captions) Caption(canvas,s,player);
                if(s.Rule!=Rule.Survival && s.Rule!=Rule.Duel && s.Rule!=Rule.Gauntlet && s.Rule!=Rule.Endless && s.Time<s.ObjectiveOpens){FillRect(canvas,474,143,252,35,Ink,221);DrawText(canvas,"목표 개방까지 "+Math.Ceiling(s.ObjectiveOpens-s.Time)+"초",477,143,246,35,16,Muted,true,1);}

                if (s.Time - player.LastHit < .22f)
                {
                    int alpha = (int)(190 * (1 - (s.Time - player.LastHit) / .22f));
                    FillRect(canvas, 0, 0, 1200, 10, 0xD94532, alpha);
                    FillRect(canvas, 0, 710, 1200, 10, 0xD94532, alpha);
                    FillRect(canvas, 0, 10, 10, 700, 0xD94532, alpha * 2 / 3);
                    FillRect(canvas, 1190, 10, 10, 700, 0xD94532, alpha * 2 / 3);
                }
                if (Net.Local.Sight < 2 && s.Time - player.LastContact < .19f)
                {
                    float hf = 1f - (s.Time - player.LastContact) / .19f;
                    // 적중 백열 히트플래시 + 선명한 X자 히트마커
                    if (hf > .45f)
                        FillRect(canvas, 0, 0, 1200, 720, 0xFFF2D6, (int)((hf - .45f) * 44));
                    for (int i = 0; i < 4; i++)
                    {
                        int sx = (i & 1) == 0 ? -1 : 1, sy = i < 2 ? -1 : 1;
                        canvas.Line(600 + 7 * sx, 360 + 7 * sy, 600 + 16 * sx, 360 + 16 * sy, hf > .55f ? 0xFFF3B8 : Orange, 2.8f);
                    }
                }
                if (s.Time - player.LastParry < .55f)
                {
                    bool returned=false;
                    foreach(var e in s.Events)
                        if(e.Kind==SoundKind.WindReturn && e.Actor==player.Id && s.Time-e.Time<.55f) returned=true;
                    if(returned) FillRect(canvas,532,396,136,34,0x142A30,224);
                    DrawText(canvas,returned ? Loc.T("역풍 반사!", "WIND RETURN!") : Loc.T("받아치기 성공  ·  좌클릭 반격", "PERFECT PARRY  ·  LMB RIPOSTE"),385,397,430,32,19,returned ? 0xBAF4E7 : White,true,1);
                }
                else
                {
                    // 잔상 회피(완벽 회피) 성공 콜아웃
                    foreach (var e in s.Events)
                        if (e.Kind == SoundKind.PerfectDodge && e.Actor == player.Id && s.Time - e.Time < .62f)
                        {
                            FillRect(canvas, 444, 396, 312, 34, 0x102830, 224);
                            DrawText(canvas, Loc.T("잔상 회피!  ·  반격 강화", "PHANTOM DODGE!  ·  COUNTER UP"), 450, 397, 300, 32, 18, 0x7CF5FF, true, 1);
                            break;
                        }
                }
                if (s.Time - player.LastReturnHit < 1.35f)
                {
                    DrawFrame(canvas, 336, 198, 528, 42, 0x0E2326, 236, 0x7CF7E8, true);
                    DrawText(canvas, Loc.T("✦ 역풍 반사 직격!  +750 · 전 스킬 초기화 · 궁극기 +25% · HP +18", "✦ WIND RETURN HIT!  +750 · ALL RESET · ULT +25% · HP +18"), 344, 199, 512, 40, 14, 0xBAF8EE, true, 1);
                }
                if (s.StyleMeter > 1 && s.Lesson == Lesson.None)
                    DrawStyleMeter(canvas, s);
                if (s.StageBannerUntil > s.Time && s.Phase == Phase.Playing)
                {
                    // 프롬소프트/세키로 스타일 시네마틱 관문 리본 배너
                    float fade = Room.Clamp((s.StageBannerUntil - s.Time) / .8f, 0, 1);
                    int bgA = (int)(178 * fade), lineA = (int)(225 * fade);
                    FillRect(canvas, 250, 114, 700, 74, 0x0A1215, bgA);
                    FillRect(canvas, 240, 114, 720, 1.5f, Gold, lineA);
                    FillRect(canvas, 240, 188, 720, 1.5f, Gold, lineA);
                    FillRect(canvas, 560, 112, 80, 3, Orange, lineA);
                    DrawText(canvas, s.StageTitle, 260, 119, 680, 36, 22, White, true, 1);
                    DrawText(canvas, s.StageSubtitle, 260, 155, 680, 28, 14, 0xF3C88B, false, 1);
                }
            }

            // 모든 전장에서 오버워치식 4.0 통합 하단 HUD 사용
            CourtLoadout(canvas, s, player);
            if (s.Rule == Rule.Survival && MapHeld && player.Alive && s.Phase == Phase.Playing && Net.Local.Sight == 0)
                FieldMap(canvas, s, player);
        }

        // 시각 3단(완전 암전)일 때의 감각 공명 & 360도 동심원 음파 레이더 HUD
        void DrawBlackoutHud(ISurface c, RoundState s, Fighter p)
        {
            // 청각 0단(공간 음향 활성)일 때 360도 동심원 음파 레이더 + 정밀 소리 파동 표시
            if (Net.Local.Ear == 0)
            {
                const float cx = 600, cy = 352;
                // 은은한 3겹 동심원 레이더 링 (5m / 10m / 16m) 및 정면 조준선
                float[] radii = { 76, 152, 228 };
                for (int rIdx = 0; rIdx < radii.Length; rIdx++)
                {
                    float rad = radii[rIdx];
                    int segs = 28;
                    for (int k = 0; k < segs; k++)
                    {
                        float a0 = Room.Tau * k / segs, a1 = Room.Tau * (k + 1) / segs;
                        c.Line(cx + Room.Sin(a0) * rad, cy - Room.Cos(a0) * rad * .82f,
                               cx + Room.Sin(a1) * rad, cy - Room.Cos(a1) * rad * .82f, 0x1F3838, 1.2f);
                    }
                }
                c.Line(cx, cy - 236 * .82f, cx, cy - 16, 0x2F5955, 1.4f);
                c.Line(cx - 10, cy, cx + 10, cy, 0x4C8C84, 1.5f);
                c.Line(cx, cy - 10, cx, cy + 10, 0x4C8C84, 1.5f);

                foreach (var ev in s.Events)
                {
                    if (ev.Actor == p.Id) continue;
                    float age = s.Time - ev.Time;
                    if (age < 0 || age > .65f) continue;
                    float dx = ev.X - p.X, dz = ev.Z - p.Z, dist = Room.Len(dx, dz);
                    if (!Perception.Audible(0, ev.Kind, dist)) continue;
                    float rel = Room.Wrap(Room.Angle(dx, dz) - Net.Local.Yaw);
                    float normR = Room.Clamp(dist / 16f, .12f, 1.0f) * 228f;
                    float bx = cx + Room.Sin(rel) * normR;
                    float by = cy - Room.Cos(rel) * normR * .82f;
                    float fade = 1f - age / .65f;
                    bool danger = ev.Kind == SoundKind.FireCast || ev.Kind == SoundKind.Shot || ev.Kind == SoundKind.DrawBlade || ev.Kind == SoundKind.FlameSlash || ev.Kind == SoundKind.BossPulse;
                    int col = danger ? 0xFF7442 : 0x7CF2DE;
                    float ringR = 8f + 26f * (1f - fade);
                    int a = (int)(225 * fade);
                    FillRect(c, bx - 4, by - 4, 8, 8, col, a);
                    // 확장 음파 파문 사각형 아크
                    c.Line(bx - ringR, by, bx, by - ringR * .82f, col, 2.0f);
                    c.Line(bx, by - ringR * .82f, bx + ringR, by, col, 2.0f);
                    c.Line(bx + ringR, by, bx, by + ringR * .82f, col, 2.0f);
                    c.Line(bx, by + ringR * .82f, bx - ringR, by, col, 2.0f);
                }
            }

            // 암전 중 저체력 진홍 비네트 유지
            DrawLowHpVignette(c, p);

            float hpR = p.Hp / (float)Math.Max(1, p.MaxHp);
            int hpMain = hpR <= .35f ? 0xFF4545 : hpR <= .55f ? 0xF58A42 : 0x3ED49A;
            int hpBright = hpR <= .35f ? 0xFF948A : hpR <= .55f ? 0xFFCA85 : 0x8EF7C8;

            if (Net.Local.Ear == 3)
            {
                // 이중 차단(완전 암전 + 완전 무음): 극의 공명 완료 시에만 붉은 일섬 예고 + 하단 슬림 HP 표시
                if (p.SightPower == 3 && p.EarPower == 3 && !p.GambitSpent)
                {
                    DrawFrame(c, 435, 322, 330, 60, 0x1E0D10, 232, 0xFF6947, true);
                    DrawText(c, Loc.T("잔향의 일섬 준비 · 좌클릭", "ABSOLUTE SILENCE READY · LMB"), 445, 326, 310, 52, 19, 0xFFE3A8, true, 1);
                }
                else
                {
                    float prog = Room.Clamp(1 - Math.Max(p.SightAt - s.Time, p.EarAt - s.Time) / Math.Max(.05f, Powers.Attune(3, p)), 0, 1);
                    FillRect(c, 480, 622, 240, 4, 0x2A1F22, 190);
                    FillRect(c, 480, 622, 240 * prog, 4, 0xE6644B, 225);
                    DrawText(c, Loc.T("이중 차단 공명 중…   R 회복", "ATTUNING DOUBLE SILENCE…   R RESTORE"), 410, 630, 380, 22, 13, 0x9C8684, false, 1);
                }
                // 이중 차단 중에도 내 HP는 항상 파악 가능하도록 하단 미니 바이탈 표시
                DrawFrame(c, 460, 658, 280, 42, 0x110C0E, 218, hpMain, false);
                DrawText(c, "HP  " + p.Hp + " / " + p.MaxHp, 474, 660, 120, 20, 13, hpR <= .35f ? 0xFF7B73 : White, true);
                DrawVitalBar(c, 474, 682, 252, 10, hpR, hpTrail, hpMain, hpBright, 0xFFF2C8, 4);
                return;
            }

            // 시각 3단 단독 차단: 내 HP 대형 슬림 바 + 화염 준비 상태 & 회복 가이드
            bool hasBolt = false;
            foreach (var b in s.Flames)
                if (b.Owner == p.Id && b.Tier == 3 && !b.Returned) hasBolt = true;
            string status = hasBolt ? Loc.T("C  공중 기폭!", "C  AIRBURST!")
                : p.SightPower < 3 ? Loc.T("태양 폭발탄 예열 중…", "Attuning Solar Nova…")
                : p.FlameReady > s.Time ? Loc.T("재사용 ", "CD ") + (p.FlameReady - s.Time).ToString("0.0") + "s"
                : Loc.T("C  태양 폭발탄 준비됨", "C  SOLAR NOVA READY");
            DrawFrame(c, 370, 616, 460, 82, 0x130E0E, 232, Orange, true);
            DrawText(c, "HP  " + p.Hp + " / " + p.MaxHp, 388, 621, 150, 22, 15, hpR <= .35f ? 0xFF7B73 : White, true);
            DrawText(c, Loc.T("시각 3단 · ", "SIGHT 3 · ") + status, 540, 621, 272, 22, 14, Orange, true, 2);
            DrawVitalBar(c, 388, 646, 424, 14, hpR, hpTrail, hpMain, hpBright, 0xFFF2C8, 5);
            DrawText(c, Loc.T("Ctrl+Q 한 단계 회복  ·  R 전체 회복  ·  360° 음파 레이더 활성", "Ctrl+Q Step Back  ·  R Restore All  ·  360° Sonic Radar"), 388, 667, 424, 22, 12, Muted, false, 1);
        }

        // 3D 월드 투영: 적 머리 위 체력바·이름·화상 + 플로팅 데미지 숫자
        void DrawWorldOverlay(ISurface c, RoundState s, Fighter me)
        {
            foreach (var f in s.Fighters)
            {
                if (f == null || f.Id == me.Id || !f.Alive) continue;
                bool marked = f.MarkedUntil > s.Time;
                if (!marked && !Field.Clear(me.X, me.Altitude + 1.55f, me.Z, f.X, f.Altitude + 1.4f, f.Z, s.Site)) continue;
                float sx, sy, dist;
                if (!Scene.ProjectWorld(f.X, f.Altitude + (Campaign.IsBoss(f.Archetype) ? 2.55f : 2.22f), f.Z, out sx, out sy, out dist))
                    continue;
                if (dist > 34f) continue;

                // 적 공격 직전 세키로식 수축 패링 타이밍 링! (패링할 정확한 타이밍을 직관 시각화)
                if (f.Windup != Strike.None && f.StrikeAt > s.Time && f.StrikeAt - s.Time <= .38f)
                {
                    float cx2, cy2, cd2;
                    if (Scene.ProjectWorld(f.X, f.Altitude + 1.38f, f.Z, out cx2, out cy2, out cd2))
                    {
                        float frac = Room.Clamp((f.StrikeAt - s.Time) / .38f, 0, 1);
                        float rr = 14f + 34f * frac;
                        int pCol = frac < .42f ? 0xFF4F3B : 0xFFE38A;
                        c.Line(cx2, cy2 - rr, cx2 + rr, cy2, pCol, 2.4f);
                        c.Line(cx2 + rr, cy2, cx2, cy2 + rr, pCol, 2.4f);
                        c.Line(cx2, cy2 + rr, cx2 - rr, cy2, pCol, 2.4f);
                        c.Line(cx2 - rr, cy2, cx2, cy2 - rr, pCol, 2.4f);
                        if (frac < .55f)
                        {
                            FillRect(c, cx2 - 46, cy2 - rr - 20, 92, 18, 0x0A1012, 205);
                            DrawText(c, Loc.T("우클릭 패링!", "PARRY!"), cx2 - 46, cy2 - rr - 20, 92, 18, 12, pCol, true, 1);
                        }
                    }
                }
                // 패링 당해 경직(스턴) 상태 표시
                if (f.StunUntil > s.Time)
                    DrawText(c, Loc.T("★ 경직! 반격!", "★ STUNNED!"), sx - 58, sy - 42, 116, 18, 13, Gold, true, 1);
                // 잔향 표식(+35% 피해) 표시
                else if (marked)
                    DrawText(c, Loc.T("◈ 표식 +35%", "◈ MARKED +35%"), sx - 58, sy - 40, 116, 18, 12, Gold, true, 1);

                if (Campaign.IsBoss(f.Archetype)) continue; // 보스(염제/종지기)는 상단 대형 보스 바 사용

                float barW = Room.Clamp(116f - dist * 2.2f, 54f, 108f);
                float bx = sx - barW * .5f, by = sy - 16f;
                string label = string.IsNullOrEmpty(f.CallSign) ? Room.Names[f.Id % 3] : f.CallSign;
                DrawText(c, label, bx - 24, by - 20, barW + 48, 20, 12, White, true, 1);
                FillRect(c, bx - 1, by - 1, barW + 2, 9, 0x0A1214, 215);
                FillRect(c, bx, by, barW, 7, 0x2A3634, 220);
                int hpCol = f.BurnUntil > s.Time ? 0xFF8B47 : 0xE65E49;
                FillRect(c, bx, by, barW * Room.Clamp(f.Hp / (float)Math.Max(1, f.MaxHp), 0, 1), 7, hpCol, 245);
                if (f.Blocking || f.Poise < 99f)
                    FillRect(c, bx, by + 8, barW * Room.Clamp(f.Poise / 100f, 0, 1), 2, 0x8CE8D8, 220);
                if (f.BurnUntil > s.Time)
                    DrawText(c, Loc.T("화상", "BURN"), bx + barW + 4, by - 5, 42, 18, 11, 0xFF9E57, true);
            }

            // 플로팅 데미지 숫자
            foreach (var n in s.Notes)
            {
                if (n.IsStyle) continue;
                float age = s.Time - n.Time;
                if (age < 0 || age > .95f) continue;
                float sx, sy, dist;
                if (!Scene.ProjectWorld(n.X, n.Y + age * .95f, n.Z, out sx, out sy, out dist)) continue;
                float size = n.Value >= 55 ? 21 : 16;
                DrawText(c, n.Label, sx - 55, sy - 14, 110, 28, size, n.Color, true, 1);
            }
        }

        // 시련 캠페인 / 무한 웨이브 상단 헤더 & 세키로급 대형 보스 체력바
        void DrawCampaignHeader(ISurface c, RoundState s, Fighter me, int sec)
        {
            DrawFrame(c, 24, 18, 274, 54, 0x0E181C, 230, Orange, true);
            FillRect(c, 24, 18, 3, 54, Orange);
            string ascTag = s.Ascension > 0 ? Loc.T(" · 수라 " + s.Ascension, " · ASC " + s.Ascension) : "";
            string head = s.Rule == Rule.Gauntlet
                ? Loc.T("시련의 종루 · " + s.Stage + "/" + Campaign.TotalStages + "관문", "CAMPAIGN · " + s.Stage + "/" + Campaign.TotalStages) + ascTag
                : Loc.T("무한 잔향 · 제" + s.Stage + "웨이브", "ENDLESS · WAVE " + s.Stage) + ascTag;
            DrawText(c, head, 38, 21, 250, 26, 15, Orange, true);
            DrawText(c, canvasLabelVenue(s.Site), 38, 45, 250, 22, 13, Muted);

            int enemiesAlive = 0;
            Fighter boss = null;
            for (int i = 1; i <= 2; i++)
            {
                var f = s.Fighters[i];
                if (f != null && f.Alive)
                {
                    enemiesAlive++;
                    if (Campaign.IsBoss(f.Archetype)) boss = f;
                }
            }

            DrawFrame(c, 926, 18, 250, 54, 0x0E181C, 230, Gold, true);
            DrawText(c, Loc.T("점수  ", "SCORE ") + s.TotalScore, 942, 21, 150, 26, 16, White, true);
            DrawText(c, Loc.T("남은 적 " + enemiesAlive + "명", enemiesAlive + " FOES LEFT"), 942, 45, 136, 22, 13, Muted);
            DrawText(c, (sec / 60) + ":" + (sec % 60).ToString("00"), 1094, 23, 68, 42, 19, Gold, true, 2);

            // 프롬소프트/세키로 스타일 대형 보스 체력바 + 지연 피격 잔상 + 페이즈 다이아몬드 + 자세 바
            if (boss != null)
            {
                bool p2 = boss.BossPhase > 0;
                int bAccent = p2 ? 0xFF563B : Gold;
                DrawFrame(c, 316, 22, 568, 66, 0x130E16, 238, bAccent, true, p2 ? 0x7A2C2A : 0x5E4D36);
                string bTitle = boss.CallSign + (p2 ? Loc.T("  ·  제2위상 각성", "  ·  PHASE II") : "");
                DrawText(c, bTitle, 334, 25, 390, 24, 16, p2 ? 0xFF9A70 : 0xFFE6A8, true);
                DrawText(c, boss.Hp + " / " + boss.MaxHp, 740, 25, 126, 24, 15, White, true, 2);
                float bRatio = boss.Hp / (float)Math.Max(1, boss.MaxHp);
                DrawVitalBar(c, 334, 52, 532, 14, bRatio, bossHpTrail, p2 ? 0xE63935 : 0xD95938, p2 ? 0xFF8C7A : 0xFFA566, 0xFFF2C8, 8);
                // 50% 페이즈 전환 황금 다이아몬드 마커
                float mx = 334 + 266, my = 59;
                c.Line(mx, my - 8, mx + 6, my, Gold, 1.8f);
                c.Line(mx + 6, my, mx, my + 8, Gold, 1.8f);
                c.Line(mx, my + 8, mx - 6, my, Gold, 1.8f);
                c.Line(mx - 6, my, mx, my - 8, Gold, 1.8f);
                // 보스 자세(Poise) 슬림 바
                float bPoise = Room.Clamp(boss.Poise / 165f, 0, 1);
                FillRect(c, 334, 72, 532, 4, 0x1E262B, 220);
                FillRect(c, 334, 72, 532 * bPoise, 4, 0x8CE8D8, 225);
            }
        }

        static string canvasLabelVenue(int site)
        {
            return Venue.All[Math.Max(0, Math.Min(Venue.All.Length - 1, site))].Name;
        }

        // DMC/Ultrakill 스타일 우측 실시간 스타일 랭크 & 콜아웃 피드
        void DrawStyleMeter(ISurface c, RoundState s)
        {
            int grade = StyleRank.Grade(s.StyleMeter);
            int col = StyleRank.Colors[grade];
            bool popping = stylePopUntil > time;
            DrawFrame(c, 976, 94, 200, 92, 0x0E181C, 228, popping ? White : col, true);
            // 랭크 글자 전용 엠블럼 박스
            FillRect(c, 988, 104, 68, 56, col, popping ? 95 : 42);
            c.Line(988, 104, 1056, 104, col, 1.5f);
            c.Line(988, 160, 1056, 160, col, 1.5f);
            DrawText(c, StyleRank.Letters[grade], 986, 100, 72, 62, popping ? 50 : 44, popping ? White : col, true, 1);
            DrawText(c, StyleRank.Title(grade), 1066, 104, 100, 26, 17, White, true);
            DrawText(c, s.StyleCombo + " COMBO", 1066, 130, 100, 22, 13, col, true);
            // 게이지 바
            FillRect(c, 988, 170, 176, 6, 0x1B292D, 235);
            FillRect(c, 988, 170, 176 * StyleRank.Progress(s.StyleMeter), 6, col, 245);

            int shown = 0;
            for (int i = s.Notes.Count - 1; i >= 0 && shown < 4; i--)
            {
                var n = s.Notes[i];
                if (!n.IsStyle) continue;
                float y = 194 + shown * 27;
                FillRect(c, 976, y, 200, 24, 0x0D171A, 198);
                FillRect(c, 1173, y, 3, 24, n.Color, 230);
                DrawText(c, n.Label, 984, y, 182, 24, 13, n.Color, true, 2);
                shown++;
            }
        }

        // Hades 은혜 스타일 관문 / 웨이브 클리어 각인 3지선다 선택 UI
        void DrawRelicOverlay(ISurface c, RoundState s, Fighter p)
        {
            FillRect(c, 0, 0, 1200, 720, 0x080F12, 224);
            string cleared = s.Rule == Rule.Gauntlet
                ? Loc.T("제" + s.Stage + "관문 돌파!", "STAGE " + s.Stage + " CLEARED!")
                : Loc.T("제" + s.Stage + "웨이브 격파!", "WAVE " + s.Stage + " CLEARED!");
            c.Line(280, 62, 920, 62, Gold, 1.5f);
            DrawText(c, cleared, 200, 66, 800, 58, 44, 0xFFE29E, true, 1);
            DrawText(c, Loc.T("다음 전투에 가져갈 잔향의 각인을 하나 선택하세요  (클릭 또는 1 · 2 · 3 키)", "Choose 1 Relic for the next stage  (Click or Press 1 · 2 · 3)"), 200, 128, 800, 28, 16, Muted, false, 1);
            int healPct = s.Ascension >= 3 ? 30 : 45;
            DrawText(c, Loc.T("현재 체력 " + p.Hp + " / " + p.MaxHp + " (다음 관문 입장 시 +" + healPct + "% 회복)   ·   총점 " + s.TotalScore, "HP " + p.Hp + " / " + p.MaxHp + " (+" + healPct + "% heal next stage)   ·   Score " + s.TotalScore), 200, 158, 800, 26, 14, 0x9BDCD0, true, 1);

            for (int i = 0; i < 3; i++)
            {
                int id = s.RelicChoices[i];
                if (id < 0 || id >= Relics.Total) continue;
                int slot = i;
                float x = 104 + i * 340, y = 202, w = 312, h = 382;
                int accent = Relics.Colors[id];
                bool hover = pointerX >= x && pointerX <= x + w && pointerY >= y && pointerY <= y + h;
                DrawFrame(c, x, y, w, h, hover ? 0x1A2C2F : 0x111C20, 248, accent, true, hover ? accent : 0x304846);
                FillRect(c, x, y, w, 5, accent);
                // 상단 중앙 기하학 문양 엠블럼 메달
                FillRect(c, x + w * .5f - 34, y + 20, 68, 68, 0x0B1316, 230);
                DrawRelicSigil(c, id, x + w * .5f, y + 54, 27, accent);
                DrawKeycap(c, (i + 1).ToString(), x + 18, y + 20, 28, 24, accent, true);
                DrawText(c, RelicCategory(id), x + 22, y + 96, w - 44, 22, 12, accent, true, 1);
                DrawText(c, Relics.Name(id), x + 20, y + 118, w - 40, 38, 24, White, true, 1);
                c.Line(x + 28, y + 162, x + w - 28, y + 162, 0x324B48, 1);
                DrawText(c, Relics.Description(id), x + 24, y + 174, w - 48, 126, 15, 0xDCE6E0, false, 1);
                DrawButton(c, "[" + (i + 1) + "]  " + Loc.T("이 각인 선택", "SELECT RELIC"), x + 22, y + h - 64, w - 44, 46, delegate { PickRelic(slot); }, hover);
            }
        }
        static void PowerHint(ISurface c,float x,string key,int selected,int power,string[] names,float now,float ready,int color)
        {
            FillRect(c,x,565,235,57,Ink,215);
            string state=selected==0 ? "차단하면 해금" : power<selected ? "예열" : now<ready ? (ready-now).ToString("0.0")+"초" : "사용 가능";
            DrawText(c,key+"  "+names[Math.Max(1,selected)],x+10,566,150,29,16,selected==0?Muted:color,true);
            DrawText(c,state,x+134,566,94,29,13,Muted,false,2);
            DrawText(c,selected<3 ? "다음 "+(selected+1)+"단  "+names[selected+1] : "R  감각 회복",x+10,592,215,26,13,Muted);
        }

        void OptionRow(ISurface canvas, bool audio, string label, int value, float y)
        {
            DrawText(canvas, label, 313, y, 221, 48, 23, White, true);
            DrawButton(canvas, "−", 555, y, 65, 48, delegate { ChangeOption(audio, -1); }, false, value > (audio ? 0 : 1));
            DrawText(canvas, audio ? value * 10 + "%" : value.ToString(), 628, y, 164, 48, 23, Orange, true, 1);
            DrawButton(canvas, "+", 811, y, 73, 48, delegate { ChangeOption(audio, 1); }, false, value < 10);
            canvas.Line(314, y + 65, 884, y + 65, Edge, 1);
        }

        void TrainingHud(ISurface canvas, Lesson lesson)
        {
            string title, hint;
            if (lesson==Lesson.Pressure)
            {
                title="돌진 대처  ·  먼저 상대를 쓰러뜨리세요";
                hint="C로 밀어내고 F로 옆을 잡으세요. 바닥을 보고 C를 누르면 불꽃을 딛고 도약합니다.";
            }
            else if (lesson==Lesson.Reflection)
            {
                title="역풍 반사   ·   보낸 사람에게 돌려주기";
                hint="E를 두 번 눌러 청각 2단을 걸고 검(1)을 드세요. 상대를 겨눈 채 화염탄이 닿기 직전 우클릭하세요.";
            }
            else if (lesson == Lesson.PowerLab)
            {
                title="능력 연습장    ·    자유 연습";
                hint="Q·E 차단 올리기, Ctrl+Q/E(또는 Alt+Q/E) 한 단계 회복, R 전체 회복. Shift 질풍참 · C 업화 · X 도약 · V 충격파 · 우클릭 패링.";
            }
            else if (lesson == Lesson.Echo)
            {
                title = "1 / 3    잔상 읽기";
                hint = "상대를 정면에 두고 Q를 두 번 누르세요. 금속 바닥을 딛는 순간 윤곽이 떠오릅니다.";
            }
            else if (lesson == Lesson.Parry)
            {
                title = "2 / 3    검 받아치기";
                hint = "R로 감각을 회복하세요. 검(1)을 들고 상대를 향해, 검을 드는 소리 끝에 우클릭하세요.";
            }
            else
            {
                title = "3 / 3    이중 차단 일격";
                hint = "가까이서 상대를 조준하세요. Q와 E를 각각 3단까지 올리고 하나를 센 뒤 클릭하세요. 빗나가면 R로 회복해 다시 시도하세요.";
            }
            FillRect(canvas, 24, 19, 588, 112, Ink, 228);
            FillRect(canvas, 24, 19, 4, 112, Orange);
            DrawText(canvas, title, 43, 25, 547, 37, 19, White, true);
            DrawText(canvas, hint, 43, 60, 546, 62, 16, Muted);
        }

        static void ActionMeter(ISurface canvas, float x, string title, float now, float ready, float length)
        {
            FillRect(canvas, x, 652, 160, 45, Ink, 213);
            bool available = now >= ready;
            DrawText(canvas, title, x + 9, 652, 145, 31, 14, available ? White : Muted, true);
            FillRect(canvas, x + 10, 685, 140, 3, Edge);
            FillRect(canvas, x + 10, 685, 140 * Room.Clamp(1 - (ready - now) / length, 0, 1), 3, available ? 0xB7CCB7 : Orange);
        }

        void MatchResults(ISurface canvas, RoundState s, Fighter me)
        {
            if (balanceOpen) { BalancePanel(canvas,me.Stats,"이번 경기 · "+Room.Names[me.Id],false);return; }
            if (s.Rule == Rule.Gauntlet || s.Rule == Rule.Endless)
            {
                bool won = s.Winner == me.Id;
                DrawFrame(canvas, 180, 56, 840, 610, 0x101A1D, 250, won ? Gold : Orange, true);
                FillRect(canvas, 180, 56, 840, 4, won ? 0xFFE29E : Orange);
                DrawButton(canvas, Loc.T("감각 분석", "Sense Stats"), 802, 86, 176, 40, delegate { balanceOpen = true; });
                string modeSub = s.Rule == Rule.Gauntlet
                    ? Loc.T("시련의 종루  /  7관문 캠페인", "BELL TOWER  /  7-STAGE CAMPAIGN") + (s.Ascension > 0 ? Loc.T("  ·  수라 " + s.Ascension + "단", "  ·  ASCENSION " + s.Ascension) : "")
                    : Loc.T("무한 잔향  /  웨이브 도전", "ENDLESS ECHO  /  WAVE SURVIVAL");
                DrawText(canvas, modeSub, 224, 84, 560, 34, 17, Muted, true);
                string headline = s.Rule == Rule.Gauntlet
                    ? (won ? Loc.T("종루의 시련 정복!", "BELL TOWER CONQUERED!") : Loc.T("제" + s.Stage + "관문에서 쓰러짐", "FALLEN AT STAGE " + s.Stage))
                    : Loc.T("제" + s.Stage + "웨이브 도달", "REACHED WAVE " + s.Stage);
                DrawText(canvas, headline, 222, 120, 640, 72, 44, won ? 0xFFE29E : White, true);

                // 획득 잔향석 보상 배지
                FillRect(canvas, 224, 194, 754, 34, 0x162624, 240);
                FillRect(canvas, 224, 194, 4, 34, Gold);
                string rewardTxt = Loc.T("획득 잔향석  +" + s.ShardsAwarded + " ◆    (현재 보유  " + Profile.Shards + " ◆)",
                    "EARNED SHARDS  +" + s.ShardsAwarded + " ◆    (TOTAL  " + Profile.Shards + " ◆)");
                if (won && s.Rule == Rule.Gauntlet && Profile.MaxAscensionUnlocked > s.Ascension)
                    rewardTxt += Loc.T("   ·   수라 " + (s.Ascension + 1) + "단계 해금!", "   ·   ASCENSION " + (s.Ascension + 1) + " UNLOCKED!");
                DrawText(canvas, rewardTxt, 240, 194, 726, 34, 15, Gold, true);

                // 최고 스타일 랭크 뱃지
                int rankCol = StyleRank.Colors[s.BestRank];
                FillRect(canvas, 224, 240, 176, 150, Panel);
                FillRect(canvas, 224, 240, 176, 4, rankCol);
                DrawText(canvas, Loc.T("최고 스타일", "BEST STYLE"), 234, 250, 156, 24, 13, Muted, true, 1);
                DrawText(canvas, StyleRank.Letters[s.BestRank], 234, 272, 156, 74, 60, rankCol, true, 1);
                DrawText(canvas, StyleRank.Title(s.BestRank), 234, 352, 156, 26, 15, White, true, 1);

                // 핵심 수치 4칸
                string[] statNames = { Loc.T("최종 점수", "FINAL SCORE"), Loc.T("처치 수", "KILLS"), Loc.T("받아치기 / 잔상 회피", "PARRIES / DODGES"), Loc.T("가한 총 피해", "TOTAL DAMAGE") };
                string[] statVals = { s.TotalScore.ToString(), me.Knockouts.ToString(), me.Parries + "  /  " + me.PerfectDodges, me.Damage.ToString() };
                for (int i = 0; i < 4; i++)
                {
                    float sx = 418 + (i % 2) * 288, sy = 240 + (i / 2) * 78;
                    FillRect(canvas, sx, sy, 272, 70, Panel);
                    DrawText(canvas, statNames[i], sx + 16, sy + 7, 240, 22, 13, Muted, true);
                    DrawText(canvas, statVals[i], sx + 16, sy + 30, 240, 34, 24, i == 0 ? Orange : White, true);
                }

                // 획득 각인 목록
                DrawText(canvas, Loc.T("획득한 잔향의 각인 (" + Relics.Count(me) + "종)", "COLLECTED RELICS (" + Relics.Count(me) + ")"), 224, 404, 500, 28, 15, White, true);
                float rx = 224, ry = 438;
                bool anyRelic = false;
                for (int i = 0; i < Relics.Total; i++)
                {
                    if ((me.Relics & (1 << i)) == 0) continue;
                    anyRelic = true;
                    if (rx > 860) { rx = 224; ry += 44; }
                    FillRect(canvas, rx, ry, 120, 38, Panel);
                    FillRect(canvas, rx, ry, 120, 3, Relics.Colors[i]);
                    DrawText(canvas, Relics.Name(i), rx + 6, ry + 3, 108, 32, 13, Relics.Colors[i], true, 1);
                    rx += 128;
                }
                if (!anyRelic)
                    DrawText(canvas, Loc.T("관문을 돌파하면 잔향의 각인을 획득할 수 있습니다.", "Clear stages to draft powerful Relics."), 224, 442, 560, 32, 15, Muted);

                DrawButton(canvas, Loc.T("메인으로", "Home"), 224, 578, 168, 54, Home);
                DrawButton(canvas, Loc.T("잔향의 서고 (강화)", "Sanctum (Upgrade)"), 404, 578, 226, 54, delegate { Home(); Screen = ScreenId.Sanctum; });
                DrawButton(canvas, Loc.T("다시 도전", "Play Again"), 642, 578, 336, 54, s.Rule == Rule.Gauntlet ? (Action)GauntletRun : (Action)EndlessRun, true);
                return;
            }
            FillRect(canvas, 190, 64, 820, 594, Ink, 248);
            DrawButton(canvas,"이번 경기 분석",774,95,193,43,delegate { balanceOpen=true; });
            FillRect(canvas, 190, 64, 820, 4, s.Winner<0 ? Edge : Room.Colors[s.Winner]);
            DrawText(canvas, s.Rule==Rule.Survival ? (Array.FindAll(s.Fighters,f=>f!=null && f.Alive).Length>1 ? "서바이벌 종료   /   시간 종료 · 잔여 체력 판정" : "서바이벌 종료   /   생존 결과") : "최종 결과    /    " + s.Round + "라운드", 232, 94, 600, 43, 18, Muted, true);
            DrawText(canvas, s.Winner<0 ? "무승부" : s.Winner == me.Id ? "승리" : Room.Names[s.Winner] + " 승리", 229, 133, 700, 85, 56, White, true);
            string[] labels = { "참가자", s.Rule==Rule.Survival ? "남은 체력" : "득점", "처치", "가한 피해", "받아치기", s.Rule==Rule.Survival ? "수집 물자" : s.Rule==Rule.Courier ? "핵 반출" : "단독 점거" };
            int[] columns = { 242, 453, 545, 634, 755, 861 };
            for (int i = 0; i < labels.Length; i++)
                DrawText(canvas, labels[i], columns[i], 236, 108, 34, 15, Muted, true);
            int row = 0, ready = 0;
            foreach (var f in s.Fighters)
                if (f != null)
                {
                    float y = 276 + row++ * 53;
                    FillRect(canvas, 231, y, 736, 49, f.Id == me.Id ? 0x36443F : Panel);
                    FillRect(canvas, 231, y, 4, 49, Room.Colors[f.Id]);
                    string[] values = { Room.Names[f.Id] + (f.Bot ? "  ·  봇" : f.Id == me.Id ? "  ·  나" : ""),
                        (s.Rule==Rule.Survival ? f.Hp : f.Score).ToString(), f.Knockouts.ToString(), f.Damage.ToString(), f.Parries.ToString(), s.Rule==Rule.Survival ? f.Finds.ToString() : s.Rule==Rule.Courier ? f.Deliveries.ToString() : f.HoldSeconds.ToString("0.0") + "초" };
                    for (int i = 0; i < values.Length; i++)
                        DrawText(canvas, values[i], columns[i], y, i == 0 ? 195 : 108, 49, 18, i == 1 ? Orange : White, i < 2);
                    if (f.RematchReady || f.Bot)
                        ready++;
                }
            string status = activeTrial>=0 && lastRecord!=null ? Challenge.All[activeTrial].Name+"   ·   "+Challenge.Medals[lastRecord.Medal]+"메달" : "경기 기록을 기록실에 남겼습니다.";
            DrawText(canvas, Net.Offline ? status : "재대결 준비  " + ready + " / " + s.Count + "     모두 준비하면 새 경기가 시작됩니다.", 233, 461, 735, 48, 16, Muted);
            DrawButton(canvas, "나가기", 232, 540, 173, 57, Home);
            if (Net.IsLeader)
                DrawButton(canvas, "대기실로", 417, 540, 170, 57, Net.ReturnToLobby);
            else if (activeTrial>=0)
                DrawButton(canvas, "다음 도전", 417, 540, 170, 57, delegate { StartTrial((activeTrial+1)%3); });
            DrawButton(canvas, Net.Offline ? "다시 대결" : Net.Local.Rematch ? "준비 취소" : "재대결 준비", 620, 540, 348, 57, Net.ToggleRematch, true);
        }

        static void Scores(ISurface canvas, RoundState s, float x, float y, int local)
        {
            int k = 0;
            foreach (var player in s.Fighters)
                if (player != null)
                {
                    float bx = x + 96 * k++;
                    FillRect(canvas, bx, y + 9, 5, 22, Room.Colors[player.Id]);
                    DrawText(canvas, (player.Id == local ? "나" : Room.Names[player.Id]) + " " + player.Score, bx + 12, y, 82, 40, 17, White, true);
                }
        }

        static void Gear(ISurface canvas, float x, string title, int level, int power)
        {
            FillRect(canvas, x, 626, 235, 71, Ink, 230);
            DrawText(canvas, title, x + 14, 631, 116, 34, 18, White, true);
            DrawText(canvas, level == 0 ? "정상" : power < level ? "예열 중" : level + "단", x + 119, 631, 100, 34, 15, level == 0 ? Muted : Orange, true, 2);
            for (int i = 0; i < 3; i++)
                FillRect(canvas, x + 15 + i * 70, 677, 60, 4, i < level ? Orange : Edge);
        }

        public void Dispose()
        {
            Book.Flush();
            Net.Dispose();
        }
    }
}
