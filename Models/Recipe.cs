using Microsoft.AspNetCore.Mvc.Rendering; // SelectListItem (dropdown)
using System.ComponentModel.DataAnnotations; // [Key] [Required] [Range]
using System.ComponentModel.DataAnnotations.Schema; // [NotMapped]

namespace RecipeBox.Models;

public class Recipe
{
    [Key]
    public int Id { get; set; }
    [Required(ErrorMessage = "Titlul retetei este obligatoriu")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea retetei este obligatoriu")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingredientele retetei sunt obligatorii")]
    public string Ingredients { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Timpul de preparare trebuie sa fie mai mare decat 0")]
    public int PrepTimeMinutes { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Numarul de portii trebuie sa fie mai mare decat 0")]
    public int Servings { get; set; }

    public string? ImagePath { get; set; }
    public string? VideoUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Categoria este obligatorie")]
    public int CategoryId { get; set; }

    public virtual Category Category { get; set; } = null!;

    public string? UserId {  get; set; } // de modificat aici in Sprint3 (!!)

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();
    public virtual ICollection<RecipeCollection> RecipeCollections { get; set; } = new List<RecipeCollection>();
    public virtual ICollection<RecipeTag> RecipeTags { get; set; } = new List<RecipeTag>();

    [NotMapped] // de completat in Sprint 2 (!!)
    public IEnumerable<SelectListItem> Categ {  get; set; } = Enumerable.Empty<SelectListItem>();
}