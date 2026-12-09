using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
        if(TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }
        int _perPage = 3;

        var recipes = db.Recipes
                          .Include(r => r.Category)
                          .Include(r => r.Votes)
                          .OrderByDescending(r => r.CreatedAt);

        var totalItems = await recipes.CountAsync();
        var currentPage = Convert.ToInt32(HttpContext.Request.Query["page"]);
        var offset = 0;

        if (!currentPage.Equals(0))
        {
            offset = (currentPage - 1) * _perPage;
        }

        var paginatedRecipes = await recipes
            .Skip(offset)
            .Take(_perPage)
            .ToListAsync();

        ViewBag.lastPage = Math.Ceiling((float)totalItems / (float)_perPage);
        ViewBag.PaginatedBaseUrl = "/Recipes/Index/?page";

        return View(paginatedRecipes);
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

        if(TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }
        if (TempData.ContainsKey("error"))
        {
            ViewBag.Error = TempData["error"];
        }

        ViewBag.Collections = await db.Collections
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
            })
            .ToListAsync();
        return View(recipe);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var recipe = await db.Recipes
            .Include(r => r.RecipeCollections)
            .Include(r => r.RecipeTags)
            .Include(r => r.Comments)
            .Include(r => r.Votes)
            .FirstOrDefaultAsync(r => r.Id == id);

        if(recipe is null)
        {
            return NotFound();
        }

        if(recipe.RecipeCollections.Any())
        {
            db.RecipeCollections.RemoveRange(recipe.RecipeCollections);
        }
        if (recipe.RecipeTags.Any())
        {
            db.RecipeTags.RemoveRange(recipe.RecipeTags);
        }
        if(recipe.Comments.Any())
        {
            db.Comments.RemoveRange(recipe.Comments);
        }
        if (recipe.Votes.Any())
        {
            db.Votes.RemoveRange(recipe.Votes);
        }

        db.Recipes.Remove(recipe);
        await db.SaveChangesAsync();

        TempData["message"] = "Reteta a fost stearsa :)";
        return RedirectToAction("Index");
    }
}