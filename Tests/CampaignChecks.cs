using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Janhyang.Desktop;

namespace Janhyang.Tests
{
    partial class Checks
    {
        // 잔향 3.0 종합 검증: 7관문 2대 보스 · 잔상 회피 · 히트스톱 · 12종 각인 · 영구 서고 · 16종 업적 · 수라 난이도 · 적응형 BGM · 한영 UI
        static void CampaignChecks(string capture)
        {
            Loc.English = false;

            // 1. 시련의 종루 7관문 + 순수 검 정체성 + 제4관문 중간 보스 '천공의 염제' + 제7관문 '무감각의 종지기' + 수라/잔향석 보상
            var a = new Arena(2026);
            a.StartGauntlet();
            Check(a.State.Rule == Rule.Gauntlet && a.State.Stage == 1 && a.State.Fighters[1].Archetype == (byte)Archetype.AshBlader, "gauntlet stage 1 starts with AshBlader");
            Check(a.State.Fighters[0].Weapons == 1, "campaign focuses hero on pure blade + senses");
            Step(a, 140);
            Check(a.State.Phase == Phase.Playing, "gauntlet countdown completes");

            var hero = a.State.Fighters[0];
            var enemy = a.State.Fighters[1];

            // 잔상 회피(Perfect Dodge) + 히트스톱 + 업적 트리거 검증
            hero.X = enemy.X = 0;
            hero.Z = -1.9f;
            enemy.Z = 0f;
            enemy.Windup = Strike.Blade;
            enemy.StrikeAt = a.State.Time + .12f;
            var dodgeCmd = new Command { Dash = 1, Side = 1 };
            a.Set(0, dodgeCmd);
            Step(a, 1);
            Check(hero.PerfectDodges == 1 && a.State.HitstopRemaining > 0 && a.State.Events.Any(e => e.Kind == SoundKind.PerfectDodge), "perfect dodge triggers slowmo, hitstop and event");
            Check((a.State.RunAchieves & (1 << (int)AchieveId.PerfectEvade)) != 0, "perfect dodge marks achievement bit");
            Step(a, 50); // 잔상 회피 슬로모·히트스톱 종료 대기

            // 시각 2단 화염 검기 + 화상 DoT + 공격력 증폭 검증
            hero.X = enemy.X = 0;
            hero.Z = -3.8f;
            enemy.Z = 0f;
            enemy.Windup = Strike.None;
            var cmd = new Command { Sight = 2, Yaw = 0, Dash = 1 };
            a.Set(0, cmd);
            Step(a, 35);
            Check(hero.SightPower == 2, "faster sight 2 attunement");
            cmd.Trigger++;
            a.Set(0, cmd);
            Step(a, 25);
            Check(a.State.Events.Any(e => e.Kind == SoundKind.FlameSlash), "sight 2 sword emits flame slash wave");
            Check(enemy.Hp < enemy.MaxHp && enemy.BurnUntil > a.State.Time, "flame slash damages and ignites target");
            int hpAfterSlash = enemy.Hp;
            Step(a, 50);
            Check(enemy.Hp < hpAfterSlash, "burn DoT deals follow-up fire damage");
            Check(a.State.StyleMeter > 0 && a.State.TotalScore > 0, "style points awarded on sensory attacks");

            // 1~6관문 돌파 + 제4관문 중간 보스 '천공의 염제' 검증 + 각인 누적 검증
            for (int stage = 1; stage <= 6; stage++)
            {
                if (stage == 4)
                {
                    var midBoss = a.State.Fighters[1];
                    Check(midBoss != null && midBoss.Archetype == (byte)Archetype.FlameSovereign && midBoss.MaxHp >= 250, "stage 4 spawns mid-boss FlameSovereign");
                    // 삼연 화염탄 패턴 또는 2페이즈 각성 검증
                    midBoss.Hp = midBoss.MaxHp / 2 - 4;
                    Step(a, 2);
                    Check(midBoss.BossPhase == 1 && a.State.Events.Any(e => e.Kind == SoundKind.BossPulse), "mid-boss awakens Phase 2");
                    Step(a, 10);
                }
                for (int i = 1; i <= 2; i++)
                    if (a.State.Fighters[i] != null) a.State.Fighters[i].Hp = 0;
                Step(a, 10);
                Check(a.State.AwaitingRelic && a.State.RelicChoices[0] >= 0, "clearing stage " + stage + " opens relic draft");
                Check(a.PickRelic(0), "picking relic advances to next stage");
                Check(a.State.Stage == stage + 1 && !a.State.AwaitingRelic, "stage advanced to " + (stage + 1));
                Step(a, 130);
            }

            // 제7관문 최종 보스 '무감각의 종지기' 2페이즈 각성 & 캠페인 클리어 검증
            var boss = a.State.Fighters[1];
            Check(boss != null && boss.Archetype == (byte)Archetype.BellKeeper && boss.MaxHp >= 350, "stage 7 spawns final boss BellKeeper");
            Check(Relics.Count(a.State.Fighters[0]) == 6, "player holds 6 accumulated relics entering final boss");
            Check((a.State.RunAchieves & (1 << (int)AchieveId.RelicCollector)) != 0, "5+ relics unlocks RelicCollector achievement");
            boss.Hp = boss.MaxHp / 2 - 5;
            Step(a, 2);
            Check(boss.BossPhase == 1 && a.State.Events.Any(e => e.Kind == SoundKind.BossPulse), "final boss awakens Phase 2 at <= 50% HP");
            Step(a, 10);

            boss.Hp = 0;
            Step(a, 10);
            Check(a.State.Phase == Phase.MatchOver && a.State.Winner == 0 && a.State.ShardsAwarded >= 150, "defeating final boss wins 7-stage campaign and awards Echo Shards");

            // 2. 영구 프로필(잔향의 서고) 저장/복원 + 영구 업그레이드 + 검 테마 + 수라 난이도 스케일링 검증
            string profileDir = Path.Combine(Path.GetTempPath(), "janhyang-prof-" + Guid.NewGuid().ToString("N"));
            var prof = new PlayerProfile();
            prof.Open(profileDir);
            prof.GrantShards(700);
            Check(prof.BuyUpgrade(MetaUpgrade.Vitality) && prof.BuyUpgrade(MetaUpgrade.EmberMastery) && prof.BuyUpgrade(MetaUpgrade.SkyMastery) && prof.BuyUpgrade(MetaUpgrade.StartingRelic), "sanctum purchases upgrades with Echo Shards");
            Check(prof.SelectOrBuyTheme(BladeTheme.Ember) && prof.ActiveTheme == BladeTheme.Ember, "blade theme can be bought and equipped");
            Check(prof.Unlock(AchieveId.FirstBlood) && prof.HasAchieve(AchieveId.FirstBlood) && prof.PendingToasts.Count == 1, "achievement unlock queues toast and awards bonus shards");
            prof.MaxAscensionUnlocked = 2;
            prof.SelectedAscension = 2;
            prof.Save();

            var reloaded = new PlayerProfile();
            reloaded.Open(profileDir);
            Check(reloaded.Levels[(int)MetaUpgrade.Vitality] == 1 && reloaded.Levels[(int)MetaUpgrade.StartingRelic] == 1 && reloaded.ActiveTheme == BladeTheme.Ember && reloaded.SelectedAscension == 2 && reloaded.HasAchieve(AchieveId.FirstBlood), "PlayerProfile round-trips cleanly to disk");

            var ascArena = new Arena(99);
            ascArena.StartGauntlet(reloaded.SnapshotBonuses());
            Check(ascArena.State.Ascension == 2 && ascArena.State.Fighters[0].MaxHp == 150 && Relics.Count(ascArena.State.Fighters[0]) == 1, "MetaBonuses grant Vitality HP, Starting Relic and Ascension scaling");
            Check(ascArena.State.Fighters[1].MaxHp > 130, "Ascension 2 scales enemy HP higher than baseline");

            // 3. 무한 잔향 웨이브 진행 + 3웨이브 보스(천공의 염제) 검증
            var endless = new Arena(777);
            endless.StartEndless(Venue.BellCourt);
            Step(endless, 130);
            Check(endless.State.Rule == Rule.Endless && endless.State.Stage == 1, "endless starts at wave 1");
            for (int w = 1; w <= 2; w++)
            {
                for (int i = 1; i <= 2; i++)
                    if (endless.State.Fighters[i] != null) endless.State.Fighters[i].Hp = 0;
                Step(endless, 10);
                Check(endless.State.AwaitingRelic && endless.PickRelic(0), "endless wave " + w + " relic picked");
                Step(endless, 130);
            }
            Check(endless.State.Stage == 3 && Campaign.IsBoss(endless.State.Fighters[1].Archetype), "every 3rd endless wave spawns a boss");

            // 4. 적응형 동적 전투 BGM 청각 차단 필터링 검증 (0단 스테레오 -> 1단 모노 -> 2단 로우패스 -> 3단 완전 진공 무음)
            var bgm = new Soundscape();
            bgm.CombatAmbience = true;
            bgm.CombatIntensity = 2;
            var bgmArena = Ready(2);
            var bgmBuf = new float[2048];
            bgm.Update(bgmArena.State, bgmArena.State.Fighters[0], 0, 0);
            bgm.Fill(bgmBuf);
            double e0 = bgmBuf.Sum(v => Math.Abs(v));
            bgm.Update(bgmArena.State, bgmArena.State.Fighters[0], 0, 1);
            bgm.Fill(bgmBuf);
            double e1Diff = 0;
            for (int i = 0; i < bgmBuf.Length; i += 2) e1Diff += Math.Abs(bgmBuf[i] - bgmBuf[i + 1]);
            bgm.Update(bgmArena.State, bgmArena.State.Fighters[0], 0, 3);
            bgm.Fill(bgmBuf);
            double e3 = bgmBuf.Sum(v => Math.Abs(v));
            Check(e0 > 1.0 && e1Diff < .001 && e3 == 0.0, "adaptive combat BGM plays in stereo at ear 0, collapses to mono at ear 1, and reaches pure 0.0 silence at ear 3");

            // 5. 청각 3단 야외 고공 자유 비행 (4.5m+ 상승 & 2회 공중 꺾기) 검증
            var sky = Match(Venue.BellCourt, Rule.Duel, 1, false);
            Step(sky, 142);
            var flyer = sky.State.Fighters[0];
            var fc = new Command { Ear = 3, Pitch = .95f };
            sky.Set(0, fc);
            Step(sky, 50);
            fc.Wing++;
            sky.Set(0, fc);
            Step(sky, 60);
            Check(flyer.Altitude > 4.2f && flyer.AirCutsLeft == 2, "tier 3 hearing flight climbs high in open sky with 2 air cuts");

            // 6. 960x540 고해상도 멀티스레드 렌더링 + 3.0 신규 화면 전체 캡처 & 시각 검수용 스크린샷 생성
            using (var game = new Client(960, 540))
            using (var surface = new DesktopSurface(game.Scene))
            {
                game.Profile.GrantShards(450);
                game.Profile.MaxAscensionUnlocked = 2;
                game.Profile.Unlock(AchieveId.FirstBlood);
                game.Profile.Unlock(AchieveId.WindReturner);
                game.Profile.Unlock(AchieveId.PerfectEvade);
                game.Profile.PendingToasts.Clear();
                game.ShowFps = true;
                game.CurrentFps = 60;

                // 01: 3.0 홈 화면 (한국어)
                Paint(game, surface, capture, "v3-01-home-ko");

                // 02: 실시간 영어(English) 전환 홈 화면
                game.Click(565, 32);
                Check(Loc.English, "top bar language button toggles English live");
                Paint(game, surface, capture, "v3-02-home-en");
                game.Click(565, 32);
                Check(!Loc.English, "language toggles back to Korean");

                // 03: 잔향의 서고 (영구 업그레이드 + 검날 테마 + 수라 난이도)
                game.Click(790, 610);
                Check(game.Screen == ScreenId.Sanctum, "home Sanctum button opens Sanctum screen");
                Paint(game, surface, capture, "v3-03-sanctum");
                game.Profile.SelectOrBuyTheme(BladeTheme.Ember);
                game.Scene.Theme = game.Profile.ActiveTheme;
                game.Esc();

                // 04: 도전과제 (16종 그리드)
                Paint(game, surface, "", "");
                game.Click(940, 610);
                Check(game.Screen == ScreenId.Achievements, "home Achievements button opens Achievements screen");
                Paint(game, surface, capture, "v3-04-achievements");
                game.Esc();

                // 05: 시련의 종루 입장 + 적 공격 예고 십자 섬광 + 적염도 불꽃 검날 + 청각 왼손 기류 + 업적 토스트
                Paint(game, surface, "", "");
                game.Click(200, 415);
                Check(game.Screen == ScreenId.Play && game.Net.State.Rule == Rule.Gauntlet, "home primary button launches 7-stage Gauntlet");
                for (int i = 0; i < 140; i++) game.Update(1f / 60);
                game.Ability(0, false);
                game.Ability(1, false);
                for (int i = 0; i < 20; i++) game.Update(1f / 60);
                var st = game.Net.State;
                var me = game.Net.Me;
                var foe = st.Fighters[1];
                me.X = 0; me.Z = -3.4f; foe.X = 0; foe.Z = .3f;
                foe.Yaw = (float)Math.PI; foe.StrikeYaw = (float)Math.PI;
                foe.Windup = Strike.Blade; foe.StrikeAt = st.Time + .12f; // 공격 예고 십자 섬광 활성!
                foe.Hp = 82; foe.BurnUntil = st.Time + 2f;
                game.Net.Local.Yaw = 0; game.Net.Local.Pitch = 0;
                st.StyleMeter = 520; st.StyleCombo = 6; st.TotalScore = 2480;
                st.Notes.Add(new CombatNote { Id = 1, Label = "잔상 회피! +220", Color = 0x6CE6FF, Time = st.Time, IsStyle = true });
                st.Notes.Add(new CombatNote { Id = 2, Label = "화염 검기 +180", Color = 0xFF9F59, Time = st.Time, IsStyle = true });
                st.Notes.Add(new CombatNote { Id = 3, Label = "강타! 74", Value = 74, Color = 0xFFE38A, X = foe.X, Y = 1.95f, Z = foe.Z, Time = st.Time, IsStyle = false });
                game.Profile.PendingToasts.Enqueue(AchieveId.StyleA);
                game.Update(1f / 60);
                Paint(game, surface, capture, "v3-05-combat-telegraph-toast");

                // 05b: 저체력(30%) + 지연 피격 잔상 + 심장박동 진홍 비네트 + 중앙 위기 미니 HP바 + 오버워치식 스킬바·궁극기·X자 히트마커 캡처
                me.UltCharge = 100f;
                me.LastContact = st.Time - .03f;
                me.LastContactHeavy = true;
                me.LastDashReset = st.Time - .2f;
                me.Hp = 38;
                game.Update(1f / 60);
                Paint(game, surface, capture, "v3-05b-low-hp-combat");
                me.Hp = me.MaxHp;
                game.Update(1f / 60);

                // 06: 시각 3단 완전 암전 360도 동심원 음파 레이더 캡처
                game.Restore();
                game.Ability(0, false); game.Ability(0, false); game.Ability(0, false);
                for (int i = 0; i < 50; i++) game.Update(1f / 60);
                st.Events.Add(new Cue { Id = 9501, Actor = 1, Kind = SoundKind.FireCast, X = 2.6f, Y = 1.2f, Z = 2.4f, Time = st.Time });
                st.Events.Add(new Cue { Id = 9502, Actor = 1, Kind = SoundKind.Metal, X = -3.2f, Y = .1f, Z = -1.5f, Time = st.Time - .12f });
                Paint(game, surface, capture, "v3-06-blackout-radar");

                // 07: 각인 3지선다 선택 UI 캡처
                game.Restore();
                foe.Hp = 0;
                for (int i = 0; i < 12; i++) game.Update(1f / 60);
                Check(st.AwaitingRelic, "defeating stage 1 opens relic UI");
                Paint(game, surface, capture, "v3-07-relic-pick");

                // 08: 제4관문 중간 보스 '천공의 염제 · 비천화' (낙조의 종루 · 홍염 날개) 캡처
                for (int k = 0; k < 3; k++)
                {
                    game.PickRelic(0);
                    for (int i = 0; i < 130; i++) game.Update(1f / 60);
                    if (k < 2)
                    {
                        for (int j = 1; j <= 2; j++)
                            if (game.Net.State.Fighters[j] != null) game.Net.State.Fighters[j].Hp = 0;
                        for (int i = 0; i < 12; i++) game.Update(1f / 60);
                    }
                }
                var midBossFig = game.Net.State.Fighters[1];
                Check(midBossFig != null && midBossFig.Archetype == (byte)Archetype.FlameSovereign, "client reached stage 4 mid-boss");
                game.Net.Me.X = 0; game.Net.Me.Z = -5.2f;
                midBossFig.X = 0; midBossFig.Z = 1.1f; midBossFig.Yaw = (float)Math.PI;
                game.Net.Local.Yaw = 0; game.Net.Local.Pitch = 0;
                Paint(game, surface, capture, "v3-08-midboss-sovereign");

                // 960x540 낙조의 종루 3.0 렌더러(동적 광원+대기 안개+파티클) 프레임 타임 벤치마크
                var timer = Stopwatch.StartNew();
                for (int i = 0; i < 30; i++) game.RenderWorld();
                Console.WriteLine("Bell Court 960x540 (3.0 MT+Lights+Fog) mean {0:0.0} ms", timer.Elapsed.TotalMilliseconds / 30);

                // 09: 제7관문 최종 보스 정복 후 결과 화면(잔향석 보상 + 수라 해금) 캡처
                for (int k = 0; k < 3; k++)
                {
                    for (int j = 1; j <= 2; j++)
                        if (game.Net.State.Fighters[j] != null) game.Net.State.Fighters[j].Hp = 0;
                    for (int i = 0; i < 12; i++) game.Update(1f / 60);
                    game.PickRelic(0);
                    for (int i = 0; i < 130; i++) game.Update(1f / 60);
                }
                var finalBoss = game.Net.State.Fighters[1];
                Check(finalBoss != null && finalBoss.Archetype == (byte)Archetype.BellKeeper, "client reached stage 7 final boss");
                finalBoss.Hp = 0;
                for (int i = 0; i < 15; i++) game.Update(1f / 60);
                Check(game.Net.State.Phase == Phase.MatchOver && game.Net.State.Winner == 0, "final boss defeat ends campaign");
                Paint(game, surface, capture, "v3-09-campaign-clear");

                // 10: 확장된 3.0 설정 화면 캡처
                game.Home();
                game.OptionsOpen = true;
                Paint(game, surface, capture, "v3-10-settings");
                Loc.English = false;

                // 4.0 오버워치식 전투 풀 키트 검증 (즉시 캔슬 패링 · 쿨 초기화 · 질풍참 관통/처치초기화 · 0단 업화 · V 표식 · Z 궁극기 · 2단 점프)
                OverwatchKitChecks();
            }
        }

