namespace MyUAAcademiaB.Helper
{
    // src/Helper/PasswordPolicy.cs
    public static class PasswordPolicy
    {
        public const int MinLength = 10;
        public static string Message => $"Le mot de passe doit contenir au moins {MinLength} caractères.";
        public static bool IsValid(string pwd) => pwd.Length >= MinLength;
    }
}
