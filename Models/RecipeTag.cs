namespace RecipeBox.Models;

public class RecipeTag
{
    public int RecipeId {  get; set; }
    public virtual Recipe Recipe { get; set; } = null!;

    public int TagId { get; set; }
    public virtual Tag Tag { get; set; } = null!;
}