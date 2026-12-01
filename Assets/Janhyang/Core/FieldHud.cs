using System;

namespace Janhyang
{
    public partial class Client
    {
        void FieldHud(ISurface c, RoundState s, Fighter p, int remaining)
        {
            const int panel = 0x15272D, gold = 0xF3C487;
            int living = Array.FindAll(s.Fighters, f => f != null && f.Alive).Length;
            FillRect(c, 25, 20, 230, 53, panel, 222);
            DrawText(c, "해무 조선소", 39, 23, 143, 46, 19, White, true);
            DrawText(c, "M  지도", 174, 24, 69, 42, 14, Muted, false, 2);
            FillRect(c, 955, 20, 220, 53, panel, 222);
            DrawText(c, "생존  " + living + " / " + s.Count, 970, 23, 125, 46, 18, White, true);
            DrawText(c, (remaining / 60) + ":" + (remaining % 60).ToString("00"), 1091, 23, 70, 46, 19, gold, true, 2);
            if (!p.Alive || s.Phase != Phase.Playing)
                return;
            DrawFrame(c, 358, 598, 250, 98, panel, 232, gold, true);
            string loadout = "1 검" + ((p.Weapons & 2) != 0 ? "  2 정밀총" : "") + ((p.Weapons & 4) != 0 ? "  3 산탄포" : "");
            DrawText(c, loadout, 372, 608, 222, 28, 15, White, true);
            string tool = p.AnchorUntil > s.Time ? "B  표식 복귀  " + (p.AnchorUntil - s.Time).ToString("0.0") + "s" : p.Charges > 0 ? "B  " + Field.Names[(int)p.Tool] + "  ×" + p.Charges : "T  물자 획득";
            DrawText(c, tool, 372, 642, 222, 26, 14, p.Charges > 0 || p.AnchorUntil > s.Time ? Field.Colors[(int)p.Tool] : Muted, true);
            if (p.Kits > 0)
            {
                DrawFrame(c, 358, 566, 250, 26, panel, 226, Field.Colors[(int)Supply.Medicine], false);
                DrawText(c, p.MendUntil > s.Time ? "응급처치   " + (p.MendUntil - s.Time).ToString("0.0") + "s" : "H  구급함  ×1", 370, 566, 226, 26, 13, Field.Colors[(int)Supply.Medicine], true);
                if (p.MendUntil > s.Time)
                    FillRect(c, 358, 590, 250 * Room.Clamp(1 - (p.MendUntil - s.Time) / Field.MendTime, 0, 1), 2, Field.Colors[(int)Supply.Medicine]);
            }

            if (Net.Local.Sight > 1)
                return;
            int node = Field.Nearby(s, p);
            if (node >= 0)
            {
                Supply kind = Field.Type(node, s);
                FillRect(c, 418, 424, 364, 64, panel, 228);
                DrawText(c, "T    " + Field.Names[(int)kind] + " 줍기", 425, 424, 350, 34, 20, Field.Colors[(int)kind], true, 1);
                DrawText(c, Field.Hint(kind), 425, 458, 350, 25, 14, White, false, 1);
            }
            else if (s.Time - p.FoundAt < 2.4f)
            {
                FillRect(c, 405, 452, 390, 34, panel, 209);
                DrawText(c, Field.Names[(int)p.LastFind] + " 확보   ·   " + Field.Hint(p.LastFind), 407, 452, 386, 34, 15, Field.Colors[(int)p.LastFind], true, 1);
            }
            else if (remaining > Field.Duration - 12 && p.Finds == 0)
            {
                FillRect(c, 376, 539, 448, 42, panel, 197);
                DrawText(c, "앞쪽 부두의 물자함에서 T로 첫 무기를 챙기세요.", 383, 539, 434, 42, 16, White, false, 1);
            }
        }

        void FieldMap(ISurface c, RoundState s, Fighter me)
        {
            const int cx = 531, cy = 363, ink = 0x162A30;
            const float scale = 203f / Field.Radius;
            FillRect(c, 278, 88, 646, 535, ink, 247);
            DrawText(c, "해무 조선소", 308, 100, 360, 43, 24, White, true);
            DrawText(c, "북", cx - 17, 139, 34, 26, 14, Muted, true, 1);
            for (int i = 0; i < 60; i++)
            {
                float a = Room.Tau * i / 60, b = Room.Tau * (i + 1) / 60;
                c.Line(cx + Room.Sin(a) * Field.Radius * scale, cy - Room.Cos(a) * Field.Radius * scale, cx + Room.Sin(b) * Field.Radius * scale, cy - Room.Cos(b) * Field.Radius * scale, 0x70938E, 2);
            }

            foreach (var b in Venue.All[s.Site].Cover)
                FillRect(c, cx + (b.X - b.W) * scale, cy - (b.Z + b.D) * scale, b.W * 2 * scale, b.D * 2 * scale, b.H > 3 ? 0x76918A : 0x475F61);
            for (int i = 0; i < Field.Count; i++)
            {
                var q = Field.Location(i);
                int color = Field.Colors[(int)Field.Type(i, s)];
                FillRect(c, cx + q.X * scale - 3, cy - q.Z * scale - 3, 6, 6, color);
            }

            float x = cx + me.X * scale, y = cy - me.Z * scale;
            c.Line(x, y, x + Room.Sin(Net.Local.Yaw) * 13, y - Room.Cos(Net.Local.Yaw) * 13, White, 3);
            FillRect(c, x - 4, y - 4, 8, 8, White);
            DrawText(c, "물자 배치", 757, 195, 160, 34, 19, White, true);
            for (int j = 1; j <= 5; j++)
            {
                FillRect(c, 758, 245 + j * 37, 8, 8, Field.Colors[j]);
                DrawText(c, Field.Names[j], 780, 231 + j * 37, 126, 34, 16, White);
            }

            DrawText(c, "● 내 위치", 756, 482, 151, 37, 16, White, true);
            DrawText(c, "물자 표시는 시작 위치입니다.     M을 놓으면 지도를 접습니다.", 307, 572, 596, 37, 15, Muted);
        }
    }
}
