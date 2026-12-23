namespace Subscriptions.DTOs
{
    //Это данные, которые пользователь отправляет для входа. От регистрации их отделяем, потому что это другая операция.
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}
