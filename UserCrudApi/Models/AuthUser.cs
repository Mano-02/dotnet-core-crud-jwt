using System.ComponentModel.DataAnnotations;

namespace UserCrudApi.Models
{
    public class AuthUser
    {
        [Key]
        public int id { get; set; }

        [Required]
        [EmailAddress]
        public string email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; }=string.Empty;
    }
}