        static void OverwatchKitChecks()
        {
            // 1) 공격 선딜 중 우클릭 정밀 패링 즉시 캔슬 + 적 스턴 + 패링 쿨 초기화
            var a = new Arena();
            a.StartGauntlet();
            Step(a, 140);
            var me = a.State.Fighters[0];
            var foe = a.State.Fighters[1];
            me.X = 0; me.Z = -1.7f; me.Yaw = 0;
            foe.X = 0; foe.Z = 0; foe.Yaw = (float)Math.PI;
            // 내가 평타 휘두르는 도중(선딜 중) 우클릭으로 즉시 캔슬 패링!
            a.Set(0, new Command { Trigger = 1, Yaw = 0 });
            Step(a, 2);
            Check(me.Windup == Strike.Blade, "v4 player enters fast blade windup");
            a.Set(0, new Command { Trigger = 1, Guard = 1, Yaw = 0 });
            foe.Windup = Strike.Blade; foe.StrikeYaw = (float)Math.PI; foe.StrikeAt = a.State.Time + .05f;
            Step(a, 5);
            Check(me.Parries == 1 && foe.StunUntil > a.State.Time && me.GuardReady <= a.State.Time + .01f && me.UltCharge >= 15f, "v4 cancel-parry stuns attacker, resets parry cooldown, charges ult");

            // 2) 기본 2단 점프 (청각 0단에서도 공중 2단 점프!)
            var c = new Command { Jump = 1, Yaw = 0 };
            a.Set(0, c);
            Step(a, 12);
            float alt1 = me.Altitude;
            c.Jump++;
            a.Set(0, c);
            Step(a, 12);
            Check(me.DoubleJumpUsed && me.Altitude > alt1 + .65f, "v4 baseline double jump works at ear tier 0");

            // 3) V 잔향 충격파: 가드 붕괴 + 5초 잔향 표식
            me.Altitude = 0; me.Vertical = 0;
            me.X = 0; me.Z = -3.8f; foe.X = 0; foe.Z = 0; foe.Hp = 120;
            foe.Bot = false;
            a.Set(1, new Command { Block = true, Yaw = (float)Math.PI });
            Step(a, 2);
            Check(foe.Blocking, "foe is actively guarding before echo pulse");
            c.Pulse++;
            a.Set(0, c);
            Step(a, 4);
            Check(foe.MarkedUntil > a.State.Time && foe.BrokenUntil > a.State.Time && foe.Hp < 120, "v4 echo pulse breaks guard and applies mark");
            foe.Bot = true;

            // 4) C 시각 0단 즉발 업화 파동
            int hpBeforeFlame = foe.Hp;
            c.Cast++;
            a.Set(0, c);
            Step(a, 12);
            Check(me.Sight == 0 && foe.Hp < hpBeforeFlame && foe.BurnUntil > a.State.Time, "v4 sight 0 casts instant ember wave");

            // 5) Shift 질풍참 3D 관통 돌진 베기 + 처치 시 질풍참 쿨타임 즉시 초기화!
            me.X = 0; me.Z = -3.2f; me.Yaw = 0; me.DashReady = a.State.Time;
            foe.X = 0; foe.Z = 0; foe.Hp = 28;
            c.Dash++;
            a.Set(0, c);
            Step(a, 14);
            Check(!foe.Alive && me.DashReady <= a.State.Time + .01f, "v4 gale dash slashes through target and resets cooldown on kill");

            // 6) Z 궁극기 100% 각성(잔향 해방) + 재입력 잔향의 일섬!
            var u = new Arena();
            u.StartGauntlet();
            Step(u, 140);
            var h = u.State.Fighters[0];
            var e = u.State.Fighters[1];
            h.X = 0; h.Z = -2.8f; e.X = 0; e.Z = 0; e.Hp = 200;
            h.Hp = 80; h.UltCharge = 100f;
            var uc = new Command { Ultimate = 1, Yaw = 0 };
            u.Set(0, uc);
            Step(u, 4);
            Check(h.UltUntil > u.State.Time && h.Hp >= 115 && h.UltCharge < 1f, "v4 ultimate activates overdrive, heals and resets skills");
            uc.Ultimate++;
            u.Set(0, uc);
            Step(u, 4);
            Check(e.Hp <= 65 && h.UltUntil <= u.State.Time, "v4 second Z during overdrive unleashes Absolute Silence finisher");

            // 7) v4.1: 1관문 잿빛 검객 첫 피격 후 측면 회피 스텝 + 금속 발소리 파동 1회 (같은 자리 연사 시 빗나감!)
            var s1 = new Arena();
            s1.StartGauntlet();
            Step(s1, 140);
            var h1 = s1.State.Fighters[0];
            var ash = s1.State.Fighters[1];
            h1.X = 0; h1.Z = -6.0f; h1.Yaw = 0;
            ash.X = 0; ash.Z = 0; ash.Yaw = (float)Math.PI;
            var sc = new Command { Sight = 2, Yaw = 0 };
            s1.Set(0, sc);
            Step(s1, 20);
            sc.Cast++;
            s1.Set(0, sc);
            bool sawMetalStep = false;
            float maxSideX = 0;
            for (int i = 0; i < 90; i++)
            {
                Step(s1, 1);
                maxSideX = Math.Max(maxSideX, Math.Abs(ash.X));
                if (s1.State.Events.Any(ev => ev.Actor == ash.Id && ev.Kind == SoundKind.Metal && Math.Abs(ev.X) > 1.2f))
                    sawMetalStep = true;
            }
            Check(ash.Hp < ash.MaxHp && maxSideX > 1.6f && sawMetalStep, "v4.1 ash blader sidesteps after first hit and emits metal step wave");

            // 8) v4.1: 역풍 반사 연습장 패링 타이밍 진단('조금 빠름' / '조금 늦음') & 반사 적중 5중 보상 검증
            var refA = new Arena();
            refA.Add(0, false);
            refA.StartTraining(false, true, false);
            Step(refA, 145);
            var rm = refA.State.Fighters[0];
            var rp = refA.State.Fighters[1];
            var rc = new Command { Ear = 2, Yaw = 0 };
            refA.Set(0, rc);
            // 일부러 화염탄 발사보다 일찍 우클릭 → 윈도우가 막 끝난 직후 피격 → '조금 빠름'(ParryHintKind==1)
            bool testedEarly = false;
            for (int i = 0; i < 320 && !testedEarly; i++)
            {
                var bolt = refA.State.Flames.FirstOrDefault();
                if (bolt != null && bolt.Z > rm.Z + 5.8f && rm.LastGuardEnd < 0)
                {
                    rc.Guard++;
                    refA.Set(0, rc);
                }
                Step(refA, 1);
                if (rm.ParryHintKind == 1) testedEarly = true;
            }
            Check(testedEarly, "v4.1 reflection drill reports too-early parry hint");
            // 피격 직후 늦게 우클릭 → '조금 늦음'(ParryHintKind==2)
            rm.LastHit = refA.State.Time - .12f;
            rm.GuardReady = refA.State.Time;
            rc.Guard++;
            refA.Set(0, rc);
            Step(refA, 2);
            Check(rm.ParryHintKind == 2, "v4.1 reflection drill reports too-late parry hint");

            // 9) v4.1: 화염탄 역풍 반사 적중 시 특대 보상(피해 1.55배 · 궁극기 +25% · 전 스킬 쿨 초기화 · 스타일 +750)
            var rw = new Arena();
            rw.StartGauntlet();
            Step(rw, 140);
            var rh = rw.State.Fighters[0];
            var re = rw.State.Fighters[1];
            rh.X = 0; rh.Z = -4.0f; rh.Yaw = 0; rh.Hp = 90; rh.UltCharge = 10f;
            rh.DashReady = rw.State.Time + 4f; rh.FlameReady = rw.State.Time + 3f;
            re.Bot = false; re.X = 0; re.Z = 2.0f; re.Yaw = (float)Math.PI; re.Hp = 200; re.MaxHp = 200; re.Sight = 2; re.SightPower = 2;
            rw.Set(1, new Command { Sight = 2, Yaw = (float)Math.PI });
            rw.State.Flames.Add(new Fireball { Id = 9901, Owner = re.Id, Tier = 2, X = 0, Y = 1.38f, Z = -2.6f, VX = 0, VY = 0, VZ = -14f, Left = 12f });
            rw.Set(0, new Command { Ear = 2, Guard = 1, Yaw = 0 });
            for (int i = 0; i < 140 && rh.Stats.ReturnHits == 0; i++) Step(rw, 1);
            Check(rh.Stats.ReturnHits == 1 && rh.UltCharge >= 35f && rh.Hp >= 108 && rh.DashReady <= rw.State.Time + .05f && re.Hp <= 200 - 90, "v4.1 wind return hit grants massive reward and resets all skills");
        }
    }
}
