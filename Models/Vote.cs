namespace RecipeBox.Models; 

public class Vote
{
    public string UserId { get; set; } = string.Empty;

    public int RecipeId {  get; set; }
    public virtual Recipe Recipe { get; set; } = null!;
}
