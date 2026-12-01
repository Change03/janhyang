using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Janhyang
{
    public sealed class Challenge
    {
        public readonly string Name, Goal;
        public readonly Rule Rule;
        public readonly int Difficulty;
        Challenge(string name, string goal, Rule rule, int difficulty)
        {
            Name = name;
            Goal = goal;
            Rule = rule;
            Difficulty = difficulty;
        }

        public static readonly Challenge[] All =
        {
            new Challenge("첫 잔상", "승리한 경기에서 검을 한 번 이상 받아치세요.", Rule.Control, 0),
            new Challenge("회랑의 전령", "핵을 한 번 이상 반출하고 승리하세요.", Rule.Courier, 1),
            new Challenge("마지막 수문", "이중 차단 일격으로 한 명을 쓰러뜨리고 경기에서 승리하세요.", Rule.Control, 2)
        };
        public static readonly string[] Medals =
        {
            "미기록",
            "동",
            "은",
            "금"
        };
        public static readonly string[] Levels =
        {
            "입문",
            "표준",
            "숙련",
            "극한"
        };
        public static string RuleName(Rule rule)
        {
            if (rule == Rule.Gauntlet) return "시련의 종루";
            if (rule == Rule.Endless) return "무한 잔향";
            return rule==Rule.Survival ? "물자 서바이벌" : rule==Rule.Duel ? "자유 결투" : rule == Rule.Courier ? "공명핵 운반전" : "중앙 점거전";
        }
    }

    public sealed class MatchRecord
    {
        public Guid Id;
        public long Time;
        public int Site, Trial, Score, Knockouts, Parries, Bursts, Deliveries;
        public Rule Rule;
        public bool Won, Multiplayer;
        public SenseStats Stats;
        public int Medal
        {
            get
            {
                if (Trial < 0)
                    return 0;
                if (!Won)
                    return 1;
                return (Trial == 0 ? Parries : Trial == 1 ? Deliveries : Bursts) > 0 ? 3 : 2;
            }
        }

        public string Encode()
        {
            string summary = string.Join("|", new string[] { Stats == null ? "JH1" : "JH2", Id.ToString("N"), Time.ToString(CultureInfo.InvariantCulture), Site.ToString(), ((int)Rule).ToString(), Trial.ToString(), Score.ToString(), Won ? "1" : "0", Multiplayer ? "1" : "0", Knockouts.ToString(), Parries.ToString(), Bursts.ToString(), Deliveries.ToString() });
            if (Stats == null) return summary;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                Stats.Write(writer);
                return summary + "|" + Convert.ToBase64String(stream.ToArray());
            }
        }

        public static MatchRecord Decode(string line)
        {
            string[] parts = line.Trim().Split('|');
            Guid id;
            long time;
            bool detailed = parts.Length == 14 && parts[0] == "JH2";
            if ((!detailed && (parts.Length != 13 || parts[0] != "JH1")) || !Guid.TryParseExact(parts[1], "N", out id) || !long.TryParse(parts[2], out time) || time < 0 || time > DateTime.MaxValue.Ticks)
                return null;
            int[] n = new int[10];
            for (int i = 0; i < n.Length; i++)
                if (!int.TryParse(parts[3 + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[i]) || n[i] < (i == 2 ? -1 : 0) || n[i] > 1000000)
                    return null;
            if (n[0] >= Venue.All.Length || n[1] > (int)Rule.Endless || n[2] >= Challenge.All.Length || n[3] > 999 || n[4] > 1 || n[5] > 1)
                return null;
            SenseStats stats = null;
            if (detailed)
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(parts[13]);
                    if (bytes.Length != 112 && bytes.Length != 128 && bytes.Length != 156) return null;
                    using (var reader = new BinaryReader(new MemoryStream(bytes))) stats = SenseStats.Read(reader, bytes.Length >= 128, bytes.Length == 156);
                }
                catch (FormatException) { return null; }
                catch (InvalidDataException) { return null; }
            }
            return new MatchRecord
            {
                Id = id,
                Time = time,
                Stats = stats,
                Site = n[0],
                Rule = (Rule)n[1],
                Trial = n[2],
                Score = n[3],
                Won = n[4] == 1,
                Multiplayer = n[5] == 1,
                Knockouts = n[6],
                Parries = n[7],
                Bursts = n[8],
                Deliveries = n[9]
            };
        }
    }

    public sealed class Career
    {
        public readonly int[] Medals = new int[3];
        public readonly List<MatchRecord> Recent = new List<MatchRecord>();
        readonly HashSet<Guid> seen = new HashSet<Guid>();
        readonly List<MatchRecord> pending = new List<MatchRecord>();
        public int Played, Won, Duels, DuelWins, Parries, Bursts, Deliveries, Analyzed, FriendAnalyzed;
        public int GauntletClears, BestEndlessWave;
        public readonly SenseStats AllStats = new SenseStats(), FriendStats = new SenseStats();
        public bool SaveUnavailable { get; private set; }

        string directory;
        public void Open(string path)
        {
            directory = path;
            if (!Directory.Exists(path))
                return;
            try
            {
                foreach (string file in Directory.GetFiles(path, "*.jhr"))
                {
                    try
                    {
                        if (new FileInfo(file).Length > 512)
                            continue;
                        var record = MatchRecord.Decode(File.ReadAllText(file));
                        if (record != null)
                            Add(record);
                    }
                    catch (IOException)
                    {
                    }
                }
            }
            catch (IOException)
            {
                SaveUnavailable = true;
            }
            catch (UnauthorizedAccessException)
            {
                SaveUnavailable = true;
            }
        }

        void Add(MatchRecord r)
        {
            if (!seen.Add(r.Id))
                return;
            Played++;
            if (r.Stats != null)
            {
                Analyzed++;
                AllStats.Add(r.Stats);
                if (r.Multiplayer) { FriendAnalyzed++; FriendStats.Add(r.Stats); }
            }
            if (r.Won)
                Won++;
            if (r.Multiplayer)
            {
                Duels++;
                if (r.Won)
                    DuelWins++;
            }

            Parries += r.Parries;
            Bursts += r.Bursts;
            Deliveries += r.Deliveries;
            if (r.Rule == Rule.Gauntlet && r.Won) GauntletClears++;
            if (r.Rule == Rule.Endless && r.Score > BestEndlessWave) BestEndlessWave = r.Score;
            if (r.Trial >= 0)
                Medals[r.Trial] = Math.Max(Medals[r.Trial], r.Medal);
            int at = Recent.FindIndex(old => old.Time < r.Time);
            Recent.Insert(at < 0 ? Recent.Count : at, r);
            if (Recent.Count > 6)
                Recent.RemoveAt(6);
        }

        public MatchRecord Finish(RoundState s, Fighter me, bool multiplayer, int trial)
        {
            var record = new MatchRecord
            {
                Id = Guid.NewGuid(),
                Time = DateTime.UtcNow.Ticks,
                Site = s.Site,
                Rule = s.Rule,
                Trial = trial,
                Score = me.Score,
                Won = s.Winner == me.Id,
                Multiplayer = multiplayer,
                Knockouts = me.Knockouts,
                Parries = me.Parries,
                Bursts = me.Bursts,
                Deliveries = me.Deliveries
            };
            record.Stats = new SenseStats();
            record.Stats.Add(me.Stats);
            Add(record);
            if (directory != null)
            {
                pending.Add(record);
                Flush();
            }

            return record;
        }

        public void Flush()
        {
            if (pending.Count == 0)
                return;
            try
            {
                Directory.CreateDirectory(directory);
                while (pending.Count > 0)
                {
                    MatchRecord r = pending[0];
                    string file = Path.Combine(directory, r.Id.ToString("N") + ".jhr");
                    if (!File.Exists(file))
                    {
                        string staging = file + ".part";
                        File.WriteAllText(staging, r.Encode(), new UTF8Encoding(false));
                        File.Move(staging, file);
                    }

                    pending.RemoveAt(0);
                }

                SaveUnavailable = false;
            }
            catch (IOException)
            {
                SaveUnavailable = true;
            }
            catch (UnauthorizedAccessException)
            {
                SaveUnavailable = true;
            }
        }
    }
}
