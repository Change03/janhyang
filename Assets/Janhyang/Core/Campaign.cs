using System;
using System.Collections.Generic;

namespace Janhyang
{
    // 각인(로그라이트 업그레이드) 12종
    public enum RelicId
    {
        EmberBlade = 0,   // 업화의 검: 화염·화상 피해 +30%, 검 화상 강화
        SkyFeather = 1,   // 천공의 깃: 비행 시간 +40%, 비행 쿨타임 -25%, 공중 가속
        SharpAttune = 2,  // 예리한 공명: 감각 예열 -35%, 화염 쿨타임 -20%
        GaleRiposte = 3,  // 역풍의 달인: 받아치기 판정 확장, 반격·반사 +40%, 패리 시 회복 +18
        SiphonEcho = 4,   // 잔향의 흡혈: 감각 차단 중 공격 피해의 18% 체력 흡수
        SolarCore = 5,    // 폭렬의 핵: 화염탄 속도 +25%, 폭발 반경 +35%
        IronPoise = 6,    // 강철 자세: 최대 체력 +35, 방어 내구도 강화, 회피 쿨타임 -30%
        FinalSilence = 7, // 적멸의 일섬: 이중 차단 일섬 피해 +50%, 적중 시 쿨타임 초기화 및 +40 회복
        PhantomStep = 8,  // 잔상의 발걸음: 완벽 회피(F) 시 화염 쿨타임 즉시 초기화 + 반격 강화
        FlameNova = 9,    // 불꽃 연쇄: 화상 상태의 적 처치 시 주변 4.8m에 65 화염 대폭발
        WindShield = 10,  // 질풍 갑옷: 비행 중 받는 피해 45% 경감 + 착지 충격파 넉백
        EchoOverload = 11 // 잔향 과부하: 스타일 랭크 A 이상 피해 +25%, S 이상 +40%
    }

    // 적 아키타입 (7종: 일반 + 5종 정예 + 중간 보스 + 최종 보스)
    public enum Archetype : byte
    {
        Standard = 0,       // 일반 결투사
        AshBlader = 1,      // 잿빛 검객
        Pyromancer = 2,     // 홍염 사수
        SkyDancer = 3,      // 비천 쌍검
        IronWarden = 4,     // 철갑 파수꾼
        ShadeHunter = 5,    // 그림자 사냥꾼
        BellKeeper = 6,     // 최종 보스: 무감각의 종지기
        FlameSovereign = 7  // 중간 보스: 천공의 염제 · 비천화
    }

    // 월드 플로팅 데미지 및 우측 스타일 콜아웃 기록
    public sealed class CombatNote
    {
        public int Id, Value, Color;
        public float X, Y, Z, Time;
        public string Label;
        public bool IsStyle;
    }

    // 각인 12종 메타데이터 (한/영 다국어 지원)
    public static class Relics
    {
        public const int Total = 12;

        public static readonly int[] Colors =
        {
            0xF47849, // 업화
            0x7DE2D1, // 천공
            0xF2C97D, // 공명
            0x8CE8C8, // 역풍
            0xE6647B, // 흡혈
            0xFF9F54, // 폭렬
            0x9AB4C8, // 강철
            0xD6A6FF, // 적멸
            0x6CE6FF, // 발걸음
            0xFF6B3D, // 연쇄
            0x9EF5D8, // 갑옷
            0xFFD452  // 과부하
        };

        public static string Name(int id)
        {
            switch ((RelicId)id)
            {
                case RelicId.EmberBlade: return Loc.T("업화의 검", "Ember Blade");
                case RelicId.SkyFeather: return Loc.T("천공의 깃", "Sky Feather");
                case RelicId.SharpAttune: return Loc.T("예리한 공명", "Sharp Attunement");
                case RelicId.GaleRiposte: return Loc.T("역풍의 달인", "Gale Riposte");
                case RelicId.SiphonEcho: return Loc.T("잔향의 흡혈", "Siphoning Echo");
                case RelicId.SolarCore: return Loc.T("폭렬의 핵", "Solar Core");
                case RelicId.IronPoise: return Loc.T("강철 자세", "Iron Poise");
                case RelicId.FinalSilence: return Loc.T("적멸의 일섬", "Final Silence");
                case RelicId.PhantomStep: return Loc.T("잔상의 발걸음", "Phantom Step");
                case RelicId.FlameNova: return Loc.T("불꽃 연쇄", "Chain Nova");
                case RelicId.WindShield: return Loc.T("질풍 갑옷", "Gale Aegis");
                default: return Loc.T("잔향 과부하", "Echo Overload");
            }
        }

        public static string ShortName(int id)
        {
            switch ((RelicId)id)
            {
                case RelicId.EmberBlade: return Loc.T("업화", "Ember");
                case RelicId.SkyFeather: return Loc.T("천공", "Sky");
                case RelicId.SharpAttune: return Loc.T("공명", "Sync");
                case RelicId.GaleRiposte: return Loc.T("역풍", "Gale");
                case RelicId.SiphonEcho: return Loc.T("흡혈", "Leech");
                case RelicId.SolarCore: return Loc.T("폭렬", "Solar");
                case RelicId.IronPoise: return Loc.T("강철", "Iron");
                case RelicId.FinalSilence: return Loc.T("적멸", "Void");
                case RelicId.PhantomStep: return Loc.T("잔상", "Step");
                case RelicId.FlameNova: return Loc.T("연쇄", "Nova");
                case RelicId.WindShield: return Loc.T("갑옷", "Aegis");
                default: return Loc.T("과부하", "Over");
            }
        }

