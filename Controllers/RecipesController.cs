using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;
using RecipeBox.Services.Ai;

namespace RecipeBox.Controllers;

public class RecipesController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly IWebHostEnvironment _env;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IRecipeAiService _aiService;

    public RecipesController(
        ApplicationDbContext context,
        IWebHostEnvironment env,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IRecipeAiService aiService)
    {
        db = context;
        _env = env;
        _userManager = userManager;
        _roleManager = roleManager;
        _aiService = aiService;
    }

    private bool IsRecipeOwner(Recipe recipe)
    {
        var currentUserId = _userManager.GetUserId(User);
        return !string.IsNullOrEmpty(currentUserId) && recipe.UserId == currentUserId;
    }

    private bool CanDeleteRecipe(Recipe recipe)
    {
        return IsRecipeOwner(recipe) || User.IsInRole("Admin");
    }

    [NonAction]
    private void SetAccessRights()
    {
        ViewBag.UserCurent = _userManager.GetUserId(User);
        ViewBag.EsteAdmin = User.IsInRole("Admin");
    }

    public async Task<IActionResult> Index(string? sortOrder = "recent", string? searchString = null, int page = 1)
    {
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }

        const int pageSize = 3;
        if (page < 1)
        {
            page = 1;
        }

        var term = searchString?.Trim();

        IQueryable<Recipe> recipes = db.Recipes
            .Include(r => r.Category)
            .Include(r => r.Votes)
            .Include(r => r.RecipeTags)
            .ThenInclude(rt => rt.Tag);

        var tagTerm = term?.TrimStart('#');

        if (!string.IsNullOrEmpty(term))
        {
            recipes = recipes.Where(r =>
                r.Title.Contains(term) ||
                (r.Ingredients != null && r.Ingredients.Contains(term)) ||
                (r.Description != null && r.Description.Contains(term)) ||
                r.RecipeTags.Any(rt => rt.Tag.Name.Contains(tagTerm!)));
        }

        sortOrder = string.IsNullOrWhiteSpace(sortOrder) ? "recent" : sortOrder.ToLower();

        recipes = sortOrder switch
        {
            "popular" => recipes
                .OrderByDescending(r => r.Votes.Count)
                .ThenByDescending(r => r.Id),
            _ => recipes
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
        };

        var totalItems = await recipes.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        if (page > totalPages)
        {
            page = totalPages;
        }

        var paginatedRecipes = await recipes
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.SortOrder = sortOrder;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.lastPage = totalPages;
        ViewBag.SearchString = term;
        SetAccessRights();

        return View(paginatedRecipes);
    }

    [HttpGet]
    public async Task<IActionResult> Show(int id)
    {
        var recipe = await db.Recipes
            .Include(r => r.Category)
            .Include(r => r.Votes)
            .Include(r => r.RecipeTags)
            .ThenInclude(rt => rt.Tag)
            .Include(r => r.User)
            .ThenInclude(u => u!.Profile)
            .Include(r => r.Comments)
            .ThenInclude(c => c.User)
            .ThenInclude(u => u!.Profile)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (recipe == null)
        {
            return NotFound();
        }

        SetAccessRights();

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }
        if (TempData.ContainsKey("error"))
        {
            ViewBag.Error = TempData["error"];
        }

        var currentUserId = _userManager.GetUserId(User);

        ViewBag.Collections = await db.Collections
            .Where(c => c.UserId == currentUserId)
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
    [Authorize]
    public async Task<IActionResult> Show([FromForm] Comment comm)
    {
        comm.Date = DateTime.Now;
        comm.UserId = _userManager.GetUserId(User);

        if (ModelState.IsValid)
        {
            db.Comments.Add(comm);
            await db.SaveChangesAsync();
            TempData["message"] = "Comentariul a fost adăugat.";
            TempData["messageType"] = "alert-success";
            return Redirect("/Recipes/Show/" + comm.RecipeId);
        }

        var recipe = await db.Recipes
            .Include(r => r.Category)
            .Include(r => r.User)
            .ThenInclude(u => u!.Profile)
            .Include(r => r.Votes)
            .Include(r => r.RecipeTags)
            .ThenInclude(rt => rt.Tag)
            .Include(r => r.Comments)
            .ThenInclude(c => c.User)
            .ThenInclude(u => u!.Profile)
            .FirstOrDefaultAsync(r => r.Id == comm.RecipeId);

        if (recipe == null)
        {
            return NotFound();
        }

        SetAccessRights();

        var currentUserId = _userManager.GetUserId(User);

        ViewBag.Collections = await db.Collections
            .Where(c => c.UserId == currentUserId)
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
            })
            .ToListAsync();

        return View(recipe);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> New()
    {
        Recipe recipe = new Recipe();
        recipe.Categ = await GetAllCategories();
        return View(recipe);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> New(Recipe recipe, IFormFile? ImageFile, string? TagsInput)
    {
        var imagePath = await SaveImageAsync(ImageFile);
        if (ModelState.IsValid)
        {
            recipe.ImagePath = imagePath;
            recipe.UserId = _userManager.GetUserId(User);
            db.Recipes.Add(recipe);
            await db.SaveChangesAsync();

            await SyncRecipeTagsAsync(recipe, TagsInput);
            return RedirectToAction("Index");
        }

        recipe.Categ = await GetAllCategories();
        ViewBag.TagsInput = TagsInput;
        return View(recipe);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var recipe = await db.Recipes
            .Include(r => r.RecipeTags)
            .ThenInclude(rt => rt.Tag)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe == null)
            return NotFound();

        if (!IsRecipeOwner(recipe))
            return Forbid();

        recipe.Categ = await GetAllCategories();
        ViewBag.TagsInput = string.Join(", ", recipe.RecipeTags.Select(rt => rt.Tag.Name));
        return View(recipe);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Recipe requestRecipe, IFormFile? ImageFile, string? TagsInput)
    {
        var recipe = await db.Recipes.FindAsync(id);
        if (recipe == null)
            return NotFound();

        if (!IsRecipeOwner(recipe))
            return Forbid();

        var newImagePath = await SaveImageAsync(ImageFile);
        if (ModelState.IsValid)
        {
            recipe.Title = requestRecipe.Title;
            recipe.Description = requestRecipe.Description;
            recipe.Ingredients = requestRecipe.Ingredients;
            recipe.PrepTimeMinutes = requestRecipe.PrepTimeMinutes;
            recipe.Servings = requestRecipe.Servings;
            recipe.CategoryId = requestRecipe.CategoryId;
            recipe.VideoUrl = requestRecipe.VideoUrl;

            if (newImagePath != null)
            {
                recipe.ImagePath = newImagePath;
            }

            requestRecipe.ImagePath = recipe.ImagePath;
            await db.SaveChangesAsync();

            await SyncRecipeTagsAsync(recipe, TagsInput);
            return RedirectToAction("Index");
        }

        requestRecipe.Categ = await GetAllCategories();
        ViewBag.TagsInput = TagsInput;
        return View(requestRecipe);
    }

    [NonAction]
    private async Task<string?> SaveImageAsync(IFormFile? imageFile)
    {
        if (imageFile == null || imageFile.Length == 0)
        {
            return null;
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

        if (!allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError("ImagePath", "Sunt permise doar imagini (.jpg, .jpeg, .png, .gif, .webp).");
            return null;
        }

        var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "recipes");
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = Guid.NewGuid().ToString() + extension;
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await imageFile.CopyToAsync(fileStream);
        }

        return "/images/recipes/" + uniqueFileName;
    }

    [NonAction]
    public async Task<IEnumerable<SelectListItem>> GetAllCategories()
    {
        var selectList = new List<SelectListItem>();
        var categories = await db.Categories.ToListAsync();

        foreach (var category in categories)
        {
            selectList.Add(new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.CategoryName
            });
        }

        return selectList;
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var recipe = await db.Recipes
            .Include(r => r.RecipeCollections)
            .Include(r => r.RecipeTags)
            .Include(r => r.Comments)
            .Include(r => r.Votes)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (recipe is null)
        {
            return NotFound();
        }

        if (!CanDeleteRecipe(recipe))
        {
            return Forbid();
        }

        if (recipe.RecipeCollections.Any())
        {
            db.RecipeCollections.RemoveRange(recipe.RecipeCollections);
        }
        if (recipe.RecipeTags.Any())
        {
            db.RecipeTags.RemoveRange(recipe.RecipeTags);
        }
        if (recipe.Comments.Any())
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

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> ToggleVote(int id)
    {
        var recipe = await db.Recipes.FindAsync(id);
        if (recipe == null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);
        if (userId == null)
        {
            return RedirectToAction("Show", new { id });
        }

        var existingVote = await db.Votes
            .FirstOrDefaultAsync(v => v.RecipeId == id && v.UserId == userId);

        if (existingVote != null)
        {
            db.Votes.Remove(existingVote);
            TempData["message"] = "Votul a fost eliminat.";
        }
        else
        {
            db.Votes.Add(new Vote
            {
                RecipeId = id,
                UserId = userId
            });
            TempData["message"] = "Ai votat rețeta!";
        }

        await db.SaveChangesAsync();
        return RedirectToAction("Show", new { id });
    }
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SuggestWithAi(
        [FromBody] AiSuggestRequest request,
        CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .Select(c => new CategoryOptionDto
            {
                Id = c.Id,
                Name = c.CategoryName
            })
            .ToListAsync(cancellationToken);

        var result = await _aiService.SuggestAsync(
            request?.Title,
            request?.Ingredients,
            categories,
            cancellationToken);

        return Ok(result);
    }
    [NonAction]
    private async Task SyncRecipeTagsAsync(Recipe recipe, string? tagsInput)
    {
        var tagNames = (tagsInput ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.TrimStart('#').ToLowerInvariant())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct()
            .ToList();
        
        var existingLinks = await db.RecipeTags
            .Where(rt => rt.RecipeId == recipe.Id)
            .ToListAsync();

        if (existingLinks.Any())
        {
            db.RecipeTags.RemoveRange(existingLinks);
        }

        if (tagNames.Count == 0)
        {
            await db.SaveChangesAsync();
            return;
        }
        
        var existingTags = await db.Tags
            .Where(t => tagNames.Contains(t.Name.ToLower()))
            .ToListAsync();

        var existingTagMap = existingTags.ToDictionary(t => t.Name.ToLowerInvariant());
        
        foreach (var name in tagNames)
        {
            if (!existingTagMap.TryGetValue(name, out var tag))
            {
                tag = new Tag { Name = name };
                db.Tags.Add(tag);
                await db.SaveChangesAsync(); 
                existingTagMap[name] = tag;
            }

            db.RecipeTags.Add(new RecipeTag
            {
                RecipeId = recipe.Id,
                TagId = tag.Id
            });
        }

        await db.SaveChangesAsync();
    }
}