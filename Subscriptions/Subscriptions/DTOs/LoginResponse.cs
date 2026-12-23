namespace Subscriptions.DTOs
{
    //В ответе будут токен и срок его действия в секундах. Для нас 3600, то есть один час.
    public class LoginResponse
    {
        public string AccessToken { get; set; } = string.Empty;

        public int ExpiresIn { get; set; }
    }
}
