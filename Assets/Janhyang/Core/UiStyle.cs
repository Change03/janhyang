using System;

namespace Janhyang
{
    public partial class Client
    {
        // 상용 AAA/인디 스타일 다층 글래스 패널 + 1px 내부 광택 + 4코너 L자 브래킷
        static void DrawFrame(ISurface c, float x, float y, float w, float h, int bg, int alpha, int accent, bool brackets = true, int border = 0x2F4644)
        {
            // 미세 드롭 섀도우
            FillRect(c, x + 2, y + 3, w, h, 0x04080A, Math.Min(150, alpha * 2 / 3));
            // 심해 다크 글래스 바디
            FillRect(c, x, y, w, h, bg, alpha);
            // 상단 1px 미세 광택 하이라이트 + 외곽 테두리
            c.Line(x, y, x + w, y, border, 1);
            c.Line(x, y + h, x + w, y + h, 0x1A2827, 1);
            c.Line(x, y, x, y + h, border, 1);
            c.Line(x + w, y, x + w, y + h, border, 1);
            FillRect(c, x + 1, y + 1, w - 2, 1, 0x4E6E69, alpha / 3);

            if (brackets && accent >= 0)
            {
                float b = Math.Min(11f, Math.Min(w, h) * .22f);
                // 좌상 / 우상 / 좌하 / 우하 L자 코너 브래킷
                c.Line(x, y, x + b, y, accent, 2);
                c.Line(x, y, x, y + b, accent, 2);
                c.Line(x + w - b, y, x + w, y, accent, 2);
                c.Line(x + w, y, x + w, y + b, accent, 2);
                c.Line(x, y + h, x + b, y + h, accent, 1.5f);
                c.Line(x, y + h - b, x, y + h, accent, 1.5f);
                c.Line(x + w - b, y + h, x + w, y + h, accent, 1.5f);
                c.Line(x + w, y + h - b, x + w, y + h, accent, 1.5f);
            }
        }

        // 입체 키캡 배지 ([Q], [E], [C], [X], [F], [RMB])
        static void DrawKeycap(ISurface c, string key, float x, float y, float w, float h, int accent, bool active = true)
        {
            FillRect(c, x, y + 2, w, h, 0x070D0F, 210);
            FillRect(c, x, y, w, h, active ? 0x1E2E30 : 0x151E20, 245);
            c.Line(x, y, x + w, y, active ? accent : 0x354644, 1.4f);
            c.Line(x, y + h, x + w, y + h, 0x0C1517, 1.5f);
            c.Line(x, y, x, y + h, active ? 0x3D5956 : 0x283534, 1);
            c.Line(x + w, y, x + w, y + h, active ? 0x3D5956 : 0x283534, 1);
            DrawText(c, key, x, y - 1, w, h, h <= 20 ? 11 : 13, active ? White : Muted, true, 1);
        }

        // 세키로/하데스급 굵은 입체 체력바 (지연 피격 잔상 + 상단 광택 + 끝단 글로우 + 눈금)
        static void DrawVitalBar(ISurface c, float x, float y, float w, float h, float ratio, float trailRatio, int mainCol, int brightCol, int trailCol, int segments)
        {
            float r = Room.Clamp(ratio, 0, 1);
            float tr = Room.Clamp(Math.Max(r, trailRatio), 0, 1);
            // 어두운 오목 트랙
            FillRect(c, x - 1, y - 1, w + 2, h + 2, 0x070D0F, 235);
            FillRect(c, x, y, w, h, 0x162225, 240);
            // 지연 피격 잔상 바 (피격 직후 백금/황금으로 스르르 줄어듦)
            if (tr > r + .003f)
            {
                FillRect(c, x, y, w * tr, h, trailCol, 225);
            }
            // 메인 체력 채움 바 (입체 2단 톤 + 상단 광택)
            float fillW = w * r;
            if (fillW > 1f)
            {
                FillRect(c, x, y, fillW, h, mainCol, 255);
                FillRect(c, x, y, fillW, Math.Max(2f, h * .36f), brightCol, 145);
                FillRect(c, x, y + h - Math.Max(1.5f, h * .20f), fillW, Math.Max(1.5f, h * .20f), 0x091113, 95);
                // 끝단 백열 엣지
                if (r < .995f)
                    FillRect(c, x + fillW - 2, y, 2, h, 0xFFFCE6, 220);
            }
            // 세그먼트 눈금 (비율 즉시 판독)
            if (segments > 1)
            {
                for (int i = 1; i < segments; i++)
                {
                    float tx = x + w * i / segments;
                    FillRect(c, tx, y, 1.5f, h, 0x0A1215, 135);
                }
            }
            // 1px 테두리 프레임
            c.Line(x, y, x + w, y, 0x3D5552, 1);
            c.Line(x, y + h, x + w, y + h, 0x223332, 1);
        }