        public static string Description(int id)
        {
            switch ((RelicId)id)
            {
                case RelicId.EmberBlade: return Loc.T("화염과 화상 피해 +30%.\n시각 1단 이상 검격이 적을 강하게 태웁니다.", "+30% Flame & Burn damage.\nSight 1+ blade strikes apply intense Burn.");
                case RelicId.SkyFeather: return Loc.T("비행 체공 시간 +40%, 비행 재사용 -25%.\n공중 이동과 급강하가 빨라집니다.", "+40% Flight duration, -25% Flight cooldown.\nFaster aerial steering and dive slash.");
                case RelicId.SharpAttune: return Loc.T("시각·청각 예열 시간 -35%, 화염 재사용 -20%.\n감각 전환이 압도적으로 민첩해집니다.", "-35% Sense attunement warmup, -20% Flame cooldown.\nUltra-responsive sense shifting.");
                case RelicId.GaleRiposte: return Loc.T("받아치기 판정 +0.08초, 반격·반사탄 피해 +40%.\n받아치기 성공 시 체력을 18 회복합니다.", "+0.08s Parry window, +40% Riposte & Return damage.\nParrying restores 18 HP.");
                case RelicId.SiphonEcho: return Loc.T("감각을 1단 이상 차단한 상태에서 입힌 피해의\n18%만큼 자신의 체력을 즉시 흡수합니다.", "Heal for 18% of all damage dealt while\nany sense is sacrificed (Tier 1+).");
                case RelicId.SolarCore: return Loc.T("화염탄 비행 속도 +25%, 폭발 반경 +35%.\n화염 검기의 사거리와 폭도 넓어집니다.", "+25% Fireball speed, +35% Blast radius.\nWider and longer Flame Slash waves.");
                case RelicId.IronPoise: return Loc.T("최대 체력 +35 (즉시 회복), 방어 경감 강화.\n방향 회피(F) 재사용 시간이 30% 줄어듭니다.", "+35 Max HP (healed immediately), stronger guard.\n-30% Dash cooldown.");
                case RelicId.FinalSilence: return Loc.T("이중 차단 일섬 피해 +50%.\n일섬 적중 시 모든 재사용 초기화 및 체력 +40.", "+50% Double-Sacrifice Gambit damage.\nLanding Gambit resets all cooldowns & heals +40.");
                case RelicId.PhantomStep: return Loc.T("완벽 회피(F) 성공 시 화염 재사용 즉시 초기화.\n직후 반격 공격 피해가 50% 증폭됩니다.", "Perfect Dodge (F) instantly resets Flame cooldown\nand empowers your next counterattack by +50%.");
                case RelicId.FlameNova: return Loc.T("화상 상태의 적을 처치하면 주변 4.8m에\n피해 65의 연쇄 화염 폭발을 일으킵니다.", "Slaying a burning foe triggers a 4.8m\nchain fire explosion dealing 65 damage.");
                case RelicId.WindShield: return Loc.T("비행 중 받는 모든 피해 45% 감소.\n착지 시 주변 적을 밀치는 돌풍 충격파 발생.", "Take 45% less damage while airborne.\nLanding triggers a knockback wind shockwave.");
                default: return Loc.T("스타일 랭크 A 이상일 때 모든 피해 +25%,\nS 랭크 이상일 때 모든 피해 +40%!", "+25% all damage at Style Rank A,\n+40% all damage at Style Rank S or SS!");
            }
        }

        public static bool Has(Fighter p, RelicId id)
        {
            return p != null && (p.Relics & (1 << (int)id)) != 0;
        }

        public static int Count(Fighter p)
        {
            if (p == null) return 0;
            int n = 0, m = p.Relics;
            for (int i = 0; i < Total; i++)
                if ((m & (1 << i)) != 0) n++;
            return n;
        }
    }

    // 스타일 랭크 계산 헬퍼
    public static class StyleRank
    {
        public static readonly string[] Letters = { "D", "C", "B", "A", "S", "SS" };
        public static readonly int[] Thresholds = { 0, 120, 280, 480, 720, 980 };
        public static readonly int[] Colors = { 0x9AA8A1, 0x8BC4B8, 0x7FD6E0, 0xF2C97D, 0xF58453, 0xFF5E6C };

        public static string Title(int grade)
        {
            switch (grade)
            {
                case 0: return Loc.T("고요", "Still");
                case 1: return Loc.T("여운", "Trace");
                case 2: return Loc.T("공명", "Resonant");
                case 3: return Loc.T("열화", "Blazing");
                case 4: return Loc.T("천공", "Ascendant");
                default: return Loc.T("잔향극의", "MYTHIC");
            }
        }

        public static int Grade(float meter)
        {
            for (int i = Thresholds.Length - 1; i >= 0; i--)
                if (meter >= Thresholds[i]) return i;
            return 0;
        }

        public static float Progress(float meter)
        {
            int g = Grade(meter);
            if (g >= Thresholds.Length - 1) return 1f;
            float lo = Thresholds[g], hi = Thresholds[g + 1];
            return Room.Clamp((meter - lo) / (hi - lo), 0, 1);
        }
    }

    // 7관문 서사 캠페인 정의 및 아키타입 정보
    public static class Campaign
    {
        public const int TotalStages = 7;

        public sealed class StageInfo
        {
            public readonly int Site;
            public readonly string TitleKo, TitleEn, SubKo, SubEn;
            public readonly Archetype[] Enemies;
            public readonly int[] Hps;
            public readonly int Difficulty;
            public StageInfo(int site, string tKo, string tEn, string sKo, string sEn, Archetype[] enemies, int[] hps, int difficulty)
            {
                Site = site; TitleKo = tKo; TitleEn = tEn; SubKo = sKo; SubEn = sEn;
                Enemies = enemies; Hps = hps; Difficulty = difficulty;
            }
        }

        public static readonly StageInfo[] Stages =
        {
            new StageInfo(0, "제1관문 · 잿빛의 문턱", "STAGE 1 · ASH THRESHOLD",
                "눈을 감으면 불이 깨어나고, 귀를 막으면 바람이 너를 든다.", "Close your eyes to wake the flame; mute the world to take flight.",
                new Archetype[] { Archetype.AshBlader }, new int[] { 130 }, 1),
            new StageInfo(1, "제2관문 · 홍염의 회랑", "STAGE 2 · CRIMSON GALLERY",
                "날아오는 불꽃을 두려워 마라 — 청각 2단으로 베어 되돌려라.", "Fear not incoming fire — mute to Tier 2 and Wind-Return it.",
                new Archetype[] { Archetype.Pyromancer, Archetype.AshBlader }, new int[] { 120, 115 }, 1),
            new StageInfo(2, "제3관문 · 침수된 창공", "STAGE 3 · SUNKEN SKY",
                "물이 발목을 잡는다 — 하늘을 빼앗고 공중에서 내려쳐라.", "Flooded floors slow you down — claim the air and dive-strike.",
                new Archetype[] { Archetype.SkyDancer, Archetype.SkyDancer }, new int[] { 130, 125 }, 2),
            new StageInfo(3, "제4관문 · 천공의 염제 (MID-BOSS)", "STAGE 4 · FLAME SOVEREIGN (MID-BOSS)",
                "화염과 비행을 동시에 다루는 종루의 선봉장 '비천화'", "Bicheonhwa — Master of triple flame volleys and aerial supremacy",
                new Archetype[] { Archetype.FlameSovereign }, new int[] { 270 }, 2),
            new StageInfo(0, "제5관문 · 강철의 수문", "STAGE 5 · IRON BASTION",
                "강철 방패는 평범한 검을 튕겨낸다 — 업화(시각 2~3단)로 녹여라.", "Steel shrugs off bare steel — sacrifice sight to shatter their guard.",
                new Archetype[] { Archetype.IronWarden, Archetype.Pyromancer }, new int[] { 215, 135 }, 2),
            new StageInfo(1, "제6관문 · 그림자의 회랑", "STAGE 6 · CORRIDOR OF SHADES",
                "어둠 속 빠른 그림자는 잔상 회피(F)와 음파로 베어라.", "Outpace agile shadows with Perfect Dodge (F) and echolocation.",
                new Archetype[] { Archetype.ShadeHunter, Archetype.SkyDancer }, new int[] { 145, 150 }, 3),
            new StageInfo(3, "최종관문 · 무감각의 종지기 (FINAL BOSS)", "FINAL STAGE · THE SENSELESS BELLKEEPER",
                "종이 울린다 — 스스로 모든 감각을 버린 종루의 수호자와 결전하라.", "The bronze bell tolls — face the two-phase master of absolute silence.",
                new Archetype[] { Archetype.BellKeeper }, new int[] { 380 }, 3)
        };

