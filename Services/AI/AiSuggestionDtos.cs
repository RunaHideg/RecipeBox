namespace RecipeBox.Services.Ai;

public class AiSuggestRequest
{
    public string? Title { get; set; }
    public string? Ingredients { get; set; }
}

public class CategoryOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class AiSuggestResponse
{
    public List<string> SuggestedTags { get; set; } = new();
    public List<CategoryOptionDto> SuggestedCategories { get; set; } = new();
    public string? Warning { get; set; }
}