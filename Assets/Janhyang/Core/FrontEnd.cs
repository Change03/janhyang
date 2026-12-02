using System;

namespace Janhyang
{
    public partial class Client
    {
        public readonly Career Book = new Career();
        public string ServerAddress = "", InviteCode = "", FriendInput = "";
        bool ownServer, balanceOpen, friendStats, guideOpen;
        int freeTarget=5;
        MatchRecord selectedAnalysis;
        public Action SavePreferences;
        public bool Captions, Steady, Music = true;
        public int FieldOfView = 82;
        public bool EditingText
        {
            get
            {
                return !OptionsOpen && (Screen == ScreenId.Join || Screen == ScreenId.Online);
            }
        }

        bool codeField, freePlay, focusOptions;
        int selectedSite, freeDifficulty = 1, activeTrial = -1, recordedMatch = -1, focusIndex = -1;
        float pointerX = -1, pointerY = -1;
        Rule freeRule;
        ScreenId connectionPage, focusScreen;
        MatchRecord lastRecord;
        public void Pointer(float x, float y)
        {
            pointerX = x;
            pointerY = y;
        }

        public void Navigate(int direction)
        {
            if (InGame || buttons.Count == 0)
                return;
            focusIndex = focusIndex < 0 ? (direction > 0 ? 0 : buttons.Count - 1) : (focusIndex + direction + buttons.Count) % buttons.Count;
            pointerX = pointerY = -1;
        }

        public void ClearInput()
        {
            if (Screen == ScreenId.Join)
                JoinAddress = "";
            else if (Screen==ScreenId.Online && !ownServer) FriendInput="";
            else if (codeField)
                InviteCode = "";
            else
                ServerAddress = "";
        }

        public void Preferences(bool captions, bool steady, bool music, int fov, bool english = false, bool showFps = false)
        {
            Captions = captions;
            Steady = steady;
            Music = music;
            FieldOfView = Math.Max(72, Math.Min(102, fov));
            Loc.English = english;
            ShowFps = showFps;
            Scene.Steady = steady;
            Scene.SetFov(FieldOfView);
        }

        void Changed()
        {
            Preferences(Captions, Steady, Music, FieldOfView, Loc.English, ShowFps);
            if (SavePreferences != null)
                SavePreferences();
        }

        void OpenLan()
        {
#if JANHYANG_WEB
            Net.Notice = Loc.T("브라우저 버전은 싱글플레이 전용입니다. 멀티플레이는 상단의 Windows 풀버전을 다운로드하세요!", "Browser build is singleplayer-only. Download the Windows build above for Multiplayer!");
            return;
#else
            Net.Notice = "";
            roomPage = 0;
            Net.Rooms.Search(Wire.Port);
            Screen = ScreenId.Join;
#endif
        }

        void OnlineStart(bool create)
        {
#if JANHYANG_WEB
            Net.Notice = Loc.T("브라우저 버전은 싱글플레이 전용입니다. 멀티플레이는 상단의 Windows 풀버전을 다운로드하세요!", "Browser build is singleplayer-only. Download the Windows build above for Multiplayer!");
            return;
#else
            activeTrial = recordedMatch = -1;
            if (!ownServer && create) Net.OpenFriends();
            else if (!ownServer) Net.JoinFriends(FriendInput);
            else Net.JoinOnline(ServerAddress, InviteCode, create);
            connectionPage = ScreenId.Online;
            if (Net.RoleNow==Role.Host) { Screen=ScreenId.Lobby;return; }
            if (Net.RoleNow == Role.Joining)
            {
                if (SavePreferences != null)
                    SavePreferences();
                Screen = ScreenId.Connecting;
            }
#endif
        }

        void StartTrial(int site)
        {
            selectedSite = activeTrial = site;
            var challenge = Challenge.All[site];
            Net.Practice(site, challenge.Rule, challenge.Difficulty);
            EnterArena();
        }

        public void GauntletRun()
        {
            activeTrial = -1;
            Net.StartGauntlet(Profile.SnapshotBonuses());
            EnterArena();
        }

        public void EndlessRun()
        {
            activeTrial = -1;
            Net.StartEndless(Venue.BellCourt, Profile.SnapshotBonuses());
            EnterArena();
        }