        public static bool IsBoss(byte archetype)
        {
            return archetype == (byte)Archetype.BellKeeper || archetype == (byte)Archetype.FlameSovereign;
        }

        public static string ArchetypeName(Archetype a)
        {
            switch (a)
            {
                case Archetype.AshBlader: return Loc.T("잿빛 검객", "Ash Blader");
                case Archetype.Pyromancer: return Loc.T("홍염 사수", "Pyromancer");
                case Archetype.SkyDancer: return Loc.T("비천 쌍검", "Sky Dancer");
                case Archetype.IronWarden: return Loc.T("철갑 파수꾼", "Iron Warden");
                case Archetype.ShadeHunter: return Loc.T("그림자 사냥꾼", "Shade Hunter");
                case Archetype.FlameSovereign: return Loc.T("천공의 염제 · 비천화", "Flame Sovereign");
                case Archetype.BellKeeper: return Loc.T("무감각의 종지기", "Senseless Bellkeeper");
                default: return Loc.T("결투사", "Duelist");
            }
        }

        public static int ArchetypeColor(Archetype a, int fallbackId)
        {
            switch (a)
            {
                case Archetype.AshBlader: return 0x8BA69E;
                case Archetype.Pyromancer: return 0xF06E42;
                case Archetype.SkyDancer: return 0x5AD2C5;
                case Archetype.IronWarden: return 0xC9A76A;
                case Archetype.ShadeHunter: return 0x8D74C7;
                case Archetype.FlameSovereign: return 0xFF6B3D;
                case Archetype.BellKeeper: return 0xFFB84D;
                default: return Room.Colors[fallbackId % 3];
            }
        }
    }

    public partial class Arena
    {
        int noteId;
        readonly Random relicRng = new Random(202612);
        float bossPhasePulseAt, bossSpecialAt, ashSidestepAt, ashStepCueAt;
        int ashSidestepDir = 1;
        public MetaBonuses Meta = MetaBonuses.Default();
        public bool HitstopEnabled;

        // 히트스톱(실시간 경직 프레임) 요청 — 오프라인 액션 손맛 핵심!
        internal void TriggerHitstop(float duration)
        {
            if (HitstopEnabled || State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless)
                State.HitstopRemaining = Math.Max(State.HitstopRemaining, duration);
        }

        internal void MarkRunAchieve(AchieveId id)
        {
            State.RunAchieves |= 1 << (int)id;
        }

        // 캠페인(시련의 종루 · 7관문) 시작
        public void StartGauntlet(MetaBonuses? bonuses = null)
        {
            Meta = bonuses.HasValue ? bonuses.Value : MetaBonuses.Default();
            State.Lesson = Lesson.None;
            State.Rule = Rule.Gauntlet;
            State.Stage = 1;
            State.Ascension = Meta.Ascension;
            State.Site = Campaign.Stages[0].Site;
            State.Difficulty = Campaign.Stages[0].Difficulty;
            State.TargetScore = Campaign.TotalStages;
            State.AwaitingRelic = false;
            State.StyleMeter = 0;
            State.StylePoints = 0;
            State.StyleCombo = 0;
            State.BestRank = 0;
            State.TotalScore = 0;
            State.TotalKills = 0;
            State.SlowmoUntil = 0;
            State.HitstopRemaining = 0;
            State.RunAchieves = 0;
            State.ShardsAwarded = 0;
            State.Notes.Clear();
            int startHp = 135 + Meta.BonusHp;
            int startRelics = Meta.StartWithRelic ? (1 << relicRng.Next(Relics.Total)) : 0;
            State.Fighters[0] = new Fighter { Id = 0, Bot = false, MaxHp = startHp, Hp = startHp, Weapons = 1, Relics = startRelics, CallSign = Loc.T("나", "YOU") };
            State.Fighters[1] = null;
            State.Fighters[2] = null;
            State.Match++;
            State.Round = 0;
            SetupCampaignStage();
        }

        // 무한 잔향(웨이브 서바이벌) 시작
        public void StartEndless(int site, MetaBonuses? bonuses = null)
        {
            Meta = bonuses.HasValue ? bonuses.Value : MetaBonuses.Default();
            State.Lesson = Lesson.None;
            State.Rule = Rule.Endless;
            State.Stage = 1;
            State.Ascension = Meta.Ascension;
            State.Site = Math.Max(0, Math.Min(Venue.BellCourt, site));
            State.Difficulty = 1;
            State.TargetScore = 99;
            State.AwaitingRelic = false;
            State.StyleMeter = 0;
            State.StylePoints = 0;
            State.StyleCombo = 0;
            State.BestRank = 0;
            State.TotalScore = 0;
            State.TotalKills = 0;
            State.SlowmoUntil = 0;
            State.HitstopRemaining = 0;
            State.RunAchieves = 0;
            State.ShardsAwarded = 0;
            State.Notes.Clear();
            int startHp = 140 + Meta.BonusHp;
            int startRelics = Meta.StartWithRelic ? (1 << relicRng.Next(Relics.Total)) : 0;
            State.Fighters[0] = new Fighter { Id = 0, Bot = false, MaxHp = startHp, Hp = startHp, Weapons = 1, Relics = startRelics, CallSign = Loc.T("나", "YOU") };
            State.Fighters[1] = null;
            State.Fighters[2] = null;
            State.Match++;
            State.Round = 0;
            SetupCampaignStage();
        }

