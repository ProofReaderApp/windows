namespace ProofReader.Services;

enum Change { Same, Added, Removed }

record DiffPart(Change Change, string Text);

static class Diff
{
    enum Kind { Space, Word, Punctuation }

    static Kind KindOf(char c)
    {
        if (char.IsWhiteSpace(c))
        {
            return Kind.Space;
        }
        if (char.IsPunctuation(c) || char.IsSymbol(c))
        {
            return Kind.Punctuation;
        }
        return Kind.Word;
    }

    static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        int i = 0;
        while (i < text.Length)
        {
            int start = i++;
            Kind kind = KindOf(text[start]);
            while (kind != Kind.Punctuation && i < text.Length && KindOf(text[i]) == kind)
            {
                i++;
            }
            tokens.Add(text[start..i]);
        }
        return tokens;
    }

    public static List<DiffPart> Words(string oldText, string newText)
    {
        List<string> oldTokens = Tokenize(oldText);
        List<string> newTokens = Tokenize(newText);
        int oldCount = oldTokens.Count;
        int newCount = newTokens.Count;

        var lcs = new int[oldCount + 1, newCount + 1];
        for (int i = oldCount - 1; i >= 0; i--)
        {
            for (int j = newCount - 1; j >= 0; j--)
            {
                lcs[i, j] = oldTokens[i] == newTokens[j]
                    ? lcs[i + 1, j + 1] + 1
                    : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        var parts = new List<DiffPart>();
        void Append(Change change, string token)
        {
            if (parts.Count > 0 && parts[^1].Change == change)
            {
                parts[^1] = parts[^1] with { Text = parts[^1].Text + token };
            }
            else
            {
                parts.Add(new DiffPart(change, token));
            }
        }

        int oldIndex = 0;
        int newIndex = 0;
        while (oldIndex < oldCount || newIndex < newCount)
        {
            if (oldIndex < oldCount && newIndex < newCount && oldTokens[oldIndex] == newTokens[newIndex])
            {
                Append(Change.Same, oldTokens[oldIndex++]);
                newIndex++;
            }
            else if (newIndex == newCount || (oldIndex < oldCount && lcs[oldIndex + 1, newIndex] >= lcs[oldIndex, newIndex + 1]))
            {
                Append(Change.Removed, oldTokens[oldIndex++]);
            }
            else
            {
                Append(Change.Added, newTokens[newIndex++]);
            }
        }
        return parts;
    }
}