        bool FrontPage(ISurface c)
        {
            if (Screen != ScreenId.Home && Screen != ScreenId.Solo && Screen != ScreenId.Multiplayer && Screen != ScreenId.Records && Screen != ScreenId.Online && Screen != ScreenId.Sanctum && Screen != ScreenId.Achievements)
                return false;
            if (Screen == ScreenId.Home)
            {
                // 걸작 키아트 TitleArt.png를 메인 배경으로 전면 배치 + 부드러운 좌측 그라데이션 페이드
                c.Art(0, 0, 1200, 720);
                FillRect(c, 0, 0, 440, 720, 0x0A1315, 206);
                for (int s = 0; s < 16; s++)
                {
                    float t = 1f - (s + .5f) / 16f;
                    FillRect(c, 440 + s * 22, 0, 22, 720, 0x0A1315, (int)(206 * t * t));
                }
                FillRect(c, 0, 0, 1200, 64, 0x0B1517, 178);
                c.Line(0, 64, 1200, 64, 0x2F4442, 1);

                Logo(c, 48, 20);
                DrawText(c, "JANHYANG  4.1", 88, 15, 190, 34, 14, Muted, true);

                // 상단 잔향석 잔액 배지 & 한/영 실시간 언어 전환
                FillRect(c, 376, 14, 130, 36, 0x162422, 232);
                FillRect(c, 376, 14, 3, 36, Gold);
                DrawText(c, "◆  " + Profile.Shards, 386, 14, 114, 36, 15, Gold, true, 1);
                DrawButton(c, Loc.English ? "한국어" : "ENG", 516, 14, 124, 36, delegate
                {
                    Loc.English = !Loc.English;
                    Changed();
                });

                DrawButton(c, Loc.T("기록실", "Records"), 650, 14, 112, 36, delegate
                {
                    Screen = ScreenId.Records;
                });
                DrawButton(c, Loc.T("능력표", "Powers"), 772, 14, 112, 36, delegate
                {
                    guideOpen = true;
                });
                DrawButton(c, Loc.T("설정", "Settings"), 894, 14, 108, 36, delegate
                {
                    OptionsOpen = true;
                });
                DrawButton(c, Loc.T("조작법", "Controls"), 1012, 14, 136, 36, delegate
                {
                    Screen = ScreenId.Help;
                });

                // 좌측 히어로 타이틀 & 핵심 컨셉 후킹
                FillRect(c, 56, 118, 56, 4, Orange);
                DrawText(c, Loc.T("감각의 대가 · 1인칭 액션", "SACRIFICE YOUR SENSES · FPS ACTION"), 122, 105, 360, 28, 14, Orange, true);
                DrawText(c, Loc.T("잔향", "JANHYANG"), 46, 132, 480, 126, Loc.English ? 72 : 102, White, true);
                DrawText(c, Loc.T("시각을 바쳐 불꽃과 힘을,\n청각을 바쳐 날개와 속도를 깨우세요.", "Sacrifice Sight to unleash Flame & Fury.\nSacrifice Hearing to claim Flight & Speed."), 56, 268, 490, 76, Loc.English ? 19 : 22, White);
                DrawText(c, Loc.T("Q 시각 차단 → 화염·강화     ·     E 청각 차단 → 비행·가속", "Q Sacrifice Sight → Flame & Power   ·   E Mute → Flight & Speed"), 56, 344, 490, 28, 13, 0x9BDCD0, true);

                // 메인 플레이 계층 (7관문 캠페인 · 무한 웨이브 · 자유대전 · 멀티 · 훈련)
                string ascSuffix = Profile.SelectedAscension > 0 ? Loc.T(" · 수라 " + Profile.SelectedAscension, " · ASC " + Profile.SelectedAscension) : "";
                DrawButton(c, Loc.T("시련의 종루  ·  7관문 캠페인", "BELL TOWER  ·  7-STAGE CAMPAIGN") + ascSuffix, 56, 388, 404, 62, GauntletRun, true);
                DrawButton(c, Loc.T("무한 잔향  ·  웨이브 · 12종 각인", "ENDLESS ECHO  ·  WAVES & 12 RELICS"), 56, 460, 404, 52, EndlessRun);
                DrawButton(c, Loc.T("자유 대전 · 도전", "Custom & Trials"), 56, 522, 196, 48, delegate { Screen = ScreenId.Solo; });
#if JANHYANG_WEB
                string multiLabel = Loc.T("친구 대전 · Windows판", "Multiplayer · Win");
#else
                string multiLabel = Loc.T("친구와 대전", "Multiplayer");
#endif
                DrawButton(c, multiLabel, 264, 522, 196, 48, delegate
                {
                    Net.Notice = "";
                    Screen = ScreenId.Multiplayer;
                });
                DrawButton(c, Loc.T("감각 훈련", "Tutorial"), 56, 580, 128, 44, Train);
                DrawButton(c, Loc.T("능력 연습장", "Practice"), 194, 580, 132, 44, PowerLab);
                DrawButton(c, Loc.T("종료", "Quit"), 336, 580, 124, 44, delegate
                {
                    if (Exit != null)
                        Exit();
                });

                // 우측 하단 스팀 상용급 메타 성장 허브 카드 (잔향의 서고 · 도전과제 · 1대1 결투)
                DrawFrame(c, 704, 472, 448, 184, 0x0E191C, 238, Gold, true);
                FillRect(c, 704, 472, 4, 184, Gold);
                DrawText(c, Loc.T("잔향의 서고 & 여정", "SANCTUM"), 726, 482, 230, 34, 21, White, true);
                DrawText(c, "★ " + Profile.AchieveProgressCount() + " / " + PlayerProfile.AchieveCount + "   ·   ◆ " + Profile.Shards, 944, 486, 194, 26, 13, Gold, true, 2);
                c.Line(724, 514, 1134, 514, 0x2A3F3D, 1);
                string themeLine = Loc.T("검 테마: ", "Blade: ") + PlayerProfile.ThemeName(Profile.ActiveTheme) + "   ·   " + Loc.T("수라 ", "Ascension ") + Profile.SelectedAscension + "/" + PlayerProfile.MaxAscension;
                DrawText(c, themeLine, 726, 520, 412, 24, 14, 0x9BDCD0, true);
                string progressLine = Book.GauntletClears > 0 || Book.BestEndlessWave > 0
                    ? Loc.T("시련 " + Book.GauntletClears + "회 정복 · 무한 최고 " + Book.BestEndlessWave + "W · 잔향석으로 영구 강화",
                        Book.GauntletClears + " Clears · Best Endless W" + Book.BestEndlessWave + " · Permanent Upgrades")
                    : Loc.T("전투로 잔향석을 모아 서고에서 영구 강화와 검 테마를 해금하세요.",
                        "Earn Shards in combat to unlock permanent upgrades & blade skins.");
                DrawText(c, progressLine, 726, 546, 412, 28, 13, Muted);
                DrawButton(c, Loc.T("잔향의 서고", "Sanctum"), 724, 586, 152, 48, delegate { Screen = ScreenId.Sanctum; }, true);
                DrawButton(c, Loc.T("도전과제", "Achieve"), 884, 586, 122, 48, delegate { Screen = ScreenId.Achievements; });
                DrawButton(c, Loc.T("종루 1대1", "1v1 Duel"), 1014, 586, 122, 48, BellDuel);

                if (Net.Notice != "")
                    DrawText(c, Net.Notice, 56, 636, 560, 48, 16, Orange);
                return true;
            }

            c.Art(0, 0, 1200, 720);
            FillRect(c, 0, 0, 1200, 720, 0x081514, 212);
            string name = Screen == ScreenId.Solo ? Loc.T("자유 대전 · 도전", "Custom & Trials")
                : Screen == ScreenId.Records ? Loc.T("기록실", "Records")
                : Screen == ScreenId.Online ? Loc.T("코드 대전", "Online Room")
                : Screen == ScreenId.Sanctum ? Loc.T("잔향의 서고 · 영구 강화", "SANCTUM · PERMANENT UPGRADES")
                : Screen == ScreenId.Achievements ? Loc.T("도전과제 (16종)", "ACHIEVEMENTS (16)")
#if JANHYANG_WEB
                : Loc.T("친구 대전 · Windows판 전용", "Multiplayer · Windows Only");
#else
                : Loc.T("친구와 대전", "Multiplayer");
#endif
            Logo(c, 50, 40);
            DrawText(c, name, 91, 20, 760, 70, 34, White, true);
            DrawButton(c, Loc.T("돌아가기", "Back"), 1003, 32, 149, 42, Esc);
            c.Line(52, 93, 1150, 93, Edge, 1);
            if (Screen == ScreenId.Solo)
                SoloPage(c);
            else if (Screen == ScreenId.Records)
                RecordsPage(c);
            else if (Screen == ScreenId.Online)
                OnlinePage(c);
            else if (Screen == ScreenId.Sanctum)
                SanctumPage(c);
            else if (Screen == ScreenId.Achievements)
                AchievementsPage(c);
            else
            {
#if JANHYANG_WEB
                DrawFrame(c, 60, 106, 1080, 42, 0x241614, 240, Orange, true);
                FillRect(c, 60, 106, 4, 42, Orange);
                DrawText(c, Loc.T("브라우저(웹) 버전은 싱글플레이 전용입니다. 친구와의 LAN · 초대 코드 대전은 화면 상단의 'Windows 풀버전(멀티)'을 다운로드해 실행하세요.", "Browser build is singleplayer-only. Download 'Windows Full Build' at the top bar for LAN / Friend Code Multiplayer."), 78, 106, 1044, 42, 15, 0xFFD9C2, true);
                float cardY = 164;
#else
                float cardY = 151;
#endif
                DrawFrame(c, 60, cardY, 520, 405, Ink, 239, 0x83B9AA, true);
                DrawFrame(c, 604, cardY, 536, 405, Ink, 239, Orange, true);
                FillRect(c, 60, cardY, 520, 4, 0x83B9AA);
                FillRect(c, 604, cardY, 536, 4, Orange);
                DrawText(c, "같은 네트워크", 89, cardY + 34, 459, 60, 32, White, true);
                DrawText(c, "같은 Wi-Fi나 유선 LAN에서 최대 세 명이 겨룹니다. 한 명이 방을 열면 친구 화면에 대기실이 나타납니다.", 90, cardY + 114, 450, 95, 20, Muted);
#if JANHYANG_WEB
                DrawButton(c, "방 만들기 (Windows판)", 90, cardY + 286, 215, 58, Host, false);
                DrawButton(c, "방 찾기 (Windows판)", 318, cardY + 286, 229, 58, OpenLan, false);
                DrawText(c, "코드 대전", 636, cardY + 34, 456, 60, 32, White, true);
                DrawText(c, "각자 집에서 같은 방에 모이세요. 방을 만든 사람이 초대 코드를 복사해서 보내면 됩니다.", 636, cardY + 114, 460, 95, 20, Muted);
                DrawButton(c, "인터넷 친구 방 (Windows판 전용)", 636, cardY + 286, 472, 58, delegate
                {
                    Net.Notice = Loc.T("브라우저 버전은 싱글플레이 전용입니다. 멀티플레이는 상단의 'Windows 풀버전(멀티)'을 다운로드하세요!", "Browser build is singleplayer-only. Download the Windows build above for Multiplayer!");
                }, false);
#else
                DrawButton(c, "방 만들기", 90, cardY + 286, 215, 58, Host, true);
                DrawButton(c, "방 찾기", 318, cardY + 286, 229, 58, OpenLan);
                DrawText(c, "코드 대전", 636, cardY + 34, 456, 60, 32, White, true);
                DrawText(c, "각자 집에서 같은 방에 모이세요. 방을 만든 사람이 초대 코드를 복사해서 보내면 됩니다.", 636, cardY + 114, 460, 95, 20, Muted);
                DrawButton(c, "인터넷 친구 방", 636, cardY + 286, 472, 58, delegate
                {
                    Net.Notice = "";
                    ownServer=false;
                    codeField = false;
                    Screen = ScreenId.Online;
                });
#endif
                if (Net.Notice != "")
                    DrawText(c, Net.Notice, 65, 590, 1074, 55, 17, Orange);
            }

            return true;
        }

