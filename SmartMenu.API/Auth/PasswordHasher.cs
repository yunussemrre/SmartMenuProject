namespace SmartMenu.API.Auth
{
    /// <summary>
    /// BCrypt ile şifre hash'leme. Users.Password kolonu artık düz metin değil, BCrypt hash'i tutar.
    /// </summary>
    public static class PasswordHasher
    {
        public static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

        public static bool Verify(string password, string storedHash)
            => IsHashed(storedHash) && BCrypt.Net.BCrypt.Verify(password, storedHash);

        /// <summary>BCrypt hash'leri "$2a$", "$2b$" veya "$2y$" ile başlar.</summary>
        public static bool IsHashed(string value)
            => value.StartsWith("$2a$") || value.StartsWith("$2b$") || value.StartsWith("$2y$");
    }
}
