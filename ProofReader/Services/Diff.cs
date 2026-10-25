namespace ProofReader.Services;

enum Change { Same, Added, Removed }

record DiffPart(Change Change, string Text);

static class Diff
{
    enum Kind { Space, Word, Punctuation }

    static Kind KindOf(char c) =>
        char.IsWhiteSpace(c) ? Kind.Space : char.IsPunctuation(c) || char.IsSymbol(c) ? Kind.Punctuation : Kind.Word;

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
        List<string> a = Tokenize(oldText);
        List<string> b = Tokenize(newText);
        int n = a.Count;
        int m = b.Count;

        // lcs[i, j] = length of the longest common subsequence of a[i..] and b[j..]
        var lcs = new int[n + 1, m + 1];
        for (int i = n - 1; i >= 0; i--)
        {
            for (int j = m - 1; j >= 0; j--)
            {
                lcs[i, j] = a[i] == b[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            }
        }

        var parts = new List<DiffPart>();
        void Add(Change change, string token)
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

        int x = 0;
        int y = 0;
        while (x < n || y < m)
        {
            if (x < n && y < m && a[x] == b[y])
            {
                Add(Change.Same, a[x++]);
                y++;
            }
            else if (y == m || (x < n && lcs[x + 1, y] >= lcs[x, y + 1]))
            {
                Add(Change.Removed, a[x++]);
            }
            else
            {
                Add(Change.Added, b[y++]);
            }
        }
        return parts;
    }
}
