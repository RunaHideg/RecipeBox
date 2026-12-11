using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers;
[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db)
    {
        _db = db;
    }
    public IActionResult Index()
    {
        var categories=_db.Categories.OrderBy(c => c.CategoryName).ToList();
        return View(categories);
    }

    [HttpGet]
    public IActionResult New()
    {
        return View();
    }

    [HttpPost]
    public IActionResult New(Category category)
    {
        if (ModelState.IsValid)
        {
            _db.Categories.Add(category);
            _db.SaveChanges();
            return RedirectToAction("Index");
        }

        return View(category);
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var category = _db.Categories.Find(id);
        if (category == null)
            return NotFound();
        return View(category);
    }

    [HttpPost]
    public IActionResult Edit(int id, Category requestCategory)
    {
        var category = _db.Categories.Find(id);
        if (category == null)
            return NotFound();
        if (ModelState.IsValid)
        {
            category.CategoryName = requestCategory.CategoryName;
            _db.SaveChanges();
            return RedirectToAction("Index");
        }

        return View(requestCategory);
    }

    [HttpPost]
    public IActionResult Delete(int id)
    {
        var category = _db.Categories.Find(id);
        if (category == null)
            return NotFound();
        _db.Categories.Remove(category);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }
}