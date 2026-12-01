using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Janhyang.Tests
{
    partial class Checks
    {
        static void BellDuels(string[] names, List<string> report, List<string> details)
        {
            int games=0, rounds=0;
            var wins=new int[4];
            for(int first=1;first<=3;first++)
                for(int second=first+1;second<=3;second++)
                    for(int seed=0;seed<3;seed++)
                        for(int swap=0;swap<2;swap++)
                        {
                            var arena=new Arena(5101+seed*113);
                            arena.Add(0,true);arena.Add(1,true);
                            arena.Configure(Venue.BellCourt,Rule.Duel,2,5);
                            arena.BotStyle[0]=swap==0 ? first : second;
                            arena.BotStyle[1]=swap==0 ? second : first;
                            arena.Start();
                            for(int i=0;i<60*900 && arena.State.Phase!=Phase.MatchOver;i++) arena.Tick(1f/60);
                            if(arena.State.Phase!=Phase.MatchOver) throw new Exception("unfinished Bell Court duel");
                            games++;rounds+=arena.State.Round;
                            int winner=arena.BotStyle[arena.State.Winner];
                            wins[winner]++;
                            details.Add("1대1   "+games.ToString("00")+"   "+names[arena.BotStyle[0]]+" / "+names[arena.BotStyle[1]]+
                                "   "+names[winner]+" 승   "+arena.State.Fighters[0].Score+"–"+arena.State.Fighters[1].Score+"   "+arena.State.Round+"R");
                        }
            report.Add("");
            report.Add("낙조의 종루 1대1   ·   숙련 · 자유 결투 · 5점 선승");
            report.Add(games+"경기 · "+rounds+"라운드 · 세 운영 방식의 각 조합을 3개 시드에서 좌석을 바꿔 대결");
            report.Add("승리    기본 무기 "+wins[1]+"   /   화염 중심 "+wins[2]+"   /   비행 중심 "+wins[3]);
        }

        static void BalanceMatches(string path)
        {
            var totals = new SenseStats();
            var rows = new List<string>();
            string[] names =
            {
                "",
                "기본 무기",
                "화염 중심",
                "비행 중심"
            };
            var wins = new int[4];
            var rounds = new List<int>();
            var times = new List<float>();
            int[, ] seats =
            {
                {
                    1,
                    2,
                    3
                },
                {
                    2,
                    3,
                    1
                },
                {
                    3,
                    1,
                    2
                },
                {
                    1,
                    3,
                    2
                },
                {
                    3,
                    2,
                    1
                },
                {
                    2,
                    1,
                    3
                }
            };
            for (int site = 0; site < Venue.Harbor; site++)
                for (int rule = 0; rule < 2; rule++)
                    for (int series = 0; series < 4; series++)
                        for (int order = 0; order < 6; order++)
                        {
                            int seed = 1739 + site * 73 + rule * 17 + series * 1103;
                            var a = new Arena(seed);
                            a.Configure(site, (Rule)rule, 2, 5);
                            for (int id = 0; id < 3; id++)
                            {
                                a.Add(id, true);
                                a.BotStyle[id] = seats[order, id];
                            }

                            a.Start();
                            for (int i = 0; i < 60 * 900 && a.State.Phase != Phase.MatchOver; i++)
                                a.Tick(1f / 60);
                            if (a.State.Phase != Phase.MatchOver)
                                throw new Exception("unfinished match " + site + "/" + rule + "/" + seed + "/" + order);
                            int winner = a.BotStyle[a.State.Winner];
                            wins[winner]++;
                            rounds.Add(a.State.Round);
                            times.Add(a.State.Time);
                            foreach (var p in a.State.Fighters)
                                totals.Add(p.Stats);
                            rows.Add(string.Join("   ", new[] { (rows.Count + 1).ToString("00"), Venue.All[site].Name, Challenge.RuleName((Rule)rule), seed.ToString(), string.Join("/", new[] { names[a.BotStyle[0]], names[a.BotStyle[1]], names[a.BotStyle[2]] }), names[winner], a.State.Round + "R", a.State.Time.ToString("0.0", CultureInfo.InvariantCulture) + "초" }));
                        }

            var report = new List<string>
            {
                "잔향 2.0  |  감각 밸런스 자동 대전",
                "",
                rows.Count + "경기 · " + rounds.Sum() + "라운드 · 숙련 봇 3명 · 5점 선승",
                Venue.Harbor + "개 소형 전장 × 2개 규칙 × 4개 시드 × 6개 좌석 순열. 각 경기에는 세 운영 방식이 한 명씩 참가했습니다.",
                "기본 무기는 감각을 유지합니다. 화염 중심은 시각만 걸고, 비행 중심은 청각만 겁니다. 세 봇 모두 같은 기본 무기와 목표 규칙을 사용합니다.",
                "승리    기본 무기 " + wins[1] + "   /   화염 중심 " + wins[2] + "   /   비행 중심 " + wins[3],
                "평균 경기 시간 " + times.Average().ToString("0.0", CultureInfo.InvariantCulture) + "초 (라운드 사이 대기 포함)",
                "",
                "단계       화염 명중 / 시전       공중 발동       시각 유지(초)       청각 유지(초)"
            };
            for (int i = 1; i <= 3; i++)
                report.Add(i + "단         " + totals.Contacts[i] + " / " + totals.Casts[i] + "               " + totals.Flights[i] + "                " + totals.SightSeconds[i].ToString("0") + "                 " + totals.EarSeconds[i].ToString("0"));
            report.Add("막기 " + totals.Blocks + "회  /  방어 붕괴 " + totals.Breaks + "회  /  받아친 뒤 반격 적중 " + totals.Counters + "회");
            report.Add("역풍 반사 " + totals.Returns + "회  /  반사탄 적중 " + totals.ReturnHits + "회  /  화염탄 상쇄 " + totals.Clashes / 2 + "회  /  직접 기폭 " + totals.Airbursts + "회");
            report.Add("각 경기에는 화염 중심 봇이 한 명입니다. 화염탄 상쇄는 두 사람이 함께 시전하는 결투에서도 별도로 검증합니다.");
            report.Add("승수는 이 봇들의 운영과 전장에 따른 값입니다. 사람끼리 끝낸 경기는 게임 기록실 → 감각 분석 → 친구 대전에서 비교할 수 있습니다.");
            var duels=new List<string>();
            BellDuels(names,report,duels);
            FieldMatches(report);
            foreach (var line in report)
                Console.WriteLine(line);
            report.Add("");
            report.Add("번호    전장    규칙    시드    좌석 배치    승리    라운드    시간");
            report.AddRange(rows);
            report.Add("");
            report.AddRange(duels);
            if (!string.IsNullOrEmpty(path))
                File.WriteAllLines(path, report, new UTF8Encoding(true));
        }
    }
}
