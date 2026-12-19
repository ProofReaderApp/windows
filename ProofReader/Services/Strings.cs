using Microsoft.Windows.ApplicationModel.Resources;

namespace ProofReader.Services;

static class Strings
{
    static readonly ResourceLoader Loader = new();

    public static string Get(string name) => Loader.GetString(name);
}