        void CourtLoadout(ISurface c, RoundState s, Fighter p)
        {
            const int dark = 0x0E181C, fire = 0xF59056, wind = 0x79E8D6;
            // 보유 각인 뱃지 표시 (체력 카드 바로 위 y=566)
            if (p.Relics != 0)
            {
                float rx = 20;
                for (int i = 0; i < Relics.Total; i++)
                {
                    if ((p.Relics & (1 << i)) == 0) continue;
                    FillRect(c, rx, 566, 54, 24, dark, 232);
                    FillRect(c, rx, 566, 54, 2, Relics.Colors[i]);
                    c.Line(rx, 590, rx + 54, 590, 0x263A38, 1);
                    DrawText(c, Relics.ShortName(i), rx + 2, 567, 50, 22, 12, Relics.Colors[i], true, 1);
                    rx += 58;
                    if (rx > 540) break;
                }
            }

            // 1) 좌측 하단 대형 바이탈리티 HUD (29pt HP + 18px 체력바 + 지연 피격 잔상 + 자세 바)
            float hpR = Room.Clamp(p.Hp / (float)Math.Max(1, p.MaxHp), 0, 1);
            bool critical = hpR <= .35f;
            int hpMain = critical ? 0xFF4545 : hpR <= .55f ? 0xF58A42 : 0x3ED49A;
            int hpBright = critical ? 0xFF968C : hpR <= .55f ? 0xFFCA85 : 0x8EF7C8;
            DrawFrame(c, 20, 598, 294, 98, dark, 236, hpMain, true, critical ? 0x8C2C2E : 0x2E4745);

            DrawText(c, "HP", 34, 608, 28, 24, 13, hpMain, true);
            DrawText(c, p.Hp.ToString(), 60, 600, 72, 38, 29, critical ? 0xFF7D75 : White, true);
            DrawText(c, "/ " + p.MaxHp, 120, 610, 62, 24, 14, Muted, true);
            if (critical)
            {
                FillRect(c, 178, 608, 44, 20, 0x7A1C20, 230);
                DrawText(c, Loc.T("위험!", "LOW!"), 178, 608, 44, 20, 11, 0xFFD2CE, true, 1);
            }

            string guard = p.Weapon == 2 ? Loc.T("3 산탄포", "3 Scatter")
                : p.Weapon == 1 ? (s.Rule == Rule.Survival ? Loc.T("2 정밀총", "2 Rifle") : Loc.T("2 단발총", "2 Pistol"))
                : p.UltUntil > s.Time ? Loc.T("잔향 해방!", "OVERDRIVE!")
                : p.CounterUntil > s.Time ? Loc.T("반격 장전!", "RIPOSTE!")
                : p.BrokenUntil > s.Time ? Loc.T("방어 붕괴!", "BROKEN!")
                : p.Combo > 0 && s.Time - p.LastBlade < 1.55f ? Loc.T("검 " + p.Combo + "연계", "COMBO " + p.Combo)
                : Loc.T("1 잔향검", "1 Blade");
            DrawText(c, guard, 184, 606, 118, 24, 13, p.UltUntil > s.Time || p.CounterUntil > s.Time ? Gold : White, true, 2);

            DrawVitalBar(c, 34, 642, 266, 18, hpR, hpTrail, hpMain, hpBright, 0xFFF2C8, 5);

            float maxPoise = Relics.Has(p, RelicId.IronPoise) ? 150f : 100f;
            float poiseR = Room.Clamp(p.Poise / maxPoise, 0, 1);
            DrawText(c, Loc.T("자세", "POISE"), 34, 668, 42, 20, 11, Muted, true);
            FillRect(c, 78, 675, 136, 6, 0x182529, 240);
            FillRect(c, 78, 675, 136 * poiseR, 6, p.BrokenUntil > s.Time ? 0xFF6B5E : wind, 235);
            DrawText(c, Loc.T("Space 2단점프", "Space 2xJump"), 216, 667, 86, 20, 11, Muted, false, 2);

            // 2) 서바이벌이 아닐 때: 오버워치식 하단 중앙 원형 궁극기 게이지 + 5개 액티브 스킬 바!
            if (s.Rule != Rule.Survival)
            {
                DrawUltimateDial(c, 324, 598, 102, 98, s, p);

                bool parryOn = p.GuardUntil > s.Time;
                bool dashReset = s.Time - p.LastDashReset < .85f;
                float flameCdMax = Powers.FireCooldown(p.SightPower, p);
                float wingCdMax = Powers.WingCooldown(p.EarPower, p);
                DrawSkillSlot(c, 436, 600, 64, 96, Loc.T("우클", "RMB"), Loc.T("패링", "Parry"), "◈", p.GuardReady - s.Time, Arena.GuardCooldown, 0x9AF7E8, parryOn);
                DrawSkillSlot(c, 508, 600, 64, 96, "SHIFT", Loc.T("질풍참", "Dash"), "»", p.DashReady - s.Time, Arena.DashCooldown, 0x6BE6FF, dashReset || p.DashUntil > s.Time);
                DrawSkillSlot(c, 580, 600, 64, 96, "C", Powers.FlameName(Net.Local.Sight).Length > 4 ? Loc.T("업화", "Flame") : Powers.FlameName(Net.Local.Sight), "✦", p.FlameReady - s.Time, flameCdMax, fire, p.LinkUntil > s.Time);
                DrawSkillSlot(c, 652, 600, 64, 96, "X", Loc.T("도약", "Wing"), "▲", p.WingReady - s.Time, wingCdMax, wind, p.WingTier > 0);
                DrawSkillSlot(c, 724, 600, 64, 96, "V", Loc.T("충격파", "Pulse"), "◎", p.PulseReady - s.Time, Arena.PulseCooldown, Gold, false);
            }

            if (p.EarPower >= 2 && (p.Weapon == 0 || p.WingTier >= 2))
            {
                DrawFrame(c, 926, 566, 254, 25, dark, 222, wind, false);
                string airHint = p.WingTier >= 2 && p.AirCutsLeft > 0 ? Loc.T("방향 + X  질풍 꺾기 ×", "Dir + X  Air Cut ×") + p.AirCutsLeft : Loc.T("우클릭  화염탄 강화 반사", "RMB  Deflect Fireball");
                DrawText(c, airHint, 932, 566, 240, 25, 13, wind, true, 2);
            }

            // 3) 우측 하단 컴팩트 감각 스탠스 카드 ([Q] 시각 / [E] 청각 — 실시간 진화 배지)
            string sightBuff = p.SightPower == 0 ? Loc.T("정상 시야", "Full Sight") : p.SightPower == 1 ? Loc.T("공격+25% · 분사", "DMG+25% · Jet") : p.SightPower == 2 ? Loc.T("공격+50% · 화염탄", "DMG+50% · Orb") : Loc.T("공격+85% · 태양탄", "DMG+85% · Nova");
            string earBuff = p.EarPower == 0 ? Loc.T("입체 음향", "3D Audio") : p.EarPower == 1 ? Loc.T("이속+13% · 도약", "SPD+13% · Leap") : p.EarPower == 2 ? Loc.T("이속+26% · 활공", "SPD+26% · Glide") : Loc.T("이속+39% · 비행", "SPD+39% · Fly");
            CourtSenseCompact(c, 800, "Q", Loc.T("시각", "SIGHT"), true, Net.Local.Sight, p.SightPower, p.SightAt - s.Time, Powers.Attune(Math.Max(1, Net.Local.Sight), p), fire, sightBuff);
            CourtSenseCompact(c, 994, "E", Loc.T("청각", "HEAR"), false, Net.Local.Ear, p.EarPower, p.EarAt - s.Time, Powers.Attune(Math.Max(1, Net.Local.Ear), p), wind, earBuff);
        }

