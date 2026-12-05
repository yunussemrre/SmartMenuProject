namespace SmartMenu.API.Auth
{
    /// <summary>
    /// appsettings.json içindeki "Jwt" bölümü.
    /// Key değeri repoya yazılmaz: user-secrets veya Jwt__Key ortam değişkeniyle verilir.
    /// </summary>
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = "SmartMenu.API";
        public string Audience { get; set; } = "SmartMenu.Client";
        public string Key { get; set; } = string.Empty;
        public int ExpiresMinutes { get; set; } = 480; // Bir vardiya (8 saat)
    }
}
