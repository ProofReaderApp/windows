namespace ProofReader.Config;

record Goal(string Title, string Prompt, bool Diff);

static class Goals
{
    public static readonly Goal[] All =
    [
        new(
            "Fix Grammar & Spelling",
            "Proofread the following text. Fix grammar and spelling errors. Reply with only the corrected plain-text version:",
            true
        ),
        new(
            "Make Professional",
            "Rewrite the following text to sound more professional and formal. Reply with only the rewritten plain-text version:",
            false
        ),
        new(
            "Make Friendly & Casual",
            "Rewrite the following text to be more friendly, approachable, and casual. Reply with only the rewritten plain-text version:",
            false
        ),
        new(
            "Make Concise",
            "Rewrite the following text to be more concise and to the point. Reply with only the rewritten plain-text version:",
            false
        ),
        new(
            "Summarize",
            "Provide a short summary of the following text:",
            false
        ),
    ];

    public static readonly string[] Titles = [.. All.Select(goal => goal.Title)];
}