        void CourtSenseCompact(ISurface c, float x, string senseKey, string senseName, bool isFlame, int stage, int active, float attuneLeft, float attuneMax, int color, string buffText)
        {
            const float y = 598, w = 186, h = 98;
            bool lit = stage > 0;
            DrawFrame(c, x, y, w, h, 0x0E181C, 236, lit ? color : 0x3D5452, true, lit ? color : 0x293E3D);

            // 좌측 기하학 엠블럼
            FillRect(c, x + 10, y + 12, 42, 46, 0x0A1215, 235);
            c.Line(x + 10, y + 12, x + 52, y + 12, lit ? color : 0x2F4442, 1.3f);
            if (isFlame) DrawEyeEmblem(c, x + 31, y + 35, 15, stage, color, time);
            else DrawWindEmblem(c, x + 31, y + 35, 15, stage, color, time);

            DrawKeycap(c, senseKey, x + 58, y + 12, 20, 20, color, lit);
            DrawText(c, senseName + " " + stage + Loc.T("단", ""), x + 82, y + 11, 96, 22, 14, White, true);

            // 3단 세그먼트
            for (int i = 0; i < 3; i++)
            {
                int segCol = i < stage ? (i < active ? color : 0xFFE6A8) : 0x263634;
                FillRect(c, x + 58 + 38 * i, y + 40, 32, 7, segCol, 245);
            }

            // 하단 패시브 효과 + 예열 바
            DrawText(c, buffText, x + 10, y + 65, w - 20, 20, 12, lit ? color : Muted, lit, 1);
            FillRect(c, x + 4, y + h - 5, w - 8, 4, 0x162225, 220);
            if (active < stage && attuneMax > .01f)
                FillRect(c, x + 4, y + h - 5, (w - 8) * Room.Clamp(1 - attuneLeft / attuneMax, 0, 1), 4, 0xFFE6A8, 250);
            else if (lit)
                FillRect(c, x + 4, y + h - 5, w - 8, 4, color, 235);
        }

