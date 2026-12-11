using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RecipeBox.Models
{
    public class Profile
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Numele afișat este obligatoriu.")]
        [StringLength(50, ErrorMessage = "Numele nu poate depăși 50 de caractere.")]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Descrierea nu poate depăși 300 de caractere.")]
        public string? Bio { get; set; }

        public string? AvatarUrl { get; set; }
        [NotMapped]
        public IFormFile? AvatarFile { get; set; }
        public string? UserId { get; set; }
        public virtual ApplicationUser? User { get; set; }
    }
}