        // 시각(Q) 기하학 '불타는 눈' 벡터 엠블럼
        static void DrawEyeEmblem(ISurface c, float cx, float cy, float r, int stage, int col, float now)
        {
            int frameCol = stage > 0 ? col : 0x4A5E5B;
            // 아몬드형 눈 외곽 (마름모+곡선 근사)
            float rx = r, ry = r * .58f;
            c.Line(cx - rx, cy, cx, cy - ry, frameCol, stage > 0 ? 2.2f : 1.6f);
            c.Line(cx, cy - ry, cx + rx, cy, frameCol, stage > 0 ? 2.2f : 1.6f);
            c.Line(cx + rx, cy, cx, cy + ry, frameCol, stage > 0 ? 2.2f : 1.6f);
            c.Line(cx, cy + ry, cx - rx, cy, frameCol, stage > 0 ? 2.2f : 1.6f);

            if (stage == 0)
            {
                // 정상 시야: 또렷한 중앙 동공
                float pr = r * .28f;
                c.Line(cx - pr, cy, cx, cy - pr, 0xDCE8E2, 1.8f);
                c.Line(cx, cy - pr, cx + pr, cy, 0xDCE8E2, 1.8f);
                c.Line(cx + pr, cy, cx, cy + pr, 0xDCE8E2, 1.8f);
                c.Line(cx, cy + pr, cx - pr, cy, 0xDCE8E2, 1.8f);
                FillRect(c, cx - 2, cy - 2, 4, 4, White, 240);
            }
            else
            {
                // 시각 차단 1~3단: 불꽃 동공 + 사선 봉인선 + 화염 광선
                float pulse = 1f + .10f * Room.Sin(now * (4f + stage * 2f));
                float pr = r * (.24f + .06f * stage) * pulse;
                FillRect(c, cx - pr * .55f, cy - pr * .55f, pr * 1.1f, pr * 1.1f, stage >= 3 ? 0xFFF2B2 : col, 235);
                // 사선 봉인 (눈을 가린 붕대 상징)
                c.Line(cx - rx * .85f, cy + ry * .95f, cx + rx * .85f, cy - ry * .95f, 0xFFF2CC, 2.2f);
                if (stage >= 2)
                {
                    int rays = stage == 3 ? 6 : 4;
                    for (int k = 0; k < rays; k++)
                    {
                        float a = k * Room.Tau / rays + now * (stage == 3 ? 1.8f : .7f);
                        c.Line(cx + Room.Cos(a) * r * .72f, cy + Room.Sin(a) * r * .72f,
                               cx + Room.Cos(a) * r * 1.08f, cy + Room.Sin(a) * r * 1.08f, stage == 3 ? 0xFFE58F : col, 1.6f);
                    }
                }
            }
        }

