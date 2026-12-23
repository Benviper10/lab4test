namespace Subscriptions.Models
{
    public class User
    {
        public int Id { get; set; }

        public string Email { get; set; } = string.Empty; // = string.Empty задаёт строке начальное значение "", чтобы она не была null.

        public string PasswordHash { get; set; } = string.Empty;
    }
}
