using Microsoft.AspNetCore.Identity;
namespace RecipeBox.Models;

public class ApplicationUser : IdentityUser
{   
    public virtual ICollection<Comment> Comments { get; set; }= new List<Comment>();
    public virtual ICollection<Recipe> Recipes { get; set; } = new List<Recipe>();
    public virtual ICollection<Collection> Collections { get; set; } = new List<Collection>();
    public virtual Profile? Profile { get; set; }
}