        void SoloPage(ISurface c)
        {
            DrawButton(c, "도전", 55, 113, 144, 43, delegate
            {
                freePlay = false;
                selectedSite=Math.Min(selectedSite,Challenge.All.Length-1);
            }, !freePlay);
            DrawButton(c, "자유 대전", 209, 113, 155, 43, delegate
            {
                freePlay = true;
            }, freePlay);
            DrawButton(c,Loc.T("능력표", "Powers"),387,113,91,43,delegate {guideOpen=true;});
            DrawButton(c,Loc.T("능력 연습장", "Practice"),486,113,185,43,PowerLab);
            DrawButton(c,Loc.T("역풍 반사 연습", "Return Drill"),684,113,196,43,ReturnDrill);
            c.Image(55, 179, 616, 348);
            FillRect(c, 55, 465, 616, 62, 0x15211E, 222);
            DrawText(c, Venue.All[selectedSite].Name, 73, 470, 577, 47, 25, White, true);
            DrawText(c, Venue.All[selectedSite].Description, 57, 532, 606, 41, 18, Muted);
            for (int i = 0; i < (freePlay ? Venue.All.Length : Challenge.All.Length); i++)
            {
                int index = i;
                string text = freePlay ? Venue.All[i].Name : Challenge.All[i].Name + "    ·    " + Challenge.Medals[Book.Medals[i]];
                DrawButton(c, text, 702, 179 + i * (freePlay ? 40 : 58), 439, freePlay ? 35 : 48, delegate
                {
                    selectedSite = index;
                    if(freePlay) {if(index==Venue.Harbor) freeRule=Rule.Survival; else if(freeRule==Rule.Survival) freeRule=Rule.Control;}
                }, i == selectedSite);
            }

            if (freePlay)
            {
                DrawButton(c, Challenge.RuleName(freeRule) + "   ›", 702, 379, 439, 49, delegate
                {
                    freeRule = (Rule)(((int)freeRule+1)%4);
                    if(freeRule==Rule.Survival) selectedSite=Venue.Harbor;
                    else if(selectedSite==Venue.Harbor) selectedSite=Venue.BellCourt;
                });
                DrawButton(c, "봇 난이도    " + Challenge.Levels[freeDifficulty] + "   ›", 702, 439, 439, 49, delegate
                {
                    freeDifficulty = (freeDifficulty + 1) % Challenge.Levels.Length;
                });
                DrawButton(c,freeRule==Rule.Survival ? "단판 생존  ·  150초" : freeTarget+"점 선승   ›",702,497,439,45,delegate { freeTarget=freeTarget==7?3:freeTarget+2; },false,freeRule!=Rule.Survival);
            }
            else
            {
                var trial = Challenge.All[selectedSite];
                DrawText(c, Challenge.RuleName(trial.Rule) + "   ·   " + Challenge.Levels[trial.Difficulty], 703, 369, 437, 44, 21, White, true);
                DrawText(c, "금메달 조건", 703, 423, 435, 30, 15, Orange, true);
                DrawText(c, trial.Goal, 703, 455, 435, 61, 18, White);
            }

            DrawText(c, freePlay && freeRule==Rule.Survival ? "부두와 옥상의 물자를 확보하고 마지막까지 살아남으세요." : freePlay && freeRule==Rule.Duel ? "상대를 먼저 쓰러뜨리세요. 35초가 지나면 중앙 점거도 열립니다." : freePlay && freeRule == Rule.Courier || !freePlay && Challenge.All[selectedSite].Rule == Rule.Courier ? "중앙에서 핵을 집어 불이 켜진 반출구로 옮기세요." : "중앙을 혼자 3초 지키거나 마지막까지 살아남으세요.", 57, 588, 614, 56, 19, White);
            DrawButton(c, freePlay ? "자유 대전 시작" : "도전 시작", 702, 565, 439, 68, delegate
            {
                if (freePlay)
                    Practice();
                else
                    StartTrial(selectedSite);
            }, true);
        }

        void RecordsPage(ISurface c)
        {
            if (balanceOpen)
            {
                if (selectedAnalysis != null)
                    BalancePanel(c,selectedAnalysis.Stats,selectedAnalysis.Multiplayer ? "친구 대전 · 선택한 경기" : "혼자 플레이 · 선택한 경기",false);
                else
                    BalancePanel(c,friendStats ? Book.FriendStats : Book.AllStats,(friendStats ? "친구 대전 " + Book.FriendAnalyzed : "전체 " + Book.Analyzed) + "경기 합계",true);
                return;
            }
            string[] labels =
            {
                "전체 승리",
                "시련 클리어",
                "무한 최고 웨이브",
                "받아치기",
                "이중 차단 처치"
            };
            string[] values =
            {
                Book.Won + " / " + Book.Played,
                Book.GauntletClears + "회",
                Book.BestEndlessWave > 0 ? Book.BestEndlessWave + "W" : "—",
                Book.Parries.ToString(),
                Book.Bursts.ToString()
            };
            for (int i = 0; i < labels.Length; i++)
            {
                float x = 55 + 220 * i;
                FillRect(c, x, 122, 211, 92, Ink, 242);
                DrawText(c, labels[i], x + 14, 129, 185, 31, 16, Muted);
                DrawText(c, values[i], x + 14, 160, 185, 45, 27, White, true);
            }

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                DrawButton(c, Challenge.All[i].Name + "    ·    " + Challenge.Medals[Book.Medals[i]], 55 + i * 366, 236, 353, 53, delegate
                {
                    selectedSite = index;
                    freePlay = false;
                    Screen = ScreenId.Solo;
                });
            }

            DrawText(c, "최근 경기", 55, 310, 500, 52, 25, White, true);
            DrawButton(c, "감각 분석 · 누적", 918, 314, 226, 42, delegate { selectedAnalysis=null; balanceOpen=true; });
            if (Book.Recent.Count == 0)
                DrawText(c, "한 경기를 끝내면 전장과 결과가 여기에 남습니다.", 58, 386, 1040, 66, 20, Muted);
            for (int i = 0; i < Book.Recent.Count; i++)
            {
                var r = Book.Recent[i];
                float y = 370 + i * 44;
                FillRect(c, 56, y, 1090, 39, i % 2 == 0 ? Ink : Panel, 234);
                DrawText(c, r.Won ? "승리" : "패배", 74, y, 89, 39, 17, r.Won ? Orange : Muted, true);
                DrawText(c, r.Multiplayer ? "친구 대전" : r.Trial >= 0 ? Challenge.All[r.Trial].Name : "자유 대전", 180, y, 192, 39, 16, White);
                DrawText(c, Venue.All[r.Site].Name + "   /   " + Challenge.RuleName(r.Rule), 386, y, 453, 39, 16, White);
                DrawText(c, r.Score + "점    " + r.Knockouts + "처치", 827, y, 149, 39, 16, Muted, false, 2);
                if (r.Stats != null) DrawButton(c,"분석",1002,y+3,128,33,delegate { selectedAnalysis = r; balanceOpen = true; });
            }

            if (Book.SaveUnavailable)
                DrawText(c, "저장 장치를 사용할 수 없어 이번 기록을 메모리에 보관 중입니다.", 57, 648, 1080, 42, 16, Orange);
        }

