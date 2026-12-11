using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models; 

public class Comment
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Continutul comentariului este obligatoriu")]
    public string Content { get; set; } = string.Empty;

    public DateTime Date = DateTime.Now;

    public int RecipeId { get; set; }
    public virtual Recipe? Recipe { get; set; } = null!;

    public string? UserId { get; set; } 
    public virtual ApplicationUser? User { get; set; }
}