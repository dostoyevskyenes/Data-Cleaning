using System;
using System.Collections.Generic;
using System.Globalization;

// Daily Five-Letter Word Guess (5 attempts)
// - A new target word is selected each UTC day
// - Feedback per guess uses squares: 🟩 correct place, 🟨 present, ⬜ absent

var wordList = DailyWordGame.GetWordList();
var todayUtc = DateTime.UtcNow.Date;
var target = DailyWordGame.SelectDailyWord(todayUtc, wordList);

Console.WriteLine("========================================");
Console.WriteLine(" Daily Five-Letter Word Guess (5 tries) ");
Console.WriteLine("========================================");
Console.WriteLine($"Date (UTC): {todayUtc:yyyy-MM-dd}");
Console.WriteLine("Type a 5-letter word and press Enter.\n");

const int maxAttempts = 5;
for (var attemptNumber = 1; attemptNumber <= maxAttempts; attemptNumber++)
{
    Console.Write($"Guess {attemptNumber}/{maxAttempts}: ");
    var input = Console.ReadLine() ?? string.Empty;
    var guess = NormalizeGuess(input);

    if (!DailyWordGame.IsValidGuess(guess))
    {
        Console.WriteLine("Please enter exactly 5 letters (A-Z).");
        attemptNumber--; // do not count invalid input
        continue;
    }

    var result = DailyWordGame.EvaluateGuess(guess, target);
    Console.WriteLine(result.ColoredFeedbackLine);
    Console.WriteLine(result.SquaresLine);

    if (string.Equals(guess, target, StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"\nYou got it in {attemptNumber} {(attemptNumber == 1 ? "try" : "tries")}! 🎉");
        return;
    }
}

Console.WriteLine($"\nOut of tries. The word was: {target}");

static string NormalizeGuess(string raw)
{
    var trimmed = (raw ?? string.Empty).Trim();
    return trimmed.ToUpperInvariant();
}

static class DailyWordGame
{
    public static string SelectDailyWord(DateTime utcDate, IReadOnlyList<string> words)
    {
        if (words.Count == 0)
        {
            throw new InvalidOperationException("Word list is empty.");
        }

        // Deterministic daily index based on days since a fixed epoch
        var epoch = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var daysSinceEpoch = (int)(utcDate.Date - epoch).TotalDays;
        if (daysSinceEpoch < 0)
        {
            daysSinceEpoch = Math.Abs(daysSinceEpoch);
        }
        var index = Math.Abs(daysSinceEpoch % words.Count);
        return words[index];
    }

    public static bool IsValidGuess(string guess)
    {
        if (string.IsNullOrWhiteSpace(guess) || guess.Length != 5)
        {
            return false;
        }
        for (var i = 0; i < guess.Length; i++)
        {
            if (guess[i] < 'A' || guess[i] > 'Z')
            {
                return false;
            }
        }
        return true;
    }

    public static GuessResult EvaluateGuess(string guess, string target)
    {
        // Normalize
        guess = guess.ToUpperInvariant();
        target = target.ToUpperInvariant();

        var status = new LetterStatus[5];

        // First pass: exact matches
        var remainingTargetCounts = new Dictionary<char, int>();
        for (var i = 0; i < 5; i++)
        {
            if (guess[i] == target[i])
            {
                status[i] = LetterStatus.Correct;
            }
            else
            {
                status[i] = LetterStatus.Absent; // provisional
                var c = target[i];
                if (!remainingTargetCounts.TryGetValue(c, out var count))
                {
                    remainingTargetCounts[c] = 1;
                }
                else
                {
                    remainingTargetCounts[c] = count + 1;
                }
            }
        }

        // Second pass: present but wrong position (respect remaining counts)
        for (var i = 0; i < 5; i++)
        {
            if (status[i] == LetterStatus.Correct)
            {
                continue;
            }
            var c = guess[i];
            if (remainingTargetCounts.TryGetValue(c, out var count) && count > 0)
            {
                status[i] = LetterStatus.Present;
                remainingTargetCounts[c] = count - 1;
            }
        }

        return new GuessResult(guess, status);
    }

    public static IReadOnlyList<string> GetWordList()
    {
        // Minimal built-in list of 5-letter words (uppercase). Add more as desired.
        return new List<string>
        {
            "APPLE","BRAIN","CHAIR","DELTA","EAGLE","FRAME","GRAPE","HOUSE","INPUT","JELLY",
            "KNIFE","LIGHT","MANGO","NURSE","OCEAN","PIZZA","QUART","ROUTE","SHEEP","TIGER",
            "UNITY","VIVID","WATER","XENON","YOUTH","ZEBRA","ACUTE","BROAD","CRANE","DANCE",
            "EARTH","FAITH","GIANT","HONEY","IVORY","JUICE","KOALA","LEMON","METAL","NORTH",
            "OPERA","PAUSE","QUEEN","RATIO","SOLID","TRUTH","ULTRA","VIRAL","WHEAT","YACHT",
            "ANGEL","BLADE","CLOUD","DRIVE","EMBER","FLAME","GLASS","HARSH","INDEX","JOINT",
            "KNACK","LASER","MIRTH","NOBLE","ONYX","PRIDE","QUILT","ROBIN","SAUCE","THORN",
            "URBAN","VENOM","WALTZ","YEARN","ZESTY","ALBUM","BERRY","CANDY","DONUT","ELFIN",
            "FROST","GHOST","HAPPY","IRATE","JAZZY","KHAKI","LINEN","MERCY","NINJA","OASIS",
            "PAPER","QUICK","RIVER","SMILE","TOAST","UNDER","VALOR","WORRY","WORSE","WRIST"
        };
    }

    public enum LetterStatus
    {
        Absent,
        Present,
        Correct
    }

    public readonly struct GuessResult
    {
        public string Guess { get; }
        public LetterStatus[] Statuses { get; }
        public string ColoredFeedbackLine { get; }
        public string SquaresLine { get; }

        public GuessResult(string guess, LetterStatus[] statuses)
        {
            Guess = guess;
            Statuses = statuses;
            ColoredFeedbackLine = BuildColoredLettersLine(guess, statuses);
            SquaresLine = BuildSquaresLine(statuses);
        }

        private static string BuildColoredLettersLine(string guess, LetterStatus[] statuses)
        {
            // Fallback to bracketed letters with tags; console colors vary across terminals
            var parts = new List<string>(5);
            for (var i = 0; i < 5; i++)
            {
                var tag = statuses[i] switch
                {
                    LetterStatus.Correct => "[G]",
                    LetterStatus.Present => "[Y]",
                    _ => "[ ]"
                };
                parts.Add($"{tag}{guess[i]}");
            }
            return string.Join(' ', parts);
        }

        private static string BuildSquaresLine(LetterStatus[] statuses)
        {
            var parts = new string[5];
            for (var i = 0; i < 5; i++)
            {
                parts[i] = statuses[i] switch
                {
                    LetterStatus.Correct => "🟩",
                    LetterStatus.Present => "🟨",
                    _ => "⬜"
                };
            }
            return string.Join(string.Empty, parts);
        }
    }
}