        void PowerGuide(ISurface c)
        {
            c.Art(0,0,1200,720);
            FillRect(c,0,0,1200,720,0x0B1515,218);
            FillRect(c,87,57,1026,603,Ink,248);
            DrawText(c,"감각과 능력",121,79,732,68,38,White,true);
            DrawText(c,"Q   시각 차단  /  C   화염 · 공격 강화",122,164,470,48,22,Orange,true);
            DrawText(c,"E   청각 차단  /  X   비행 · 속도 강화",620,164,464,48,22,0x9DE1D3,true);
            string[] sight={"근시 · 공격 +25% · 검 화상 부여","잔상 · 공격 +50% · 화염 검기 발사","암전 · 공격 +85% · 강공격 방어파쇄"};
            string[] hear={"모노 · 이동 +13% · 점프력 상승","먹먹함 · 이동 +26% · 화염탄 역풍 반사","무음 · 이동 +39% · 공중꺾기 2회 · 천공보너스"};
            string[] wing={"질풍 도약 · 높이 솟아오름","질풍 활공 · 방향 + X 급선회","천공 자유 비행 · Space 상승 / Ctrl 하강"};
            for(int tier=1;tier<=3;tier++)
            {
                float y=228+90*(tier-1);
                FillRect(c,118,y,470,80,Panel); FillRect(c,611,y,466,80,Panel);
                DrawText(c,tier+"단  "+Powers.FlameNames[tier]+"   "+Powers.Range[tier].ToString("0.#")+"m · 피해 "+Powers.FireDamage[tier],134,y+6,437,35,20,White,true);
                DrawText(c,sight[tier-1],135,y+41,436,30,15,Muted);
                DrawText(c,tier+"단  "+wing[tier-1],627,y+6,439,35,19,White,true);
                DrawText(c,hear[tier-1]+"   /   "+Powers.AirTime[tier].ToString("0.##")+"초",628,y+41,436,30,15,Muted);
            }
            DrawText(c,"화염 1단은 상대를 밀고 바닥에 쏘면 불꽃 도약. 3단은 C 재입력 공중 기폭. 청각 2·3단은 비행 중 X로 급선회하고, 검 우클릭으로 화염탄을 역풍 반사합니다. 양쪽 3단 공명 시 잔향의 일섬(피해 135) 발동!",123,500,950,69,16,White);
            DrawText(c,"단계 예열 0.10 / 0.22 / 0.38초  ·  Ctrl+Q/E(또는 Alt+Q/E) 한 단계 회복  ·  R 전체 회복",123,585,690,43,15,Muted);
            DrawButton(c,"연습하기",730,580,152,48,delegate { guideOpen=false;PowerLab(); },true);
            DrawButton(c,"돌아가기",895,580,182,48,delegate {guideOpen=false;});
        }

        void BalancePanel(ISurface c,SenseStats stats,string subtitle,bool filters)
        {
            FillRect(c,128,100,944,515,Ink,251);
            FillRect(c,128,100,944,4,Orange);
            DrawText(c,"감각 분석",158,122,354,52,33,White,true);
            DrawText(c,subtitle,160,178,580,38,19,Muted);
            if (filters)
            {
                DrawButton(c,"전체",755,132,116,40,delegate { friendStats=false; },!friendStats);
                DrawButton(c,"친구 대전",880,132,158,40,delegate { friendStats=true; },friendStats);
            }
            int[] x={161,252,421,572,758,925};
            int[] widths={82,151,138,171,152,103};
            string[] headings={"단계","시각 유지","가한 피해","화염 명중 / 시전","청각 유지","공중 발동"};
            for (int i=0;i<x.Length;i++) DrawText(c,headings[i],x[i],236,widths[i],32,15,Muted,true);
            for (int i=0;i<4;i++)
            {
                float y=274+i*46;
                FillRect(c,153,y,886,42,i%2==0 ? Panel : 0x293A35);
                string[] values={i==0 ? "정상" : i+"단",stats.SightSeconds[i].ToString("0.0")+"초",stats.Damage[i].ToString(),i==0 ? "—" : stats.Contacts[i]+" / "+stats.Casts[i],stats.EarSeconds[i].ToString("0.0")+"초",i==0 ? "—" : stats.Flights[i].ToString()};
                for(int k=0;k<x.Length;k++) DrawText(c,values[k],x[k],y,widths[k],42,17,k==0 ? Orange : White,k==0);
            }
            DrawText(c,"화염 피해  "+stats.FireDamage+"      막기  "+stats.Blocks+"      방어 붕괴  "+stats.Breaks+"      반격 적중  "+stats.Counters,161,475,866,43,17,White,true);
            DrawText(c,"역풍 반사  "+stats.Returns+"     반사탄 적중  "+stats.ReturnHits+"     탄 상쇄  "+stats.Clashes+"     공중 기폭  "+stats.Airbursts,161,507,867,34,16,0x9DDBCD,true);
            DrawText(c,"벽차기 "+stats.WallKicks+"   공중 꺾기 적중 "+stats.WindHits+"   불꽃 도약 "+stats.FireJumps+"   검 → 화염 "+stats.Links,161,549,655,49,15,Muted);
            DrawButton(c,"닫기",866,537,170,47,delegate { balanceOpen=false; },true);
        }

        void OnlinePage(ISurface c)
        {
            FillRect(c, 190, 124, 820, 518, Ink, 246);
            if(!ownServer)
            {
                DrawText(c,"친구에게 초대 코드 보내기",232,150,738,54,28,White,true);
                DrawText(c,"방장이 게임을 켜 두면 친구 두 명까지 들어올 수 있습니다.",232,209,738,44,18,Muted);
                DrawButton(c,"새 방 만들기",231,267,738,57,delegate { OnlineStart(true); },true);
                DrawText(c,"친구에게 받은 코드",232,357,730,37,19,White,true);
                DrawButton(c,FriendInput.Length==0 ? "여기에 코드 붙여넣기  ·  Ctrl+V" : FriendInput,231,404,738,48,delegate{});
                DrawText(c,Net.Notice,231,461,738,50,16,Orange);
                DrawButton(c,"전용 서버 직접 접속",231,540,325,53,delegate { ownServer=true;codeField=false;Net.Notice=""; });
                DrawButton(c,"코드로 참가",575,540,394,53,delegate { OnlineStart(false); },true,FriendInvite.Valid(FriendInput));
                return;
            }
            DrawText(c, "전용 서버 주소", 231, 153, 700, 40, 20, White, true);
            DrawButton(c, ServerAddress == "" ? "서버 주소 입력" : ServerAddress, 231, 203, 738, 50, delegate
            {
                codeField = false;
            });
            if (!codeField)
                FillRect(c, 231, 251, 738, 2, Orange);
            DrawText(c, "서버 운영자가 알려 준 주소를 입력하거나 붙여넣으세요.", 232, 264, 738, 43, 16, Muted);
            DrawText(c, "초대 코드", 231, 325, 735, 38, 20, White, true);
            DrawButton(c, InviteCode == "" ? "여섯 자리 코드 입력" : InviteCode, 231, 373, 738, 50, delegate
            {
                codeField = true;
            });
            if (codeField)
                FillRect(c, 231, 421, 738, 2, Orange);
            DrawText(c, Net.Notice == "" ? "새 방을 만들면 대기실에서 초대 코드를 받을 수 있습니다." : Net.Notice, 232, 440, 736, 54, 16, Net.Notice == "" ? Muted : Orange);
            DrawButton(c, "새 방 만들기", 231, 534, 352, 61, delegate
            {
                OnlineStart(true);
            }, false, ServerAddress.Length > 0);
            DrawButton(c, "코드로 참가", 602, 534, 367, 61, delegate
            {
                OnlineStart(false);
            }, true, ServerAddress.Length > 0 && InviteCode.Length == 6);
        }

