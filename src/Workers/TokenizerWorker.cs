using System.Text;
using Microsoft.Extensions.Options;
using Tokenizer.Options;
using Tokenizer.Processors;
using Tokenizer.Services;

namespace Tokenizer.Workers;

public sealed class TokenizerWorker : BackgroundService
{
    private readonly IOptions<TokenizerOptions> _options;
    private readonly ILogger<TokenizerWorker> _logger;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IHostEnvironment _env;

    public TokenizerWorker(
        IOptions<TokenizerOptions> options,
        ILogger<TokenizerWorker> logger,
        IHostApplicationLifetime lifetime,
        IHostEnvironment env)
    {
        _options = options;
        _logger = logger;
        _lifetime = lifetime;
        _env = env;
    }
    
    private string ResolveProjectPath(string path)
        => Path.IsPathRooted(path)
            ? path
            : Path.GetFullPath(Path.Combine(_env.ContentRootPath, path));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opt = _options.Value;
        var lemma = new LemmaGrouper();

        try
        {
            var inputDir = ResolveProjectPath(opt.InputDir);
            var tokensPath = ResolveProjectPath(opt.TokensPath);
            var lemmasPath = ResolveProjectPath(opt.LemmasPath);
            
            var perDocTokensDir = ResolveProjectPath(opt.PerDocTokensDir);
            var perDocLemmasDir = ResolveProjectPath(opt.PerDocLemmasDir);
            
            if (!Directory.Exists(inputDir))
                throw new DirectoryNotFoundException($"InputDir not found: {inputDir}");

            Directory.CreateDirectory(Path.GetDirectoryName(tokensPath) ?? ".");
            Directory.CreateDirectory(Path.GetDirectoryName(lemmasPath) ?? ".");
            
            if (opt.SavePerDocument)
            {
                Directory.CreateDirectory(perDocTokensDir);
                Directory.CreateDirectory(perDocLemmasDir);
            }

            var files = Directory.GetFiles(inputDir, "*.txt").OrderBy(x => x).ToList();
            _logger.LogInformation("Tokenizer started. Files: {Count}", files.Count);

            var allTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var allLemmas = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            if (opt.SavePerDocument)
            {
                perDocTokensDir = ResolveProjectPath(opt.PerDocTokensDir);
                perDocLemmasDir = ResolveProjectPath(opt.PerDocLemmasDir);
                Directory.CreateDirectory(perDocTokensDir);
                Directory.CreateDirectory(perDocLemmasDir);
            }

            foreach (var file in files)
            {
                if (stoppingToken.IsCancellationRequested) break;

                var name = Path.GetFileNameWithoutExtension(file);

                var html = await File.ReadAllTextAsync(file, Encoding.UTF8, stoppingToken);
                var text = TextProcessor.ExtractTextFromHtml(html);

                var docTokens = TextProcessor.Tokenize(text, opt.MinTokenLength)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (docTokens.Count == 0) continue;

                allTokens.UnionWith(docTokens);
                
                var docLemmas = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

                foreach (var t in docTokens)
                {
                    var l = lemma.GetLemma(t);
                    if (string.IsNullOrWhiteSpace(l)) continue;
                    if (TextProcessor.StopWords.Contains(l)) continue;

                    if (!docLemmas.TryGetValue(l, out var list))
                        docLemmas[l] = list = new List<string>();

                    list.Add(t);

                    if (!allLemmas.TryGetValue(l, out var globalSet))
                        allLemmas[l] = globalSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    globalSet.Add(t);
                }

                if (opt.SavePerDocument && perDocTokensDir != null && perDocLemmasDir != null)
                {
                    var p1 = Path.Combine(perDocTokensDir, $"{name}_tokens.txt");
                    await File.WriteAllLinesAsync(p1, docTokens.OrderBy(x => x), Encoding.UTF8, stoppingToken);

                    var lemmaLines = docLemmas
                        .OrderBy(k => k.Key)
                        .Select(k => $"{k.Key} {string.Join(" ", k.Value.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x))}");

                    var p2 = Path.Combine(perDocLemmasDir, $"{name}_lemmas.txt");
                    await File.WriteAllLinesAsync(p2, lemmaLines, Encoding.UTF8, stoppingToken);
                }
            }

            await File.WriteAllLinesAsync(tokensPath, allTokens.OrderBy(x => x), Encoding.UTF8, stoppingToken);
            
            var outLemmaLines = allLemmas
                .OrderBy(k => k.Key)
                .Select(k => $"{k.Key} {string.Join(" ", k.Value.OrderBy(x => x))}");

            await File.WriteAllLinesAsync(lemmasPath, outLemmaLines, Encoding.UTF8, stoppingToken);

            _logger.LogInformation("Done. Tokens: {Tokens}, Lemmas: {Lemmas}", allTokens.Count, allLemmas.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tokenizer failed");
        }
        finally
        {
            _lifetime.StopApplication();
        }
    }
}