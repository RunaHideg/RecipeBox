using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers;

public class CollectionsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public CollectionsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    private void SetAccessRights()
    {
        ViewBag.UserCurent = _userManager.GetUserId(User);
        ViewBag.EsteAdmin = User.IsInRole("Admin");
    }

    private bool CanModify(Collection collection)
    {
        var currentUserId = _userManager.GetUserId(User);
        bool isOwner = !string.IsNullOrEmpty(currentUserId) && collection.UserId == currentUserId;
        return isOwner || User.IsInRole("Admin");
    }

    public async Task<IActionResult> Index()
    {
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
        }

        SetAccessRights();

        var currentUserId = ViewBag.UserCurent as string;
        bool isAdmin = ViewBag.EsteAdmin == true;

        IQueryable<Collection> query = db.Collections
            .Include(c => c.GetRecipeCollections)
            .Include(c => c.User);

        if (!isAdmin)
        {
            if (!string.IsNullOrEmpty(currentUserId))
            {
                query = query.Where(c => c.IsPublic || c.UserId == currentUserId);
            }
            else
            {
                query = query.Where(c => c.IsPublic);
            }
        }

        var collections = await query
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
            .Include(c => c.User)
            .Include(c => c.GetRecipeCollections)
                .ThenInclude(rc => rc.Recipe)
                    .ThenInclude(r => r.Category)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (collection == null)
        {
            return NotFound();
        }

        if (!collection.IsPublic && !CanModify(collection))
        {
            return Forbid();
        }

        SetAccessRights();
        ViewBag.CanModify = CanModify(collection);

        return View(collection);
    }

    [Authorize]
    public IActionResult New()
    {
        SetAccessRights();
        return View(new Collection { IsPublic = true });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(Collection collection)
    {
        collection.UserId = _userManager.GetUserId(User);

        if (ModelState.IsValid)
        {
            db.Collections.Add(collection);
            await db.SaveChangesAsync();

            TempData["message"] = "Colectia a fost creata";
            return RedirectToAction("Index");
        }

        SetAccessRights();
        return View(collection);
    }

    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        Collection? collection = await db.Collections.FindAsync(id);

        if (collection == null)
        {
            return NotFound();
        }

        if (!CanModify(collection))
        {
            return Forbid();
        }

        SetAccessRights();
        return View(collection);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Collection requestCollection)
    {
        Collection? collection = await db.Collections.FindAsync(id);
        if (collection is null)
        {
            return NotFound();
        }

        if (!CanModify(collection))
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            collection.Name = requestCollection.Name;
            collection.IsPublic = requestCollection.IsPublic;

            await db.SaveChangesAsync();

            TempData["message"] = "Colectia a fost updatata <3";
            return RedirectToAction("Index");
        }

        SetAccessRights();
        return View(requestCollection);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        Collection? collection = await db.Collections
            .Include(c => c.GetRecipeCollections)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (collection == null)
        {
            return NotFound();
        }

        if (!CanModify(collection))
        {
            return Forbid();
        }

        db.RecipeCollections.RemoveRange(collection.GetRecipeCollections);
        db.Collections.Remove(collection);

        await db.SaveChangesAsync();
        TempData["message"] = "Colectia a fost stearsa";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRecipe(int recipeId, int collectionId)
    {
        var collection = await db.Collections.FindAsync(collectionId);
        if (collection == null)
        {
            return NotFound();
        }

        if (!collection.IsPublic && !CanModify(collection))
        {
            return Forbid();
        }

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
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveRecipe(int collectionId, int recipeId)
    {
        var collection = await db.Collections.FindAsync(collectionId);
        if (collection == null)
        {
            return NotFound();
        }

        if (!CanModify(collection))
        {
            return Forbid();
        }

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