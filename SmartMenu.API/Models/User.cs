namespace SmartMenu.API.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// BCrypt hash'i (düz metin değil). Eski düz metin kayıtlar ilk başarılı girişte hash'e çevrilir.
        /// Kolon adı migration gerektirmemek için "Password" olarak bırakıldı.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        public string Role { get; set; } = "Waiter"; // "Admin", "Waiter", "Cashier", "Chef"
    }
}
