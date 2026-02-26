using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace Tokenizer.Processors;

public static class TextProcessor
{
    private static readonly Regex TokenRegex =
        new(@"\b[а-яё]+(?:-[а-яё]+)*\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Стоп-слова (минимальный набор предлогов/союзов/частиц/местоимений)
    public static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        // RU
        "и","а","но","или","либо","да","же","тоже","также","то","не","ни","ну","вот",
        "в","во","на","за","под","над","к","ко","у","о","об","от","до","из","с","со",
        "при","по","для","про","без","через","после","перед","между","около","внутри",
        "как","что","чтобы","когда","где","куда","откуда","почему","зачем","если",
        "это","эта","этот","эти","тот","та","те","там","тут","здесь",
        "я","ты","он","она","оно","они","мы","вы","мне","тебе","ему","ей","нам","вам","их","его","ее",
    };

    public static string ExtractTextFromHtml(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        foreach (var tag in new[] { "script", "style", "noscript", "iframe", "meta", "link" })
        {
            var nodes = doc.DocumentNode.SelectNodes($"//{tag}");
            if (nodes is null) continue;
            foreach (var n in nodes) n.Remove();
        }

        var text = HtmlEntity.DeEntitize(doc.DocumentNode.InnerText ?? string.Empty);
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return text;
    }

    public static IEnumerable<string> Tokenize(string text, int minTokenLength)
    {
        foreach (Match m in TokenRegex.Matches(text))
        {
            var token = m.Value.ToLowerInvariant();
            
            token = token.Replace('ё', 'е');

            if (token.Length < minTokenLength) continue;
            if (StopWords.Contains(token)) continue;
            
            if (token.Any(char.IsDigit)) continue;
            
            if (token.Contains('-'))
            {
                var parts = token.Split('-', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                if (parts.Any(p => p.Length < 2)) continue;
            }

            yield return token;
        }
    }
}