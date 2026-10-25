namespace ProofReader.Shell;

sealed class Capture(string text)
{
    public string Text => text;
}

static class Captures
{
    static event Action? Changed;

    public static Capture? Latest { get; private set; }

    public static void Publish(string text)
    {
        Latest = new Capture(text);
        Changed?.Invoke();
    }

    public static Action Subscribe(Action onChanged)
    {
        Changed += onChanged;
        return () => Changed -= onChanged;
    }
}