        float AscensionHpMult()
        {
            int a = State.Ascension;
            return a <= 0 ? 1f : a == 1 ? 1.20f : a == 2 ? 1.30f : a == 3 ? 1.40f : a == 4 ? 1.50f : 1.65f;
        }

        internal float AscensionEnemyDmgMult()
        {
            int a = State.Ascension;
            return a <= 0 ? 1f : a == 1 ? 1.15f : a == 2 ? 1.22f : a == 3 ? 1.28f : a == 4 ? 1.36f : 1.45f;
        }

        void SetupCampaignStage()
        {
            Fighter hero = State.Fighters[0];
            int savedRelics = hero.Relics;
            int savedHp = hero.Hp;
            int savedMaxHp = hero.MaxHp;
            int savedScore = hero.Score;
            int savedKills = hero.Knockouts;
            int savedDamage = hero.Damage;
            int savedParries = hero.Parries;
            int savedBursts = hero.Bursts;
            float savedUltCharge = hero.UltCharge;
            SenseStats savedStats = hero.Stats;
            float hpMult = AscensionHpMult();

            if (State.Rule == Rule.Gauntlet)
            {
                var spec = Campaign.Stages[Math.Max(0, Math.Min(Campaign.TotalStages - 1, State.Stage - 1))];
                State.Site = spec.Site;
                State.Difficulty = Math.Min(3, spec.Difficulty + (State.Ascension >= 2 ? 1 : 0));
                State.StageTitle = Loc.T(spec.TitleKo, spec.TitleEn);
                State.StageSubtitle = Loc.T(spec.SubKo, spec.SubEn);
                State.Fighters[1] = null;
                State.Fighters[2] = null;
                for (int i = 0; i < spec.Enemies.Length && i < 2; i++)
                {
                    Archetype kind = spec.Enemies[i];
                    int hp = (int)(spec.Hps[i] * hpMult);
                    State.Fighters[i + 1] = new Fighter
                    {
                        Id = i + 1,
                        Bot = true,
                        Archetype = (byte)kind,
                        MaxHp = hp,
                        Hp = hp,
                        CallSign = Campaign.ArchetypeName(kind)
                    };
                }
            }
            else if (State.Rule == Rule.Endless)
            {
                int wave = State.Stage;
                bool bossWave = wave % 3 == 0;
                State.Difficulty = Math.Min(3, (wave - 1) / 2 + (State.Ascension >= 2 ? 1 : 0));
                State.StageTitle = bossWave
                    ? Loc.T("제" + wave + "웨이브 · 종루의 심판 (BOSS)", "WAVE " + wave + " · BOSS JUDGEMENT")
                    : Loc.T("제" + wave + "웨이브 · 밀려오는 잔향", "WAVE " + wave + " · RISING ECHOES");
                State.StageSubtitle = bossWave
                    ? Loc.T("강화된 보스 개체가 강림합니다", "An empowered Boss descends into the arena")
                    : Loc.T("모든 적을 처치하고 다음 각인을 선택하세요", "Defeat all foes to claim your next Relic");
                State.Fighters[1] = null;
                State.Fighters[2] = null;
                if (bossWave)
                {
                    Archetype bKind = (wave / 3) % 2 == 1 ? Archetype.FlameSovereign : Archetype.BellKeeper;
                    int bossHp = (int)((260 + wave * 36) * hpMult);
                    State.Fighters[1] = new Fighter
                    {
                        Id = 1,
                        Bot = true,
                        Archetype = (byte)bKind,
                        MaxHp = bossHp,
                        Hp = bossHp,
                        CallSign = Campaign.ArchetypeName(bKind) + " Lv." + (wave / 3)
                    };
                    if (wave >= 6)
                    {
                        Archetype escort = (Archetype)(1 + (wave % 5));
                        int eHp = (int)((115 + wave * 10) * hpMult);
                        State.Fighters[2] = new Fighter
                        {
                            Id = 2,
                            Bot = true,
                            Archetype = (byte)escort,
                            MaxHp = eHp,
                            Hp = eHp,
                            CallSign = Campaign.ArchetypeName(escort)
                        };
                    }
                }
                else
                {
                    Archetype[] pool = { Archetype.AshBlader, Archetype.Pyromancer, Archetype.SkyDancer, Archetype.IronWarden, Archetype.ShadeHunter };
                    int count = wave == 1 ? 1 : 2;
                    for (int i = 0; i < count; i++)
                    {
                        Archetype kind = pool[(wave * 2 + i * 3) % pool.Length];
                        int hp = (int)(((kind == Archetype.IronWarden ? 170 : 115) + wave * 12) * hpMult);
                        State.Fighters[i + 1] = new Fighter
                        {
                            Id = i + 1,
                            Bot = true,
                            Archetype = (byte)kind,
                            MaxHp = hp,
                            Hp = hp,
                            CallSign = Campaign.ArchetypeName(kind)
                        };
                    }
                }
            }

            BeginRound();

            // 주인공은 캠페인/무한에서 '순수 검 + 감각(화염/비행)' 정체성에 집중!
            hero = State.Fighters[0];
            hero.Relics = savedRelics;
            hero.MaxHp = savedMaxHp;
            float healRatio = State.Ascension >= 3 ? .30f : .45f;
            hero.Hp = State.Stage == 1 ? savedMaxHp : Math.Min(savedMaxHp, Math.Max(savedHp, 1) + (int)(savedMaxHp * healRatio));
            hero.Score = savedScore;
            hero.Knockouts = savedKills;
            hero.Damage = savedDamage;
            hero.Parries = savedParries;
            hero.Bursts = savedBursts;
            hero.UltCharge = savedUltCharge;
            hero.Stats = savedStats;
            hero.Weapons = 1; // 순수 검 + 감각 화염/비행!
            hero.Weapon = 0;
            hero.CallSign = Loc.T("나", "YOU");

            for (int i = 1; i <= 2; i++)
            {
                Fighter enemy = State.Fighters[i];
                if (enemy == null) continue;
                enemy.Hp = enemy.MaxHp;
                enemy.BossPhase = (byte)(State.Ascension >= 5 && enemy.Archetype == (byte)Archetype.BellKeeper ? 1 : 0);
                Archetype a = (Archetype)enemy.Archetype;
                enemy.Weapons = a == Archetype.ShadeHunter ? 7 : a == Archetype.Pyromancer ? 3 : 1;
                if (a == Archetype.IronWarden) enemy.Poise = 165;
                if (Campaign.IsBoss(enemy.Archetype)) enemy.Poise = 150;
            }

            State.StageBannerUntil = State.Time + 3.4f;
            State.AwaitingRelic = false;
            State.Until = State.Time + 1.9f;
            bossSpecialAt = State.Time + 4.5f;
            ashSidestepAt = ashStepCueAt = -10f;
            ashSidestepDir = 1;
            Emit(hero, SoundKind.BellToll, 0, 0, 2.5f);
        }

