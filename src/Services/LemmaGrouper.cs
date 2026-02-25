using opennlp.tools.stemmer;

namespace Tokenizer.Services;

public class LemmaGrouper
{
    private readonly PorterStemmer _stemmer = new();

    public string GetLemma(string token)
    {
        return _stemmer.stem(token);
    }
}