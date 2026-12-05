namespace SmartMenu.API.Auth
{
    /// <summary>
    /// Sistemdeki personel rolleri. [Authorize(Roles = ...)] içinde sabit string kullanmak için.
    /// </summary>
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Waiter = "Waiter";
        public const string Cashier = "Cashier";
        public const string Chef = "Chef";

        public static readonly string[] All = { Admin, Waiter, Cashier, Chef };

        public static bool IsValid(string role) => All.Contains(role);
    }
}