        // 관문 클리어 시 각인 선택지 3개 생성
        void OpenRelicChoices()
        {
            Fighter hero = State.Fighters[0];
            var available = new List<int>();
            for (int i = 0; i < Relics.Total; i++)
                if ((hero.Relics & (1 << i)) == 0)
                    available.Add(i);

            if (available.Count == 0)
            {
                hero.Hp = Math.Min(hero.MaxHp, hero.Hp + 50);
                State.Stage++;
                SetupCampaignStage();
                return;
            }

            for (int i = available.Count - 1; i > 0; i--)
            {
                int j = relicRng.Next(i + 1);
                int tmp = available[i];
                available[i] = available[j];
                available[j] = tmp;
            }

            for (int k = 0; k < 3; k++)
                State.RelicChoices[k] = k < available.Count ? available[k] : -1;

            State.AwaitingRelic = true;
            State.Phase = Phase.RoundOver;
            State.Until = State.Time + 9999f;
            Emit(hero, SoundKind.StageClear, hero.X, hero.Z, hero.Altitude + 1.5f);
        }

        public bool PickRelic(int slot)
        {
            if (!State.AwaitingRelic || slot < 0 || slot >= 3)
                return false;
            int id = State.RelicChoices[slot];
            if (id < 0 || id >= Relics.Total)
                return false;
            Fighter hero = State.Fighters[0];
            hero.Relics |= 1 << id;
            if (id == (int)RelicId.IronPoise)
            {
                hero.MaxHp += 35;
                hero.Hp = Math.Min(hero.MaxHp, hero.Hp + 35);
            }
            if (Relics.Count(hero) >= 5)
                MarkRunAchieve(AchieveId.RelicCollector);
            Emit(hero, SoundKind.RelicPick, hero.X, hero.Z, hero.Altitude + 1.2f);
            State.AwaitingRelic = false;
            State.Stage++;
            if (State.Rule == Rule.Endless)
            {
                if (State.Stage >= 5) MarkRunAchieve(AchieveId.EndlessWave5);
                if (State.Stage >= 10) MarkRunAchieve(AchieveId.EndlessWave10);
            }
            SetupCampaignStage();
            return true;
        }

        // 스타일 점수 및 콜아웃 추가 + 업적 체크
        internal void AwardStyle(Fighter p, int points, string label, int color)
        {
            if (p == null || p.Bot) return;
            int before = StyleRank.Grade(State.StyleMeter);
            State.StyleCombo++;
            float mult = 1f + Math.Min(1.0f, State.StyleCombo * .06f);
            int gained = (int)(points * mult);
            State.StylePoints += gained;
            State.TotalScore += gained;
            State.StyleMeter = Math.Min(1200f, State.StyleMeter + points);
            State.StyleDecayAt = State.Time + 4.4f;
            int after = StyleRank.Grade(State.StyleMeter);
            if (after > State.BestRank) State.BestRank = after;
            if (after >= 3) MarkRunAchieve(AchieveId.StyleA);
            if (after >= 4) MarkRunAchieve(AchieveId.StyleS);
            if (after >= 5) MarkRunAchieve(AchieveId.StyleSS);
            if (after > before)
                Emit(p, SoundKind.StyleUp, p.X, p.Z, p.Altitude + 1.4f);

            AddNote(label + " +" + gained, gained, color, p.X, p.Altitude + 1.5f, p.Z, true);
        }

        internal void AddDamageNote(float x, float y, float z, int amount, int color, string tag = "")
        {
            string txt = tag == "" ? amount.ToString() : tag + " " + amount;
            AddNote(txt, amount, color, x, y, z, false);
        }

        void AddNote(string label, int val, int color, float x, float y, float z, bool isStyle)
        {
            State.Notes.Add(new CombatNote
            {
                Id = ++noteId,
                Label = label,
                Value = val,
                Color = color,
                X = x,
                Y = y,
                Z = z,
                Time = State.Time,
                IsStyle = isStyle
            });
            if (State.Notes.Count > 24)
                State.Notes.RemoveAt(0);
        }

        // 완벽한 회피(Perfect Dodge / 잔상 회피) 체크: 적 공격 직전이나 화염탄 직전 F 입력!
        internal bool CheckPerfectDodge(Fighter p)
        {
            if (p == null || p.Bot) return false;
            bool dodged = false;
            foreach (var foe in State.Fighters)
            {
                if (foe == null || foe == p || !foe.Alive) continue;
                if (foe.Windup != Strike.None && foe.StrikeAt > State.Time && foe.StrikeAt - State.Time <= .25f)
                {
                    float d = Room.Len(foe.X - p.X, foe.Z - p.Z);
                    if (d < (foe.Windup == Strike.Shot || foe.Windup == Strike.Flame ? 14f : 4.5f))
                    {
                        dodged = true;
                        break;
                    }
                }
            }
            if (!dodged)
            {
                foreach (var b in State.Flames)
                {
                    if (b.Owner == p.Id) continue;
                    float dx = p.X - b.X, dz = p.Z - b.Z;
                    if (Room.Len(dx, dz) < 3.0f && dx * b.VX + dz * b.VZ > 0)
                    {
                        dodged = true;
                        break;
                    }
                }
            }
            if (!dodged) return false;
            p.PerfectDodges++;
            p.CounterUntil = State.Time + 1.35f;
            if (Relics.Has(p, RelicId.PhantomStep))
            {
                p.FlameReady = State.Time;
                p.PhantomEmpoweredUntil = State.Time + 2.5f;
            }
            if (HitstopEnabled || State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless)
                State.SlowmoUntil = State.Time + .24f;
            TriggerHitstop(.045f);
            Emit(p, SoundKind.PerfectDodge, p.X, p.Z, p.Altitude + 1.1f);
            AwardStyle(p, 220, Loc.T("잔상 회피!", "PHANTOM DODGE!"), 0x6CE6FF);
            MarkRunAchieve(AchieveId.PerfectEvade);
            return true;
        }

