namespace NurBlog.Api.Models;

public class AdminUser
{
    /// <summary>Her zaman 1: birincil anahtar ikinci bir yönetici oluşmasını engeller.</summary>
    public int Id { get; set; } = 1;
    public string PasswordHash { get; set; } = "";
}
