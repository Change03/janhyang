using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Janhyang
{
    // 영구 메타 성장(잔향의 서고) 항목 6종
    public enum MetaUpgrade
    {
        Vitality = 0,     // 생명 공명: 기본 최대 체력 +15 (최대 5단계 -> +75)
        EmberMastery = 1, // 업화 숙련: 화염·화상·화염검기 피해 +7% (최대 5단계 -> +35%)
        SkyMastery = 2,   // 천공 숙련: 비행 시간 +10%, 비행 재사용 -6% (최대 5단계)
        SwiftAttune = 3,  // 민첩한 각성: 감각 예열 시간 -8% (최대 5단계 -> -40%)
        ParryGrace = 4,   // 받아치기 극의: 패리 판정 +0.02초, 패리 시 체력 +5 회복 (최대 5단계)
        StartingRelic = 5 // 선조의 인장: 시련/무한 시작 시 무작위 각인 1개 보유 (최대 1단계)
    }

    // 해금 가능한 검날 테마 (외형 커스터마이징)
    public enum BladeTheme : byte
    {
        Steel = 0,    // 기본 청강 (무료)
        Ember = 1,    // 적염도 (시련 1회 클리어 또는 180 잔향석)
        Jade = 2,     // 비취풍도 (역풍 반사 5회 또는 220 잔향석)
        Eclipse = 3   // 적멸 흑도 (수라 난이도 클리어 또는 400 잔향석)
    }

    // 스팀 도전과제(업적) 16종
    public enum AchieveId
    {
        FirstBlood = 0,       // 첫 격파
        ParryMaster = 1,      // 완벽한 받아치기 5회 누적
        WindReturner = 2,     // 화염탄 역풍 반사 적중
        PerfectEvade = 3,     // 잔상 회피(완벽 회피) 성공
        BlindHunter = 4,      // 시각 3단(완전 암전) 상태에서 적 처치
        SkyLord = 5,          // 청각 3단 자유 비행 중 공중 격파
        DoubleSilence = 6,    // 이중 차단 '잔향의 일섬'으로 적 처치
        StyleA = 7,           // 전투 스타일 랭크 A 달성
        StyleS = 8,           // 전투 스타일 랭크 S 달성
        StyleSS = 9,          // 전투 스타일 랭크 SS 달성
        MidBossSlayer = 10,   // 제4관문 중간 보스 '천공의 염제' 격파
        BellKeeperSlayer = 11,// 최종 보스 '무감각의 종지기' 격파 (시련 클리어)
        AscensionClear = 12,  // 수라(Ascension) 난이도 시련 클리어
        EndlessWave5 = 13,    // 무한 잔향 5웨이브 도달
        EndlessWave10 = 14,   // 무한 잔향 10웨이브 도달
        RelicCollector = 15   // 한 런에서 각인 5종 이상 보유
    }

    public sealed class AchieveToast
    {
        public AchieveId Id;
        public float Until;
    }

    // 플레이어 영구 프로필 (잔향석, 서고 업그레이드, 업적 16종, 해금된 수라 난이도, 검 테마)
    public sealed class PlayerProfile
    {
        public const int UpgradeCount = 6;
        public const int AchieveCount = 16;
        public const int MaxAscension = 5;

        public int Shards;
        public int TotalShardsEarned;
        public readonly int[] Levels = new int[UpgradeCount];
        public int UnlockedAchieves;
        public int UnlockedThemes = 1; // 기본 청강 해금
        public BladeTheme ActiveTheme = BladeTheme.Steel;
        public int MaxAscensionUnlocked;
        public int SelectedAscension;
        public int LifetimeParries, LifetimeReturnHits, LifetimePerfectDodges;
        public bool FirstLaunchDone;

        public readonly Queue<AchieveId> PendingToasts = new Queue<AchieveId>();
        public Action<string> OnPersist;
        string filePath;

        public static readonly int[] MaxLevels = { 5, 5, 5, 5, 5, 1 };
        public static readonly int[] BaseCosts = { 60, 75, 75, 80, 70, 220 };
        public static readonly int[] ThemeCosts = { 0, 180, 220, 400 };

        public static string UpgradeName(MetaUpgrade u)
        {
            switch (u)
            {
                case MetaUpgrade.Vitality: return Loc.T("생명 공명", "Vital Resonance");
                case MetaUpgrade.EmberMastery: return Loc.T("업화 숙련", "Ember Mastery");
                case MetaUpgrade.SkyMastery: return Loc.T("천공 숙련", "Sky Mastery");
                case MetaUpgrade.SwiftAttune: return Loc.T("민첩한 각성", "Swift Attunement");
                case MetaUpgrade.ParryGrace: return Loc.T("받아치기 극의", "Parry Mastery");
                default: return Loc.T("선조의 인장", "Ancestral Seal");
            }
        }

        public static string UpgradeDesc(MetaUpgrade u)
        {
            switch (u)
            {
                case MetaUpgrade.Vitality: return Loc.T("단계당 기본 최대 체력 +15 (시련 · 무한)", "+15 Base Max HP per rank (Campaign & Endless)");
                case MetaUpgrade.EmberMastery: return Loc.T("단계당 화염 · 화상 · 화염검기 피해 +7%", "+7% Flame, Burn & Flame-Slash damage per rank");
                case MetaUpgrade.SkyMastery: return Loc.T("단계당 비행 시간 +10%, 재사용 -6%", "+10% Flight duration, -6% Flight cooldown per rank");
                case MetaUpgrade.SwiftAttune: return Loc.T("단계당 시각 · 청각 예열 시간 -8%", "-8% Sight & Hearing attunement warmup per rank");
                case MetaUpgrade.ParryGrace: return Loc.T("단계당 받아치기 판정 +0.02초, 성공 시 +5 회복", "+0.02s Parry window & +5 HP on parry per rank");
                default: return Loc.T("시련 · 무한 시작 시 무작위 각인 1개를 즉시 획득", "Start Campaign & Endless with 1 random Relic");
            }
        }

        public static string ThemeName(BladeTheme t)
        {
            switch (t)
            {
                case BladeTheme.Ember: return Loc.T("적염도 (Crimson)", "Crimson Blade");
                case BladeTheme.Jade: return Loc.T("비취풍도 (Jade)", "Jade Gale");
                case BladeTheme.Eclipse: return Loc.T("적멸 흑도 (Eclipse)", "Eclipse Obsidian");
                default: return Loc.T("청강도 (기본)", "Tempered Steel");
            }
        }

        public static string AchieveName(AchieveId id)
        {
            switch (id)
            {
                case AchieveId.FirstBlood: return Loc.T("첫 번째 잔향", "First Echo");
                case AchieveId.ParryMaster: return Loc.T("강철의 귀", "Steel Ear");
                case AchieveId.WindReturner: return Loc.T("되돌아간 불꽃", "Returned Flame");
                case AchieveId.PerfectEvade: return Loc.T("잔상 회피", "Phantom Step");
                case AchieveId.BlindHunter: return Loc.T("눈 감은 사냥꾼", "Blind Hunter");
                case AchieveId.SkyLord: return Loc.T("창공의 지배자", "Lord of the Sky");
                case AchieveId.DoubleSilence: return Loc.T("무감각의 극의", "Absolute Silence");
                case AchieveId.StyleA: return Loc.T("열화의 춤", "Blazing Tempo");
                case AchieveId.StyleS: return Loc.T("천공의 기예", "Virtuoso of Echo");
                case AchieveId.StyleSS: return Loc.T("전설의 잔향", "Mythic Resonance");
                case AchieveId.MidBossSlayer: return Loc.T("염제의 몰락", "Fall of the Ember Sky");
                case AchieveId.BellKeeperSlayer: return Loc.T("종루의 해방자", "Liberator of the Bell");
                case AchieveId.AscensionClear: return Loc.T("수라의 정점", "Ascended Master");
                case AchieveId.EndlessWave5: return Loc.T("끝없는 메아리", "Unending Echo");
                case AchieveId.EndlessWave10: return Loc.T("불멸의 잔향", "Immortal Resonance");
                default: return Loc.T("각인의 수집가", "Relic Seeker");
            }
        }

        public static string AchieveDesc(AchieveId id)
        {
            switch (id)
            {
                case AchieveId.FirstBlood: return Loc.T("적을 처음으로 격파", "Defeat your first opponent");
                case AchieveId.ParryMaster: return Loc.T("완벽한 받아치기 누적 5회 달성", "Land 5 perfect parries total");
                case AchieveId.WindReturner: return Loc.T("청각 2단+ 역풍 반사로 적중", "Hit an enemy with a Wind-Returned fireball");
                case AchieveId.PerfectEvade: return Loc.T("적 공격 직전 잔상 회피(F) 성공", "Trigger a Perfect Dodge right before impact");
                case AchieveId.BlindHunter: return Loc.T("시각 3단 완전 암전 상태로 적 처치", "Defeat an enemy while completely blind (Sight 3)");
                case AchieveId.SkyLord: return Loc.T("청각 3단 자유 비행 중 적 처치", "Defeat an enemy during Tier 3 Free Flight");
                case AchieveId.DoubleSilence: return Loc.T("이중 차단 '잔향의 일섬'으로 적 처치", "Execute an enemy with Double-Sacrifice Gambit");
                case AchieveId.StyleA: return Loc.T("전투 스타일 랭크 A 달성", "Reach Style Rank A in combat");
                case AchieveId.StyleS: return Loc.T("전투 스타일 랭크 S 달성", "Reach Style Rank S in combat");
                case AchieveId.StyleSS: return Loc.T("최고 스타일 랭크 SS 달성", "Reach maximum Style Rank SS");
                case AchieveId.MidBossSlayer: return Loc.T("중간 보스 '천공의 염제' 격파", "Defeat mid-boss Flame Sovereign");
                case AchieveId.BellKeeperSlayer: return Loc.T("7관문 시련의 종루 최종 클리어", "Complete all 7 stages of the Bell Tower Campaign");
                case AchieveId.AscensionClear: return Loc.T("수라 난이도(1단계+) 시련 클리어", "Clear Campaign on Ascension 1 or higher");
                case AchieveId.EndlessWave5: return Loc.T("무한 잔향 제5웨이브 도달", "Reach Wave 5 in Endless Echo");
                case AchieveId.EndlessWave10: return Loc.T("무한 잔향 제10웨이브 도달", "Reach Wave 10 in Endless Echo");
                default: return Loc.T("한 경기에서 각인 5종 이상 보유", "Hold 5 or more Relics in a single run");
            }
        }

        public int NextCost(MetaUpgrade u)
        {
            int idx = (int)u;
            int lv = Levels[idx];
            if (lv >= MaxLevels[idx]) return 0;
            return BaseCosts[idx] + lv * 55;
        }

        public bool BuyUpgrade(MetaUpgrade u)
        {
            int idx = (int)u;
            int cost = NextCost(u);
            if (cost <= 0 || Shards < cost) return false;
            Shards -= cost;
            Levels[idx]++;
            Save();
            return true;
        }

        public bool SelectOrBuyTheme(BladeTheme t)
        {
            int bit = 1 << (int)t;
            if ((UnlockedThemes & bit) != 0)
            {
                ActiveTheme = t;
                Save();
                return true;
            }
            int cost = ThemeCosts[(int)t];
            if (Shards < cost) return false;
            Shards -= cost;
            UnlockedThemes |= bit;
            ActiveTheme = t;
            Save();
            return true;
        }

        public bool HasAchieve(AchieveId id)
        {
            return (UnlockedAchieves & (1 << (int)id)) != 0;
        }

        public int AchieveProgressCount()
        {
            int n = 0;
            for (int i = 0; i < AchieveCount; i++)
                if ((UnlockedAchieves & (1 << i)) != 0) n++;
            return n;
        }

        public bool Unlock(AchieveId id)
        {
            int bit = 1 << (int)id;
            if ((UnlockedAchieves & bit) != 0) return false;
            UnlockedAchieves |= bit;
            Shards += 35;
            TotalShardsEarned += 35;
            PendingToasts.Enqueue(id);
            if (id == AchieveId.BellKeeperSlayer) UnlockedThemes |= 1 << (int)BladeTheme.Ember;
            if (id == AchieveId.WindReturner) UnlockedThemes |= 1 << (int)BladeTheme.Jade;
            if (id == AchieveId.AscensionClear) UnlockedThemes |= 1 << (int)BladeTheme.Eclipse;
            Save();
            return true;
        }

        public void GrantShards(int amount)
        {
            if (amount <= 0) return;
            Shards += amount;
            TotalShardsEarned += amount;
            Save();
        }

        public void Open(string directory)
        {
            filePath = Path.Combine(directory, "Profile.jhp");
            if (!File.Exists(filePath)) return;
            try
            {
                Deserialize(File.ReadAllText(filePath));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Deserialize(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return;
            string[] parts = raw.Trim().Split('|');
            if (parts.Length < 14 || parts[0] != "JHP3") return;
            Shards = ParseInt(parts[1], 0);
            TotalShardsEarned = ParseInt(parts[2], 0);
            UnlockedAchieves = ParseInt(parts[3], 0);
            UnlockedThemes = Math.Max(1, ParseInt(parts[4], 1));
            ActiveTheme = (BladeTheme)Math.Max(0, Math.Min(3, ParseInt(parts[5], 0)));
            MaxAscensionUnlocked = Math.Max(0, Math.Min(MaxAscension, ParseInt(parts[6], 0)));
            SelectedAscension = Math.Max(0, Math.Min(MaxAscensionUnlocked, ParseInt(parts[7], 0)));
            LifetimeParries = ParseInt(parts[8], 0);
            LifetimeReturnHits = ParseInt(parts[9], 0);
            LifetimePerfectDodges = ParseInt(parts[10], 0);
            FirstLaunchDone = ParseInt(parts[11], 0) != 0;
            for (int i = 0; i < UpgradeCount && 12 + i < parts.Length; i++)
                Levels[i] = Math.Max(0, Math.Min(MaxLevels[i], ParseInt(parts[12 + i], 0)));
        }

        static int ParseInt(string s, int fallback)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("JHP3|").Append(Shards).Append('|').Append(TotalShardsEarned).Append('|')
              .Append(UnlockedAchieves).Append('|').Append(UnlockedThemes).Append('|')
              .Append((int)ActiveTheme).Append('|').Append(MaxAscensionUnlocked).Append('|')
              .Append(SelectedAscension).Append('|').Append(LifetimeParries).Append('|')
              .Append(LifetimeReturnHits).Append('|').Append(LifetimePerfectDodges).Append('|')
              .Append(FirstLaunchDone ? 1 : 0);
            for (int i = 0; i < UpgradeCount; i++)
                sb.Append('|').Append(Levels[i]);
            return sb.ToString();
        }

        public void Save()
        {
            string data = Serialize();
            if (OnPersist != null)
                OnPersist(data);
            if (string.IsNullOrEmpty(filePath)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                string tmp = filePath + ".tmp";
                File.WriteAllText(tmp, data, new UTF8Encoding(false));
                if (File.Exists(filePath)) File.Replace(tmp, filePath, null);
                else File.Move(tmp, filePath);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // 영구 업그레이드 수치를 Arena에 적용할 스냅샷 구조체
        public MetaBonuses SnapshotBonuses()
        {
            return new MetaBonuses
            {
                BonusHp = Levels[(int)MetaUpgrade.Vitality] * 15,
                FireMult = 1f + Levels[(int)MetaUpgrade.EmberMastery] * .07f,
                AirDurMult = 1f + Levels[(int)MetaUpgrade.SkyMastery] * .10f,
                AirCdMult = 1f - Levels[(int)MetaUpgrade.SkyMastery] * .06f,
                AttuneMult = 1f - Levels[(int)MetaUpgrade.SwiftAttune] * .08f,
                ParryWindowBonus = Levels[(int)MetaUpgrade.ParryGrace] * .02f,
                ParryHeal = Levels[(int)MetaUpgrade.ParryGrace] * 5,
                StartWithRelic = Levels[(int)MetaUpgrade.StartingRelic] > 0,
                Ascension = SelectedAscension
            };
        }
    }

    public struct MetaBonuses
    {
        public int BonusHp, ParryHeal, Ascension;
        public float FireMult, AirDurMult, AirCdMult, AttuneMult, ParryWindowBonus;
        public bool StartWithRelic;

        public static MetaBonuses Default()
        {
            return new MetaBonuses
            {
                FireMult = 1f,
                AirDurMult = 1f,
                AirCdMult = 1f,
                AttuneMult = 1f
            };
        }
    }
}