        // 화상 DoT, 스타일 감쇠, 보스 2페이즈 & 특수 패턴(삼연 화염탄 부채꼴)
        void UpdateSensoryCombatExtras(float dt)
        {
            State.Notes.RemoveAll(n => State.Time - n.Time > (n.IsStyle ? 2.4f : .95f));

            if (State.StyleMeter > 0 && State.Time > State.StyleDecayAt)
            {
                State.StyleMeter = Math.Max(0, State.StyleMeter - 54f * dt);
                if (State.StyleMeter <= 0.1f) State.StyleCombo = 0;
            }

            foreach (var f in State.Fighters)
            {
                if (f == null || !f.Alive) continue;
                // 잿빛 검객(1관문 포함): 피격 직후 측면으로 한 걸음(약 3.2m) 빗겨나며 착지 지점에 발소리 파동 1회!
                if (f.Bot && f.Archetype == (byte)Archetype.AshBlader && State.Phase == Phase.Playing)
                {
                    if (ashStepCueAt > 0 && State.Time >= ashStepCueAt)
                    {
                        ashStepCueAt = -10f;
                        Emit(f, SoundKind.Metal, f.X, f.Z, f.Altitude + .06f, f.Yaw);
                    }
                    Fighter hero = State.Fighters[0];
                    if (hero != null && hero.Alive && State.Time - f.LastHit >= 0 && State.Time - f.LastHit <= .15f &&
                        State.Time >= ashSidestepAt && f.StunUntil <= State.Time && f.DashUntil <= State.Time)
                    {
                        float toX = hero.X - f.X, toZ = hero.Z - f.Z, d = Room.Len(toX, toZ);
                        if (d > .5f)
                        {
                            float perpX = -toZ / d, perpZ = toX / d;
                            int dir = ashSidestepDir;
                            if (!Room.CanStand(f.X + perpX * dir * 2.4f, f.Z + perpZ * dir * 2.4f, .35f, State.Site, f.Altitude))
                                dir = -dir;
                            ashSidestepDir = -dir;
                            f.DashX = perpX * dir;
                            f.DashZ = perpZ * dir;
                            f.DashY = 0;
                            f.DashUntil = State.Time + .24f;
                            ashSidestepAt = State.Time + 2.15f;
                            ashStepCueAt = State.Time + .23f; // 옆으로 피하며 발 디딘 자리에 금속 파동 1회
                            Emit(f, SoundKind.Dash, f.X, f.Z, f.Altitude + .5f, Room.Angle(f.DashX, f.DashZ));
                        }
                    }
                }
                if (f.BurnUntil > State.Time && State.Time >= f.BurnTickAt)
                {
                    f.BurnTickAt = State.Time + .56f;
                    int tickDmg = Math.Max(2, f.BurnPower);
                    int floor = State.Lesson != Lesson.None && State.Lesson != Lesson.Pressure ? 1 : 0;
                    int dealt = Math.Min(Math.Max(0, f.Hp - floor), tickDmg);
                    if (dealt > 0)
                    {
                        f.Hp -= dealt;
                        f.LastHit = State.Time;
                        Emit(f, SoundKind.BurnTick, f.X, f.Z, f.Altitude + 1.0f);
                        AddDamageNote(f.X, f.Altitude + 1.85f, f.Z, dealt, 0xFF8B4A, Loc.T("화상", "BURN"));
                        if (f.BurnOwner >= 0 && f.BurnOwner < 3 && State.Fighters[f.BurnOwner] != null)
                        {
                            var attacker = State.Fighters[f.BurnOwner];
                            attacker.Damage += dealt;
                            attacker.Stats.FireDamage += dealt;
                            if (!f.Alive)
                                CreditKill(attacker, f, false);
                        }
                    }
                }

                // 보스 2페이즈 각성 (HP 50% 이하 — 무감각의 종지기 / 천공의 염제)
                if (Campaign.IsBoss(f.Archetype) && f.BossPhase == 0 && f.Hp <= f.MaxHp / 2 && State.Phase == Phase.Playing)
                {
                    f.BossPhase = 1;
                    f.Poise = 185;
                    bossPhasePulseAt = State.Time;
                    bool isBell = f.Archetype == (byte)Archetype.BellKeeper;
                    State.StageTitle = isBell ? Loc.T("무감각의 종지기 · 제2위상", "BELLKEEPER · PHASE II") : Loc.T("천공의 염제 · 홍염 각성", "FLAME SOVEREIGN · AWAKENED");
                    State.StageSubtitle = isBell ? Loc.T("종이 울립니다 — 보스가 삼연 화염과 이중 차단을 개방합니다!", "The bell rings — Triple Flame & Double Silence unleashed!") : Loc.T("염제가 창공으로 솟아올라 삼연 화염탄을 퍼붓습니다!", "Flame Sovereign ascends and unleashes Triple Flame Volleys!");
                    State.StageBannerUntil = State.Time + 3.2f;
                    State.SlowmoUntil = State.Time + .38f;
                    TriggerHitstop(.075f);
                    Emit(f, SoundKind.BellToll, f.X, f.Z, f.Altitude + 2.0f);
                    Emit(f, SoundKind.BossPulse, f.X, f.Z, f.Altitude + 1.0f);
                    Fighter hero = State.Fighters[0];
                    if (hero != null && hero.Alive && Room.Len(hero.X - f.X, hero.Z - f.Z) < 6.5f)
                        QueuePush(f, hero, 14f, false);
                }

                // 보스 고유 패턴: 삼연 화염탄 부채꼴 발사 (Triple Flame Fan)
                if (Campaign.IsBoss(f.Archetype) && State.Phase == Phase.Playing && State.Time >= bossSpecialAt && f.Windup == Strike.None)
                {
                    Fighter hero = State.Fighters[0];
                    if (hero != null && hero.Alive && (f.Archetype == (byte)Archetype.FlameSovereign || f.BossPhase > 0))
                    {
                        float dx = hero.X - f.X, dz = hero.Z - f.Z, dist = Room.Len(dx, dz);
                        if (dist > 3.5f && dist < 15.5f && Field.Clear(f.X, f.Altitude + 1.4f, f.Z, hero.X, hero.Altitude + 1.2f, hero.Z, State.Site))
                        {
                            bossSpecialAt = State.Time + (f.BossPhase > 0 ? 5.6f : 7.4f);
                            float aimYaw = Room.Angle(dx, dz);
                            float aimPitch = (float)Math.Atan2((hero.Altitude + 1.1f) - (f.Altitude + 1.38f), Math.Max(1f, dist));
                            f.Sight = 2; f.SightPower = 2;
                            Emit(f, SoundKind.FireCast, f.X, f.Z, f.Altitude + 1.38f, aimYaw).Variant = 2;
                            for (int fan = -1; fan <= 1; fan++)
                            {
                                float ay = aimYaw + fan * .20f;
                                float sp = Powers.BoltSpeed(2) * .88f;
                                float vx = Room.Sin(ay) * Room.Cos(aimPitch) * sp;
                                float vy = Room.Sin(aimPitch) * sp;
                                float vz = Room.Cos(ay) * Room.Cos(aimPitch) * sp;
                                State.Flames.Add(new Fireball { Id = ++eventId, Owner = f.Id, Tier = 2, X = f.X, Y = f.Altitude + 1.38f, Z = f.Z, VX = vx, VY = vy, VZ = vz, Left = Powers.Range[2] });
                            }
                        }
                    }
                }
            }
        }