        void SanctumPage(ISurface c)
        {
            // 상단 좌측: 잔향석 보유량 패널
            DrawFrame(c, 52, 108, 300, 62, 0x0E181B, 246, Gold, true);
            FillRect(c, 52, 108, 4, 62, Gold);
            DrawText(c, Loc.T("보유 잔향석", "ECHO SHARDS"), 70, 112, 160, 22, 13, Muted, true);
            DrawText(c, "◆  " + Profile.Shards, 70, 132, 260, 34, 24, Gold, true);

            // 상단 우측: 수라 난이도 (Ascension 0~5) 선택기
            DrawFrame(c, 368, 108, 782, 62, 0x0E181B, 246, Orange, true);
            FillRect(c, 368, 108, 4, 62, Orange);
            DrawText(c, Loc.T("수라 난이도 (Ascension)", "ASCENSION LEVEL"), 386, 112, 240, 22, 13, Orange, true);
            string ascDesc = Profile.SelectedAscension == 0
                ? Loc.T("기본 시련 · 첫 클리어 시 수라 1단계 해금", "Standard Campaign · Clear once to unlock Ascension 1")
                : Loc.T("수라 " + Profile.SelectedAscension + "단 · 적 강화 & 보상 +" + (Profile.SelectedAscension * 25) + "% (최대 해금 " + Profile.MaxAscensionUnlocked + "단)",
                    "Ascension " + Profile.SelectedAscension + " · Stronger foes & +" + (Profile.SelectedAscension * 25) + "% Shards (Unlocked: " + Profile.MaxAscensionUnlocked + ")");
            DrawText(c, ascDesc, 386, 136, 515, 26, 14, White);
            DrawButton(c, "−", 914, 118, 52, 42, delegate
            {
                if (Profile.SelectedAscension > 0) { Profile.SelectedAscension--; Profile.Save(); }
            }, false, Profile.SelectedAscension > 0);
            DrawText(c, Profile.SelectedAscension + " / " + PlayerProfile.MaxAscension, 972, 118, 102, 42, 18, Orange, true, 1);
            DrawButton(c, "+", 1080, 118, 52, 42, delegate
            {
                if (Profile.SelectedAscension < Profile.MaxAscensionUnlocked) { Profile.SelectedAscension++; Profile.Save(); }
            }, false, Profile.SelectedAscension < Profile.MaxAscensionUnlocked);

            // 좌측: 영구 메타 업그레이드 6종 (2열 × 3행)
            DrawText(c, Loc.T("영구 강화 (시련 · 무한 적용)", "PERMANENT UPGRADES (CAMPAIGN & ENDLESS)"), 52, 182, 700, 26, 15, Muted, true);
            for (int i = 0; i < PlayerProfile.UpgradeCount; i++)
            {
                MetaUpgrade up = (MetaUpgrade)i;
                int col = i % 2, row = i / 2;
                float x = 52 + col * 366, y = 212 + row * 162, w = 352, h = 148;
                int lv = Profile.Levels[i], maxLv = PlayerProfile.MaxLevels[i];
                int cost = Profile.NextCost(up);
                bool maxed = lv >= maxLv;
                bool canBuy = !maxed && Profile.Shards >= cost;

                DrawFrame(c, x, y, w, h, 0x0F1A1D, 246, maxed ? Gold : canBuy ? Orange : 0x354B48, true);
                FillRect(c, x, y, w, 3, maxed ? Gold : canBuy ? Orange : Edge);
                DrawText(c, PlayerProfile.UpgradeName(up), x + 16, y + 10, 224, 28, 18, White, true);
                DrawText(c, "Lv " + lv + " / " + maxLv, x + 244, y + 12, 92, 24, 14, maxed ? Gold : Orange, true, 2);
                // 단계 막대
                float pipW = (w - 32 - (maxLv - 1) * 5) / maxLv;
                for (int k = 0; k < maxLv; k++)
                    FillRect(c, x + 16 + k * (pipW + 5), y + 40, pipW, 5, k < lv ? Gold : 0x243433);
                DrawText(c, PlayerProfile.UpgradeDesc(up), x + 16, y + 50, w - 32, 42, 13, Muted);
                string btnLabel = maxed ? Loc.T("최대 단계 달성", "MAXED OUT") : "◆ " + cost + "   " + Loc.T("강화", "UPGRADE");
                DrawButton(c, btnLabel, x + 16, y + 98, w - 32, 38, delegate
                {
                    if (Profile.BuyUpgrade(up)) Sound.PlayUi(1);
                }, canBuy, canBuy);
            }

            // 우측: 검날 테마 4종 (해금 및 장착)
            DrawText(c, Loc.T("검날 테마 (1인칭 외형)", "BLADE SKINS (1ST-PERSON)"), 790, 182, 360, 26, 15, Muted, true);
            int[] swatches = { 0xB4CDD0, 0xF06A3E, 0x5CC9B5, 0xC470FF };
            for (int t = 0; t < 4; t++)
            {
                BladeTheme theme = (BladeTheme)t;
                float x = 790, y = 212 + t * 121, w = 360, h = 109;
                bool unlocked = (Profile.UnlockedThemes & (1 << t)) != 0;
                bool equipped = Profile.ActiveTheme == theme;
                int cost = PlayerProfile.ThemeCosts[t];
                bool canAction = unlocked ? !equipped : Profile.Shards >= cost;

                DrawFrame(c, x, y, w, h, 0x0F1A1D, 246, equipped ? Gold : swatches[t], true);
                FillRect(c, x, y, 6, h, swatches[t]);
                DrawText(c, PlayerProfile.ThemeName(theme), x + 18, y + 12, 230, 28, 17, White, true);
                string tag = equipped ? Loc.T("장착 중", "EQUIPPED") : unlocked ? Loc.T("보유", "OWNED") : "◆ " + cost;
                DrawText(c, tag, x + 248, y + 14, 96, 24, 13, equipped ? Gold : unlocked ? 0x9BDCD0 : Muted, true, 2);
                string cond = t == 0 ? Loc.T("기본 지급 검날", "Default tempered steel")
                    : t == 1 ? Loc.T("시련 7관문 클리어 또는 ◆180 해금", "Clear Campaign or unlock for ◆180")
                    : t == 2 ? Loc.T("역풍 반사 적중 업적 또는 ◆220 해금", "Wind-Return achievement or ◆220")
                    : Loc.T("수라 난이도 클리어 또는 ◆400 해금", "Clear Ascension or unlock for ◆400");
                DrawText(c, cond, x + 18, y + 38, w - 32, 22, 12, Muted);
                string bTxt = equipped ? Loc.T("현재 장착 중", "ACTIVE") : unlocked ? Loc.T("장착하기", "EQUIP") : "◆ " + cost + "  " + Loc.T("해금", "UNLOCK");
                DrawButton(c, bTxt, x + 18, y + 65, w - 36, 34, delegate
                {
                    if (Profile.SelectOrBuyTheme(theme))
                    {
                        Scene.Theme = Profile.ActiveTheme;
                        Sound.PlayUi(1);
                    }
                }, !equipped && canAction, canAction);
            }
        }

