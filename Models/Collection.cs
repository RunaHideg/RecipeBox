using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models; 

public class Collection
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele colectiei este obligatoriu")]
    public string Name { get; set; } = string.Empty;

    public bool IsPublic { get; set; } = true; 

    public string? UsedId { get; set; }
    public virtual ApplicationUser? User{ get; set; }

    public virtual ICollection<RecipeCollection> GetRecipeCollections { get; set; } = new List<RecipeCollection>();
}
