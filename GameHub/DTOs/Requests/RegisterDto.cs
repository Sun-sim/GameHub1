using System.ComponentModel.DataAnnotations;

namespace GameHub.DTOs
{
    public class RegisterDto
    {
        [Required]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "用户名长度必须在3-50个字符之间")]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(128, MinimumLength = 8,
            ErrorMessage = "密码长度必须在8-128个字符之间")]
        public string Password { get; set; } = string.Empty;

        [Required]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "昵称长度必须在2-30个字符之间")]
        public string Nickname { get; set; } = string.Empty;
    }
}