        void AchievementsPage(ISurface c)
        {
            int done = Profile.AchieveProgressCount();
            DrawFrame(c, 52, 108, 1098, 52, 0x0E181B, 246, Gold, true);
            FillRect(c, 52, 108, 4, 52, Gold);
            DrawText(c, Loc.T("달성 현황   ★ " + done + " / " + PlayerProfile.AchieveCount, "PROGRESS   ★ " + done + " / " + PlayerProfile.AchieveCount), 72, 114, 300, 26, 18, Gold, true);
            DrawText(c, Loc.T("도전과제 1개 달성 시 잔향석 +35 ◆ 자동 지급 · 보유 ◆ " + Profile.Shards, "+35 ◆ Echo Shards per Achievement · Balance ◆ " + Profile.Shards), 650, 114, 480, 26, 14, Muted, false, 2);
            FillRect(c, 72, 145, 1058, 6, 0x1D2D2B);
            FillRect(c, 72, 145, 1058 * (done / (float)PlayerProfile.AchieveCount), 6, Gold);

            for (int i = 0; i < PlayerProfile.AchieveCount; i++)
            {
                AchieveId id = (AchieveId)i;
                bool ok = Profile.HasAchieve(id);
                int col = i % 2, row = i / 2;
                float x = 52 + col * 558, y = 172 + row * 64, w = 540, h = 56;
                DrawFrame(c, x, y, w, h, ok ? 0x152524 : 0x0E1719, 244, ok ? Gold : 0x2A3B3A, ok);
                FillRect(c, x, y, 4, h, ok ? Gold : Edge);
                DrawText(c, ok ? "★" : "○", x + 12, y + 4, 34, 48, 22, ok ? Gold : 0x52615D, true, 1);
                DrawText(c, PlayerProfile.AchieveName(id), x + 48, y + 6, 368, 24, 15, ok ? White : Muted, true);
                DrawText(c, PlayerProfile.AchieveDesc(id), x + 48, y + 29, 412, 22, 12, ok ? 0xC6D4CE : 0x73827C);
                DrawText(c, ok ? Loc.T("달성", "DONE") : Loc.T("미달성", "LOCKED"), x + 452, y + 6, 76, 44, 12, ok ? Gold : 0x62706B, true, 2);
            }
        }

        void Settings(ISurface c)
        {
            DrawFrame(c, 265, 44, 670, 632, 0x0F191C, 248, Orange, true);
            DrawText(c, Loc.T("설정", "Settings"), 311, 66, 555, 62, 38, White, true);
            OptionRow(c, true, Loc.T("게임 음량", "Master Volume"), Volume, 151);
            OptionRow(c, false, Loc.T("마우스 감도", "Mouse Sensitivity"), Sensitivity, 229);
            DrawButton(c, Loc.T("시야각    ", "FOV    ") + FieldOfView + "°", 313, 319, 271, 50, delegate
            {
                FieldOfView = FieldOfView >= 102 ? 72 : FieldOfView + 10;
                Changed();
            });
            DrawButton(c, Loc.T("카메라 흔들림    ", "Camera Shake    ") + (Steady ? Loc.T("끔", "Off") : Loc.T("켬", "On")), 607, 319, 277, 50, delegate
            {
                Steady = !Steady;
                Changed();
            });
            DrawButton(c, Loc.T("소리 자막    ", "Audio Captions    ") + (Captions ? Loc.T("켬", "On") : Loc.T("끔", "Off")), 313, 384, 271, 50, delegate
            {
                Captions = !Captions;
                Changed();
            });
            DrawButton(c, Loc.T("배경 음악    ", "Music & BGM    ") + (Music ? Loc.T("켬", "On") : Loc.T("끔", "Off")), 607, 384, 277, 50, delegate
            {
                Music = !Music;
                Changed();
            });
            DrawButton(c, Loc.English ? "Language    English" : "언어    한국어", 313, 449, 271, 50, delegate
            {
                Loc.English = !Loc.English;
                Changed();
            });
            DrawButton(c, Loc.T("FPS 표시    ", "Show FPS    ") + (ShowFps ? Loc.T("켬", "On") : Loc.T("끔", "Off")), 607, 449, 277, 50, delegate
            {
                ShowFps = !ShowFps;
                Changed();
            });
            DrawText(c, Loc.T("소리 자막은 들리는 사건을 표시합니다. 시각 3단과 무음에서는 사라집니다. 전투 BGM은 청각 차단에 실시간으로 반응합니다.",
                "Audio captions show audible events. Combat BGM reacts in real time to your hearing sacrifice level."), 313, 514, 571, 54, 14, Muted);
            DrawButton(c, Loc.T("돌아가기", "Back"), 622, 584, 262, 52, Esc, true);
        }

        static readonly string[] CaptionsKo =
        {
            "발소리",
            "금속 발소리",
            "발사음",
            "충돌음",
            "검이 스치는 소리",
            "타격음",
            "이중 차단 일격",
            "라운드 종료음",
            "검을 뽑는 소리",
            "충전음",
            "일격 예고음",
            "회피음",
            "검이 맞부딪히는 소리",
            "중앙 점거음",
            "핵 운반음",
            "핵 인계음",
            "물 튀는 발소리", "불꽃이 모이는 소리", "화염 발사음", "화염 폭발음", "도약음", "착지음", "방어 충격음", "방어 파괴음", "반격음",
            "화염 준비음", "바람이 화염탄을 돌려보내는 소리", "두 화염탄이 부딪히는 소리", "폭발탄의 맥박", "공중 기폭음", "땅을 박차는 소리", "벽을 차는 소리", "공중에서 바람을 가르는 소리", "불꽃 도약", "불꽃에 밀려나는 소리", "돌풍 충돌", "물자 획득음", "충격파", "표식 설치음", "표식 복귀음", "산탄 발사음",
            "화상 타는 소리", "화염 검기", "범종 타종음", "각인 공명음", "스타일 상승", "관문 돌파음", "보스 충격파", "잔상 회피"
        };
        void Caption(ISurface c, RoundState state, Fighter player)
        {
            if (Net.Local.Ear >= 3 || Net.Local.Sight >= 3 || !player.Alive || state.Time - Sound.CaptionTime > .6f)
                return;
            FillRect(c, 427, 522, 346, 40, Ink, 217);
            DrawText(c, CaptionsKo[(int)Sound.CaptionKind], 435, 522, 330, 40, 17, White, false, 1);
        }
    }
}
