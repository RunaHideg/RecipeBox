using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models; 

namespace RecipeBox.Controllers;

public class RecipesController : Controller
{
    private readonly ApplicationDbContext db;
    public RecipesController(ApplicationDbContext context)
    { db = context; }
    public async Task<IActionResult> Index()
    {
        var recipes = await db.Recipes
                              .Include(r => r.Category)
                              .Include(r => r.Votes)
                              .OrderByDescending(r => r.CreatedAt)
                              .ToListAsync();
        return View(recipes);
    }
    public async Task<IActionResult> Show(int id)
    {
        var recipe = await db.Recipes
            .Include(r => r.Category)
            .Include(r => r.Votes)
            .Include(r => r.Comments)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe == null)
        {
            return NotFound();
        }
        return View(recipe);
    }
}