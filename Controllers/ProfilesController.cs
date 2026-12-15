using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;

namespace RecipeBox.Controllers
{
    public class ProfilesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public ProfilesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        private async Task<string?> SaveAvatarAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return null;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                return null;

            var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "avatars");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/images/avatars/{fileName}";
        }

        private void PopulateProfileCollectionsViewBag(Profile profile)
        {
            var currentUserId = _userManager.GetUserId(User);
            var isOwnerOrAdmin = (!string.IsNullOrEmpty(currentUserId) && profile.UserId == currentUserId)
                                 || User.IsInRole("Admin");

            var allCollections = profile.User?.Collections ?? Enumerable.Empty<Collection>();

            ViewBag.VisibleCollections = (isOwnerOrAdmin
                    ? allCollections
                    : allCollections.Where(c => c.IsPublic))
                .OrderBy(c => c.Name)
                .ToList();
        }

        [Authorize(Roles = "User,Admin")]
        [HttpGet]
        public async Task<IActionResult> MyProfile()
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.Profiles
                .Include(p => p.User)
                    .ThenInclude(u => u!.Recipes)
                .Include(p => p.User)
                    .ThenInclude(u => u!.Collections)
                        .ThenInclude(c => c.GetRecipeCollections)
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
            {
                return RedirectToAction("New");
            }

            PopulateProfileCollectionsViewBag(profile);
            return View("Show", profile);
        }

        [HttpGet]
        public async Task<IActionResult> Show(int id)
        {
            var profile = await _context.Profiles
                .Include(p => p.User)
                    .ThenInclude(u => u!.Recipes)
                .Include(p => p.User)
                    .ThenInclude(u => u!.Collections)
                        .ThenInclude(c => c.GetRecipeCollections)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (profile == null) return NotFound();

            PopulateProfileCollectionsViewBag(profile);
            return View(profile);
        }

        [Authorize(Roles = "User,Admin")]
        [HttpGet]
        public IActionResult New()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> New(Profile profile)
        {
            var userId = _userManager.GetUserId(User);

            if (await _context.Profiles.AnyAsync(p => p.UserId == userId))
            {
                return RedirectToAction("MyProfile");
            }

            if (ModelState.IsValid)
            {
                profile.UserId = userId;
                profile.AvatarUrl = await SaveAvatarAsync(profile.AvatarFile);

                _context.Profiles.Add(profile);
                await _context.SaveChangesAsync();
                return RedirectToAction("MyProfile");
            }

            return View(profile);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var profile = await _context.Profiles.FindAsync(id);
            if (profile == null) return NotFound();

            if (profile.UserId != _userManager.GetUserId(User))
            {
                TempData["message"] = "Nu aveți dreptul să editați acest profil.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Show", new { id = profile.Id });
            }

            return View(profile);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Edit(int id, Profile requestProfile)
        {
            var profile = await _context.Profiles.FindAsync(id);
            if (profile == null) return NotFound();

            if (profile.UserId != _userManager.GetUserId(User))
            {
                TempData["message"] = "Nu aveți dreptul să editați acest profil.";
                TempData["messageType"] = "alert-danger";
                return RedirectToAction("Show", new { id = profile.Id });
            }

            if (ModelState.IsValid)
            {
                profile.DisplayName = requestProfile.DisplayName;
                profile.Bio = requestProfile.Bio;

                var newAvatarUrl = await SaveAvatarAsync(requestProfile.AvatarFile);
                if (newAvatarUrl != null)
                {
                    profile.AvatarUrl = newAvatarUrl;
                }

                await _context.SaveChangesAsync();
                TempData["message"] = "Profilul a fost actualizat!";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Show", new { id = profile.Id });
            }

            return View(requestProfile);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            var profile = await _context.Profiles.FindAsync(id);
            if (profile == null) return NotFound();

            if (profile.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
            {
                _context.Profiles.Remove(profile);
                await _context.SaveChangesAsync();
                TempData["message"] = "Profilul a fost șters.";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Index", "Recipes");
            }

            TempData["message"] = "Nu aveți dreptul să ștergeți acest profil.";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Show", new { id = profile.Id });
        }
    }
}