        // 처치 공통 처리 (업적 · 불꽃 연쇄 각인 · 스타일 · 히트스톱)
        internal void CreditKill(Fighter attacker, Fighter victim, bool isBurst)
        {
            attacker.Knockouts++;
            if (!attacker.Bot)
            {
                State.TotalKills++;
                MarkRunAchieve(AchieveId.FirstBlood);
                if (attacker.SightPower == 3) MarkRunAchieve(AchieveId.BlindHunter);
                if (attacker.WingTier == 3) MarkRunAchieve(AchieveId.SkyLord);
                if (isBurst) MarkRunAchieve(AchieveId.DoubleSilence);
                if (victim.Archetype == (byte)Archetype.FlameSovereign) MarkRunAchieve(AchieveId.MidBossSlayer);
                if (victim.Archetype == (byte)Archetype.BellKeeper) MarkRunAchieve(AchieveId.BellKeeperSlayer);

                // 오버워치 겐지 핵심 시너지: 적 처치 시 질풍참(Shift/F) 쿨타임 즉시 초기화 + 궁극기 +18%!
                attacker.DashReady = State.Time;
                attacker.LastDashReset = State.Time;
                if (attacker.UltUntil <= State.Time)
                    attacker.UltCharge = Math.Min(100f, attacker.UltCharge + 18f);

                TriggerHitstop(Campaign.IsBoss(victim.Archetype) ? .115f : .080f);
                AwardStyle(attacker, Campaign.IsBoss(victim.Archetype) ? 900 : 320,
                    Campaign.IsBoss(victim.Archetype) ? Loc.T("보스 격파! · 질풍참 초기화", "BOSS SLAIN! · DASH RESET") : Loc.T("격파! · 질풍참 초기화", "ELIMINATED! · DASH RESET"), 0xFF6E5C);

                // 불꽃 연쇄 각인: 화상 상태 적 처치 시 주변 4.8m 화염 폭발!
                if (Relics.Has(attacker, RelicId.FlameNova) && victim.BurnUntil > State.Time)
                {
                    Emit(attacker, SoundKind.Airburst, victim.X, victim.Z, victim.Altitude + 1.0f).Variant = 3;
                    foreach (var other in State.Fighters)
                    {
                        if (other == null || other == attacker || other == victim || !other.Alive) continue;
                        if (Room.Len(other.X - victim.X, other.Z - victim.Z) <= 4.8f)
                        {
                            hits[attacker.Id, other.Id] += 65;
                            flameHits[attacker.Id, other.Id] += 65;
                            ApplyBurn(attacker, other, 2);
                        }
                    }
                    AwardStyle(attacker, 240, Loc.T("불꽃 연쇄 폭발!", "CHAIN NOVA!"), 0xFF7B3D);
                }
            }
            if (isBurst) attacker.Bursts++;
        }

        // 화상 부여 헬퍼 (서고 업화 숙련 + 업화의 검 각인 반영)
        internal void ApplyBurn(Fighter attacker, Fighter victim, int tier)
        {
            if (attacker == null || victim == null || !victim.Alive || tier <= 0) return;
            float basePower = (tier == 1 ? 4 : tier == 2 ? 6 : 8) * (attacker.Bot ? 1f : Meta.FireMult);
            if (Relics.Has(attacker, RelicId.EmberBlade)) basePower *= 1.35f;
            victim.BurnOwner = attacker.Id;
            victim.BurnPower = Math.Max(victim.BurnPower, (int)Math.Ceiling(basePower));
            victim.BurnUntil = State.Time + (Relics.Has(attacker, RelicId.EmberBlade) ? 3.0f : 2.35f);
            if (victim.BurnTickAt < State.Time)
                victim.BurnTickAt = State.Time + .55f;
        }

        // 3타 마무리 / 궁극기 각성 / 시각 2~3단 검격 시 전방 '화염 검기(Flame Slash)' 발사
        void ReleaseFlameSlash(Fighter p, int forcedTier = -1)
        {
            int tier = forcedTier > 0 ? forcedTier : p.SightPower;
            if (tier < 1) return;
            float range = (tier >= 3 ? 11.5f : tier == 2 ? 7.6f : 5.8f) * (Relics.Has(p, RelicId.SolarCore) ? 1.25f : 1f);
            float dx = Room.Sin(p.StrikeYaw) * Room.Cos(p.StrikePitch);
            float dz = Room.Cos(p.StrikeYaw) * Room.Cos(p.StrikePitch);
            float dy = Room.Sin(p.StrikePitch);
            float eye = p.Altitude + 1.22f;
            float wall = Powers.Obstacle(p.X, eye, p.Z, dx, dy, dz, range, State.Site);
            var cue = Emit(p, SoundKind.FlameSlash, p.X, p.Z, eye, p.StrikeYaw);
            cue.Variant = tier;
            cue.EndX = p.X + dx * wall;
            cue.EndY = eye + dy * wall;
            cue.EndZ = p.Z + dz * wall;

            float rawF = (tier >= 3 ? 44 : tier == 2 ? 28 : 20) * (p.Bot ? 1f : Meta.FireMult);
            if (Relics.Has(p, RelicId.EmberBlade)) rawF *= 1.30f;
            int raw = (int)Math.Ceiling(rawF);

            foreach (var q in State.Fighters)
            {
                if (q == null || q == p || !q.Alive) continue;
                float rx = q.X - p.X, rz = q.Z - p.Z, along = rx * dx + rz * dz;
                if (along < 1.1f || along > wall) continue;
                float side = Math.Abs(rx * dz - rz * dx);
                float hitY = eye + dy * along;
                float width = Relics.Has(p, RelicId.SolarCore) ? 1.05f : .82f;
                if (side > width || hitY < q.Altitude - .2f || hitY > q.Altitude + 2.05f) continue;
                int finalRaw = (int)Math.Ceiling(raw * (q.MarkedUntil > State.Time ? 1.35f : 1f));
                int dealt = GuardDamage(q, p.X, p.Z, finalRaw, true);
                hits[p.Id, q.Id] += dealt;
                flameHits[p.Id, q.Id] += dealt;
                if (p.SightPower >= 1 || p.UltUntil > State.Time)
                    ApplyBurn(p, q, Math.Max(1, p.SightPower));
                if (!p.Bot)
                {
                    p.LastContactHeavy = true;
                    AwardStyle(p, 110, Loc.T("화염 검기", "FLAME SLASH"), 0xFF9654);
                }
            }
        }

