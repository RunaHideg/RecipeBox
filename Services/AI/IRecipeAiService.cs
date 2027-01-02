namespace RecipeBox.Services.Ai;

public interface IRecipeAiService
{
    Task<AiSuggestResponse> SuggestAsync(
        string? title,
        string? ingredients,
        IReadOnlyList<CategoryOptionDto> existingCategories,
        CancellationToken cancellationToken = default);
}