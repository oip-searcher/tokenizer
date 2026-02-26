namespace Tokenizer.Options;

public class TokenizerOptions
{
    public const string SectionName = "Tokenizer";

    public string InputDir { get; set; } = "pages";
    public string TokensPath { get; set; } = "tokens.txt";
    public string LemmasPath { get; set; } = "lemmas.txt";

    public int MinTokenLength { get; set; } = 3;

    public bool SavePerDocument { get; set; } = true;
    public string PerDocTokensDir { get; set; } = "tokens_per_doc";
    public string PerDocLemmasDir { get; set; } = "lemmas_per_doc";
}