        // 시련/무한 웨이브용 7종 아키타입 AI
        Command ArchetypeBotCommand(Fighter p)
        {
            Command c = BotCommand(p);
            Archetype kind = (Archetype)p.Archetype;
            if (kind == Archetype.Standard) return c;

            Fighter hero = State.Fighters[0];
            if (hero == null || !hero.Alive) return c;
            float dx = hero.X - p.X, dz = hero.Z - p.Z, dist = Room.Len(dx, dz);
            float rhythm = State.Time + botRhythm + p.Id * 1.7f;

            switch (kind)
            {
                case Archetype.AshBlader:
                    c.Weapon = 0; c.Ear = 0;
                    c.Sight = dist < 4.5f && State.Time >= p.FlameReady && (int)(rhythm / 4f) % 2 == 0 ? 1 : 0;
                    break;

                case Archetype.Pyromancer:
                    c.Ear = 0;
                    if (dist < 4.2f) { c.Sight = 1; c.Forward = -.8f; }
                    else if (dist < 13f) c.Sight = (int)(rhythm / 5f) % 3 == 0 ? 3 : 2;
                    else c.Sight = 0;
                    if (p.SightPower > 0 && State.Time >= p.FlameReady && p.Windup == Strike.None && dist < Powers.Range[p.SightPower])
                        c.Cast = lastCast[p.Id] + 1;
                    break;

                case Archetype.SkyDancer:
                    c.Sight = 0; c.Weapon = 0;
                    c.Ear = dist < 12f ? ((int)(rhythm / 4.5f) % 2 == 0 ? 3 : 2) : 1;
                    if (p.EarPower >= 2 && p.WingTier == 0 && State.Time >= p.WingReady && dist < 11f)
                        c.Wing = p.SeenWing + 1;
                    if (p.WingTier >= 2 && p.Altitude > 1.2f && dist < 3.6f)
                    { c.Pitch = -.55f; c.Fire = true; c.Trigger = lastTrigger[p.Id] + 1; }
                    break;

                case Archetype.IronWarden:
                    c.Weapon = 0; c.Ear = 0;
                    if (hero.Windup != Strike.None && dist < 4.8f && State.Time >= p.BrokenUntil) c.Block = true;
                    c.Sight = dist < 4.5f && State.Time >= p.FlameReady ? 1 : 0;
                    break;

                case Archetype.ShadeHunter:
                    c.Ear = 1; c.Sight = 0;
                    c.Weapon = dist < 5.5f && (p.Weapons & 4) != 0 ? 2 : dist > 3.2f && (p.Weapons & 2) != 0 ? 1 : 0;
                    c.Side = Room.Sin(rhythm * 1.4f) >= 0 ? .85f : -.85f;
                    break;

                case Archetype.FlameSovereign:
                    // 제4관문 중간 보스: 화염 + 비행 동시 운용!
                    c.Weapon = 0;
                    c.Sight = p.BossPhase > 0 ? 2 : 1;
                    c.Ear = dist < 13f ? 3 : 2;
                    if (p.EarPower >= 2 && p.WingTier == 0 && State.Time >= p.WingReady)
                        c.Wing = p.SeenWing + 1;
                    if (p.SightPower >= 1 && State.Time >= p.FlameReady && p.Windup == Strike.None && dist < Powers.Range[p.SightPower])
                        c.Cast = lastCast[p.Id] + 1;
                    if (p.WingTier >= 2 && dist < 3.8f && p.Altitude > 1.3f)
                    { c.Pitch = -.50f; c.Fire = true; c.Trigger = lastTrigger[p.Id] + 1; }
                    break;

                case Archetype.BellKeeper:
                    // 최종 보스 무감각의 종지기
                    c.Weapon = 0;
                    int phaseCycle = (int)(rhythm / 3.6f) % 4;
                    if (p.BossPhase == 0)
                    {
                        if (phaseCycle == 0) { c.Sight = 2; c.Ear = 0; }
                        else if (phaseCycle == 1) { c.Sight = 0; c.Ear = 2; }
                        else if (phaseCycle == 2) { c.Sight = 1; c.Ear = 1; }
                        else { c.Sight = 0; c.Ear = 2; }
                        if (p.SightPower >= 1 && State.Time >= p.FlameReady && p.Windup == Strike.None && dist < Powers.Range[p.SightPower])
                            c.Cast = lastCast[p.Id] + 1;
                        if (p.EarPower >= 2 && p.WingTier == 0 && State.Time >= p.WingReady && dist > 3.2f && dist < 11f)
                            c.Wing = p.SeenWing + 1;
                    }
                    else
                    {
                        bool burstWindow = State.Time - bossPhasePulseAt > 4.2f && ((int)(rhythm / 8.5f) % 2 == 1) && dist < 4.0f && !p.GambitSpent;
                        if (burstWindow)
                        {
                            c.Sight = 3; c.Ear = 3;
                            if (p.SightPower == 3 && p.EarPower == 3 && dist < 3.4f)
                            { c.Fire = true; c.Trigger = lastTrigger[p.Id] + 1; }
                        }
                        else if (phaseCycle == 0 || phaseCycle == 2)
                        {
                            c.Sight = 3; c.Ear = 0;
                            if (p.SightPower == 3 && State.Time >= p.FlameReady && p.Windup == Strike.None && dist < 16f)
                                c.Cast = lastCast[p.Id] + 1;
                        }
                        else
                        {
                            c.Sight = 1; c.Ear = 3;
                            if (p.EarPower == 3 && p.WingTier == 0 && State.Time >= p.WingReady)
                                c.Wing = p.SeenWing + 1;
                            if (p.WingTier == 3 && dist < 4.2f)
                            { c.Pitch = -.50f; c.Fire = true; c.Trigger = lastTrigger[p.Id] + 1; }
                        }
                    }
                    break;
            }
            return c;
        }
    }
}
