using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers;

public class CommentsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public CommentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        db = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        Comment? comm = await db.Comments.FindAsync(id);

        if (comm is null)
        {
            return NotFound();
        }

        if (comm.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            db.Comments.Remove(comm);
            await db.SaveChangesAsync();
            TempData["message"] = "Comentariul a fost șters.";
            TempData["messageType"] = "alert-success";
            return Redirect("/Recipes/Show/" + comm.RecipeId);
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să ștergeți comentariul";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Recipes/Show/" + comm.RecipeId);
        }
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        Comment? comm = await db.Comments.FindAsync(id);

        if (comm is null)
        {
            return NotFound();
        }

        if (comm.UserId == _userManager.GetUserId(User))
        {
            return View(comm);
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să editați comentariul";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Recipes/Show/" + comm.RecipeId);
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Edit(int id, Comment requestComment)
    {
        Comment? comm = await db.Comments.FindAsync(id);

        if (comm is null)
        {
            return NotFound();
        }

        if (User.IsInRole("Admin") && comm.UserId != _userManager.GetUserId(User))
        {
            TempData["message"] = "Nu aveți dreptul să editați comentariul";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Recipes/Show/" + comm.RecipeId);
        }

        if (ModelState.IsValid)
        {
            comm.Content = requestComment.Content;
            await db.SaveChangesAsync();
            TempData["message"] = "Comentariul a fost actualizat.";
            TempData["messageType"] = "alert-success";
            return Redirect("/Recipes/Show/" + comm.RecipeId);
        }
        else
        {
            requestComment.Id = id;
            requestComment.RecipeId = comm.RecipeId;
            return View(requestComment);
        }
    }
}