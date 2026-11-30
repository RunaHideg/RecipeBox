namespace RecipeBox.Models; 

public class RecipeCollection
{
    public int CollectionId { get; set; }
    public virtual Collection Collection { get; set; } = null!; 

    public int RecipeId { get; set; }
    public virtual Recipe Recipe { get; set; } = null!;

}