using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

public class ScoreRecord
{
    public string Player { get; set; } = "Player";
    public int Tries { get; set; }
    public double TimeSeconds { get; set; }
    public string When { get; set; } = "";
}

public static class Program
{
    private const int Min = 1;
    private const int Max = 100;

    private const int TopN = 10;
    private const string ScoresFile = "scores.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void Main()
    {
        var scores = LoadScores();
        string currentPlayer = AskPlayerName(defaultName: "Player");

        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== 猜數字遊戲（1~100）===");
            Console.WriteLine($"目前玩家：{currentPlayer}");
            Console.WriteLine();
            Console.WriteLine("1) 開始遊戲");
            Console.WriteLine("2) 查看排行榜（Top 10）");
            Console.WriteLine("3) 查看某玩家最佳紀錄");
            Console.WriteLine("4) 切換玩家");
            Console.WriteLine("5) 離開");
            Console.Write("請選擇：");

            var choice = Console.ReadLine()?.Trim();

            switch (choice)
            {
                case "1":
                    PlayRound(currentPlayer, scores);
                    SafeSaveScores(scores);
                    Pause();
                    break;

                case "2":
                    PrintLeaderboard(scores, TopN);
                    Pause();
                    break;

                case "3":
                    ShowPlayerBest(scores);
                    Pause();
                    break;

                case "4":
                    currentPlayer = AskPlayerName(defaultName: currentPlayer);
                    break;

                case "5":
                    // 離開前再存一次（多一層保險）
                    SafeSaveScores(scores);
                    return;

                default:
                    Console.WriteLine("無效選項。");
                    Pause();
                    break;
            }
        }
    }

    private static void PlayRound(string player, List<ScoreRecord> scores)
    {
        Console.Clear();
        Console.WriteLine($"玩家：{player}");
        Console.WriteLine($"我已經想好 {Min}~{Max} 的一個數字。開始猜吧！");
        Console.WriteLine("（提示：你也可以輸入 q 放棄本局回主選單，本局不記錄）");
        Console.WriteLine();

        var rng = new Random();
        int target = rng.Next(Min, Max + 1);

        int tries = 0;
        var sw = Stopwatch.StartNew();

        while (true)
        {
            Console.Write($"第 {tries + 1} 次猜測：");
            var input = Console.ReadLine()?.Trim();

            if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("已放棄本局（不記錄成績）。");
                return;
            }

            if (!int.TryParse(input, out int guess))
            {
                Console.WriteLine("請輸入整數。");
                continue;
            }

            if (guess < Min || guess > Max)
            {
                Console.WriteLine($"請輸入 {Min}~{Max} 之間的數字。");
                continue;
            }

            tries++;

            if (guess < target)
            {
                Console.WriteLine("太小了！");
            }
            else if (guess > target)
            {
                Console.WriteLine("太大了！");
            }
            else
            {
                sw.Stop();
                double seconds = sw.Elapsed.TotalSeconds;

                Console.WriteLine();
                Console.WriteLine($"恭喜 {player} 猜中了！答案是 {target}");
                Console.WriteLine($"本局成績：{tries} 次，耗時 {FormatSeconds(seconds)}");

                // 寫入紀錄（立刻存檔會在 Main() 呼叫 SafeSaveScores）
                scores.Add(new ScoreRecord
                {
                    Player = player,
                    Tries = tries,
                    TimeSeconds = seconds,
                    When = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });

                var best = GetBest(scores, player);
                if (best != null)
                {
                    Console.WriteLine($"你的最佳紀錄：{best.Tries} 次，耗時 {FormatSeconds(best.TimeSeconds)}（{best.When}）");
                }

                return;
            }
        }
    }

    private static void PrintLeaderboard(List<ScoreRecord> scores, int topN)
    {
        Console.Clear();
        Console.WriteLine($"=== 排行榜 Top {topN}（先比次數，再比時間）===\n");

        if (scores.Count == 0)
        {
            Console.WriteLine("目前沒有任何紀錄。");
            return;
        }

        var ranked = scores
            .OrderBy(s => s.Tries)
            .ThenBy(s => s.TimeSeconds)
            .ThenBy(s => s.When)
            .Take(topN)
            .ToList();

        Console.WriteLine($"{"Rank",4}  {"Player",-16}  {"Tries",5}  {"Time",10}  When");
        Console.WriteLine(new string('-', 60));

        for (int i = 0; i < ranked.Count; i++)
        {
            var r = ranked[i];
            Console.WriteLine($"{i + 1,4}  {TrimTo(r.Player, 16),-16}  {r.Tries,5}  {FormatSeconds(r.TimeSeconds),10}  {r.When}");
        }
    }

    private static void ShowPlayerBest(List<ScoreRecord> scores)
    {
        Console.Clear();
        Console.Write("輸入玩家名稱：");
        var name = (Console.ReadLine() ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            Console.WriteLine("玩家名稱不可空白。");
            return;
        }

        var best = GetBest(scores, name);
        if (best == null)
        {
            Console.WriteLine($"玩家「{name}」目前沒有紀錄。");
            return;
        }

        Console.WriteLine($"玩家「{name}」最佳紀錄：{best.Tries} 次，耗時 {FormatSeconds(best.TimeSeconds)}（{best.When}）");
    }

    private static ScoreRecord? GetBest(List<ScoreRecord> scores, string player)
    {
        return scores
            .Where(s => string.Equals(s.Player, player, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Tries)
            .ThenBy(s => s.TimeSeconds)
            .ThenBy(s => s.When)
            .FirstOrDefault();
    }

    private static string AskPlayerName(string defaultName)
    {
        Console.Write($"請輸入玩家名稱（直接 Enter 使用「{defaultName}」）：");
        var name = (Console.ReadLine() ?? "").Trim();
        return string.IsNullOrWhiteSpace(name) ? defaultName : name;
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.Write("按 Enter 繼續...");
        Console.ReadLine();
    }

    private static string FormatSeconds(double seconds)
    {
        if (seconds < 60) return $"{seconds:0.00}s";
        int m = (int)(seconds / 60);
        double s = seconds - m * 60;
        return $"{m}m {s:0.00}s";
    }

    private static string TrimTo(string s, int maxLen)
    {
        if (s.Length <= maxLen) return s;
        return s.Substring(0, maxLen - 1) + "…";
    }

    private static List<ScoreRecord> LoadScores()
    {
        try
        {
            if (!File.Exists(ScoresFile)) return new List<ScoreRecord>();
            var json = File.ReadAllText(ScoresFile);
            var data = JsonSerializer.Deserialize<List<ScoreRecord>>(json, JsonOptions);
            return data ?? new List<ScoreRecord>();
        }
        catch
        {
            return new List<ScoreRecord>();
        }
    }

    private static void SafeSaveScores(List<ScoreRecord> scores)
    {
        try
        {
            var json = JsonSerializer.Serialize(scores, JsonOptions);
            File.WriteAllText(ScoresFile, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"警告：無法儲存成績（{ex.Message}）");
        }
    }
}
