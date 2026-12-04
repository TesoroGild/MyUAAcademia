namespace MyUAAcademiaB.Authorization
{
    public static class DemoAccounts
    {
        // rôle -> les 2 comptes démo (mots de passe aléatoires, accès via demo-login seulement)
        public static readonly Dictionary<string, string[]> Codes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["admin"] = ["DEMO-ADM-001", "DEMO-ADM-002"],
            ["director"] = ["DEMO-DIR-001", "DEMO-DIR-002"],
            ["secretary"] = ["DEMO-SEC-001", "DEMO-SEC-002"],
            ["professor"] = ["DEMO-PRO-001", "DEMO-PRO-002"],
            ["student"] = ["DEMO-STU-001", "DEMO-STU-002"]
        };

        // account est 1-based
        public static string? Resolve(string role, int account) =>
            Codes.TryGetValue(role, out var codes) && account >= 1 && account <= codes.Length
                ? codes[account - 1]
                : null;
    }
}