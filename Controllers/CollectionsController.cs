using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers; 

public class CollectionsController : Controller
{
    private readonly ApplicationDbContext db; 

    public CollectionsController(ApplicationDbContext context)
    {
        db = context;
    }

    public async Task<IActionResult> Index()
    {
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }
        var collections = await db.Collections
            .Include(c => c.GetRecipeCollections)
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(collections);
    }

    public async Task<IActionResult> Show(int id)
    {
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }

        Collection? collection = await db.Collections
            .Include(c => c.GetRecipeCollections)
                .ThenInclude(rc => rc.Recipe)
                    .ThenInclude(r => r.Category)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (collection == null)
        {
            return NotFound();
        }
        return View(collection);
    }

    public IActionResult New()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(Collection collection)
    {
        if (ModelState.IsValid)
        {
            db.Collections.Add(collection);
            await db.SaveChangesAsync();

            TempData["message"] = "Colectia a fost creata";

            return RedirectToAction("Index");
        }
        return View(collection);
    }

    public async Task<IActionResult> Edit(int id)
    {
        Collection? collection = await db.Collections.FindAsync(id);

        if(collection == null)
        {
            return NotFound();
        }
        return View(collection);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Collection requestCollection)
    {
        Collection? collection = await db.Collections.FindAsync(id);
        if (collection is null)
        {
            return NotFound();
        }
        if (ModelState.IsValid)
        {
            collection.Name = requestCollection.Name;
            collection.IsPublic = requestCollection.IsPublic;

            await db.SaveChangesAsync();

            TempData["message"] = "Colectia a fost updatata <3";
            return RedirectToAction("Index");
        }
        else
        {
            return View(requestCollection);
        }
    }

    public async Task<IActionResult> Delete(int id)
    {
        Collection? collection = await db.Collections
            .Include(c => c.GetRecipeCollections)
            .FirstOrDefaultAsync(c => c.Id == id);
        
        if(collection == null)
        {
            return NotFound();
        }

        db.RecipeCollections.RemoveRange(collection.GetRecipeCollections);
        db.Collections.Remove(collection);

        await db.SaveChangesAsync();
        TempData["message"] = "Colectia a fost stearsa";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRecipe(int recipeId, int collectionId)
    {
        bool alreadyExists = await db.RecipeCollections
            .AnyAsync(rc => rc.RecipeId == recipeId && rc.CollectionId == collectionId);

        if (alreadyExists)
        {
            TempData["error"] = "Aceasta reteta este deja salvata in colectia selectata";
            return Redirect("/Recipes/Show/" + recipeId);
        }

        var recipeCollection = new RecipeCollection
        {
            RecipeId = recipeId,
            CollectionId = collectionId
        };

        db.RecipeCollections.Add(recipeCollection);
        await db.SaveChangesAsync();

        TempData["message"] = "Reteta a fost adaugata in colectie.";
        return Redirect("/Recipes/Show/" + recipeId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveRecipe(int collectionId, int recipeId)
    {
        var link = await db.RecipeCollections
            .FirstOrDefaultAsync(rc => rc.CollectionId == collectionId && rc.RecipeId == recipeId);

        if (link is not null)
        {
            db.RecipeCollections.Remove(link);
            await db.SaveChangesAsync();
            TempData["message"] = "Reteta a fost eliminata din colectie.";
        }
        return Redirect("/Collections/Show/" + collectionId);
    }
}

