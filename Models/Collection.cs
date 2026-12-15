using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RecipeBox.Models;

public class Collection
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele colectiei este obligatoriu")]
    public string Name { get; set; } = string.Empty;

    public bool IsPublic { get; set; } = true;

    public string? UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }

    public virtual ICollection<RecipeCollection> GetRecipeCollections { get; set; } = new List<RecipeCollection>();
}