        // 청각(E) 기하학 '질풍 날개·음파' 벡터 엠블럼
        static void DrawWindEmblem(ISurface c, float cx, float cy, float r, int stage, int col, float now)
        {
            int tone = stage > 0 ? col : 0x5B7A76;
            if (stage == 0)
            {
                // 정상 청각: 퍼져나가는 3겹 음파 아크
                for (int k = 0; k < 3; k++)
                {
                    float rr = r * (.35f + k * .28f);
                    c.Line(cx - rr * .6f, cy - rr * .7f, cx + rr * .2f, cy, tone, 1.8f);
                    c.Line(cx + rr * .2f, cy, cx - rr * .6f, cy + rr * .7f, tone, 1.8f);
                }
                FillRect(c, cx - r * .72f, cy - 3, 6, 6, 0xDCE8E2, 230);
            }
            else
            {
                // 청각 차단 1~3단: 솟아오르는 비취 날개 깃털
                float flap = .08f * Room.Sin(now * (5f + stage * 2f));
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < stage; k++)
                    {
                        float yOff = (k - 1) * r * .28f;
                        float span = r * (.75f + .16f * (stage - k));
                        c.Line(cx + side * 2, cy + yOff + 4, cx + side * span, cy + yOff - r * (.38f + flap), k == 0 ? 0xD8FFF5 : tone, 2.2f);
                        c.Line(cx + side * span, cy + yOff - r * (.38f + flap), cx + side * span * .62f, cy + yOff + r * .16f, tone, 1.5f);
                    }
                }
                if (stage >= 3)
                {
                    // 3단 천공 코어 마름모
                    float d = r * .28f;
                    c.Line(cx, cy - d, cx + d, cy, 0xE6FFFA, 2f);
                    c.Line(cx + d, cy, cx, cy + d, 0xE6FFFA, 2f);
                    c.Line(cx, cy + d, cx - d, cy, 0xE6FFFA, 2f);
                    c.Line(cx - d, cy, cx, cy - d, 0xE6FFFA, 2f);
                }
            }
        }

        // Hades 은혜 스타일 각인 카드 기하학 문양 엠블럼
        static void DrawRelicSigil(ISurface c, int relicId, float cx, float cy, float r, int accent)
        {
            // 외곽 팔각형 링
            for (int i = 0; i < 8; i++)
            {
                float a0 = Room.Tau * i / 8f + .3927f, a1 = Room.Tau * (i + 1) / 8f + .3927f;
                c.Line(cx + Room.Cos(a0) * r, cy + Room.Sin(a0) * r,
                       cx + Room.Cos(a1) * r, cy + Room.Sin(a1) * r, accent, 1.8f);
            }
            float ir = r * .56f;
            int cat = relicId % 4;
            if (cat == 0) // 불꽃 / 검
            {
                c.Line(cx, cy - ir, cx + ir * .65f, cy + ir * .25f, White, 2.2f);
                c.Line(cx + ir * .65f, cy + ir * .25f, cx, cy + ir, accent, 2.2f);
                c.Line(cx, cy + ir, cx - ir * .65f, cy + ir * .25f, accent, 2.2f);
                c.Line(cx - ir * .65f, cy + ir * .25f, cx, cy - ir, White, 2.2f);
                c.Line(cx, cy - ir * .55f, cx, cy + ir * .65f, accent, 2f);
            }
            else if (cat == 1) // 날개 / 폭발
            {
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Room.Tau / 6f;
                    c.Line(cx, cy, cx + Room.Cos(a) * ir, cy + Room.Sin(a) * ir, k % 2 == 0 ? White : accent, 2f);
                }
            }
            else if (cat == 2) // 방패 / 공명
            {
                c.Line(cx - ir, cy - ir * .4f, cx + ir, cy - ir * .4f, White, 2.2f);
                c.Line(cx + ir, cy - ir * .4f, cx, cy + ir, accent, 2.2f);
                c.Line(cx, cy + ir, cx - ir, cy - ir * .4f, accent, 2.2f);
            }
            else // 역풍 / 극의
            {
                c.Line(cx - ir, cy, cx, cy - ir, White, 2.2f);
                c.Line(cx, cy - ir, cx + ir, cy, accent, 2.2f);
                c.Line(cx + ir, cy, cx, cy + ir, White, 2.2f);
                c.Line(cx, cy + ir, cx - ir, cy, accent, 2.2f);
                FillRect(c, cx - 3, cy - 3, 6, 6, White, 240);
            }
        }

        // 각인 카테고리 라벨 (화염 / 비행 / 방어 / 극의)
        static string RelicCategory(int id)
        {
            switch ((RelicId)id)
            {
                case RelicId.EmberBlade:
                case RelicId.SolarCore:
                case RelicId.FlameNova:
                    return Loc.T("업화 각인", "FLAME RELIC");
                case RelicId.SkyFeather:
                case RelicId.WindShield:
                case RelicId.PhantomStep:
                    return Loc.T("질풍 각인", "GALE RELIC");
                case RelicId.GaleRiposte:
                case RelicId.IronPoise:
                case RelicId.SiphonEcho:
                    return Loc.T("수호 각인", "AEGIS RELIC");
                default:
                    return Loc.T("잔향 극의", "ECHO ART");
            }
        }

        // 저체력(35% 이하) 심장박동 진홍 비네트 경고 (전투 중 위기 직관 전달!)
        void DrawLowHpVignette(ISurface c, Fighter p)
        {
            float ratio = p.Hp / (float)Math.Max(1, p.MaxHp);
            if (ratio > .35f || !p.Alive) return;
            float danger = Room.Clamp((.35f - ratio) / .28f, .25f, 1f);
            float beat = .55f + .45f * Math.Max(0, Room.Sin(time * 7.2f));
            int maxA = (int)(118 * danger * beat);
            for (int k = 0; k < 5; k++)
            {
                int a = maxA * (5 - k) / 10;
                if (a <= 2) continue;
                float band = 10 + k * 14;
                FillRect(c, 0, k * 10, 1200, band, 0xC82428, a);
                FillRect(c, 0, 720 - k * 10 - band, 1200, band, 0xC82428, a);
                FillRect(c, k * 12, 0, band, 720, 0xC82428, a * 3 / 4);
                FillRect(c, 1200 - k * 12 - band, 0, band, 720, 0xC82428, a * 3 / 4);
            }
        }

        // 중앙 동적 액션 크로스헤어 (감각 상태 · 연계 · 반격 · 저체력 즉시 시각화)
        void DrawDynamicReticle(ISurface c, RoundState s, Fighter p)
        {
            const float cx = 600, cy = 360;
            bool linked = p.LinkUntil > s.Time;
            bool riposte = p.CounterUntil > s.Time;
            float spread = (s.Time - p.LastAttack < .18f ? 4f : 0f) + (p.Moving ? 2f : 0f);
            int col = riposte ? 0x9AF7E8 : linked ? 0xFFE38A : p.SightPower >= 1 ? 0xFFAE70 : White;

            // 중앙 정밀 도트 + 십자
            FillRect(c, cx - 1.5f, cy - 1.5f, 3, 3, col, 240);
            float g = 6 + spread, len = 6;
            c.Line(cx - g - len, cy, cx - g, cy, col, 2f);
            c.Line(cx + g, cy, cx + g + len, cy, col, 2f);
            c.Line(cx, cy - g - len, cx, cy - g, col, 2f);
            c.Line(cx, cy + g, cx, cy + g + len, col, 2f);

            // 시각 차단 시 주홍 열기 괄호
            if (p.SightPower >= 1)
            {
                float r = 20 + spread;
                c.Line(cx - r, cy - 7, cx - r - 4, cy, Orange, 1.8f);
                c.Line(cx - r - 4, cy, cx - r, cy + 7, Orange, 1.8f);
                c.Line(cx + r, cy - 7, cx + r + 4, cy, Orange, 1.8f);
                c.Line(cx + r + 4, cy, cx + r, cy + 7, Orange, 1.8f);
            }
            // 청각 비행 중 비취 에어로 윙 괄호
            if (p.WingTier > 0 || p.EarPower >= 2)
            {
                float r = 29 + (p.WingTier > 0 ? 4 : 0);
                int wCol = p.WingTier > 0 ? 0x86F5E3 : 0x5FB8AB;
                c.Line(cx - r, cy - 10, cx - r - 5, cy, wCol, 1.6f);
                c.Line(cx - r - 5, cy, cx - r, cy + 10, wCol, 1.6f);
                c.Line(cx + r, cy - 10, cx + r + 5, cy, wCol, 1.6f);
                c.Line(cx + r + 5, cy, cx + r, cy + 10, wCol, 1.6f);
            }
            // 연계 / 반격 찬스 황금 다이아몬드 펄스
            if (linked || riposte)
            {
                float d = 14f;
                int dCol = riposte ? 0x86F5E3 : 0xFFE38A;
                c.Line(cx, cy - d, cx + d, cy, dCol, 1.6f);
                c.Line(cx + d, cy, cx, cy + d, dCol, 1.6f);
                c.Line(cx, cy + d, cx - d, cy, dCol, 1.6f);
                c.Line(cx - d, cy, cx, cy - d, dCol, 1.6f);
            }
            // 저체력(35%↓) 시 시선 중심 바로 아래에 미니 경고 HP 바! (구석 안 봐도 위기 즉시 인지)
            float hpRatio = p.Hp / (float)Math.Max(1, p.MaxHp);
            if (hpRatio <= .35f && p.Alive)
            {
                FillRect(c, cx - 42, cy + 25, 84, 29, 0x091012, 205);
                c.Line(cx - 42, cy + 25, cx + 42, cy + 25, 0xFF4545, 1.2f);
                DrawVitalBar(c, cx - 34, cy + 30, 68, 5, hpRatio, hpTrail, 0xFF4545, 0xFF948A, 0xFFF2C8, 0);
                DrawText(c, "HP " + p.Hp, cx - 40, cy + 37, 80, 16, 11, 0xFF8C84, true, 1);
            }
        }
    }
}
