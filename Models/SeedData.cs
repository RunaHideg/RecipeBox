using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;

namespace RecipeBox.Models;

public static class SeedData
{
    public static void Initializare(IServiceProvider serviceProvider)
    {
        using var context = new ApplicationDbContext(
            serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

        const string adminId = "8e445865-a24d-4543-a6c6-9443d048cdb0";
        const string userId = "8e445865-a24d-4543-a6c6-9443d048cdb2";

        if (!context.Roles.Any())
        {
            context.Roles.AddRange(
                new IdentityRole
                {
                    Id = "2c5e174e-3b0e-446f-86af-483d56fd7210",
                    Name = "Admin",
                    NormalizedName = "ADMIN"
                },
                new IdentityRole
                {
                    Id = "2c5e174e-3b0e-446f-86af-483d56fd7212",
                    Name = "User",
                    NormalizedName = "USER"
                }
            );

            var hasher = new PasswordHasher<ApplicationUser>();

            context.Users.AddRange(
                new ApplicationUser
                {
                    Id = adminId,
                    UserName = "admin@test.com",
                    EmailConfirmed = true,
                    NormalizedEmail = "ADMIN@TEST.COM",
                    Email = "admin@test.com",
                    NormalizedUserName = "ADMIN@TEST.COM",
                    PasswordHash = hasher.HashPassword(null!, "Admin1!")
                },
                new ApplicationUser
                {
                    Id = userId,
                    UserName = "user@test.com",
                    EmailConfirmed = true,
                    NormalizedEmail = "USER@TEST.COM",
                    Email = "user@test.com",
                    NormalizedUserName = "USER@TEST.COM",
                    PasswordHash = hasher.HashPassword(null!, "User1!")
                }
            );

            context.UserRoles.AddRange(
                new IdentityUserRole<string>
                {
                    RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7210",
                    UserId = adminId
                },
                new IdentityUserRole<string>
                {
                    RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7212",
                    UserId = userId
                }
            );

            context.SaveChanges();
        }

        if (!context.Profiles.Any())
        {
            context.Profiles.AddRange(
                new Profile
                {
                    UserId = adminId,
                    DisplayName = "Admin",
                    Bio = "Administratorul platformei RecipeBox."
                },
                new Profile
                {
                    UserId = userId,
                    DisplayName = "User",
                    Bio = "Pasional de rețete simple și gustoase."
                }
            );

            context.SaveChanges();
        }

        if (!context.Categories.Any())
        {
            var micDejun = new Category { CategoryName = "Mic dejun" };
            var pranz = new Category { CategoryName = "Pranz" };
            var gustare = new Category { CategoryName = "Gustare" };
            var cina = new Category { CategoryName = "Cina" };
            var desert = new Category { CategoryName = "Desert" };

            context.Categories.AddRange(micDejun, pranz, gustare, cina, desert);
            context.SaveChanges();

            context.Recipes.AddRange(
                new Recipe
                {
                    Title = "Terci de ovăz cu fructe",
                    Description = "Pune laptele la fiert, adaugă ovăzul și pudra proteică și amestecă până când se îngroașă. Oprește focul și transferă conținutul într-un castron. Taie banana și kiwi-ul și pune-le deasupra.",
                    Ingredients = "200 ml de lapte de migdale\n50g fulgi de ovăz\no lingură pudră proteică vegetală\no banană mică\nun kiwi ",
                    PrepTimeMinutes = 10,
                    Servings = 1,
                    CategoryId = micDejun.Id,
                    UserId = userId,
                    CreatedAt = DateTime.Now.AddDays(-5),
                    ImagePath = "/images/terci.jpg"
                },
                new Recipe
                {
                    Title = "Supă de pui a la grec",
                    Description = "Pune puiul la fiert în apă rece cu un praf de sare. Curăță și taie legumele cubulețe mici. Adaugă-le în oală, alături de boabele de piper și mai fierbe 10 minute. Scoate carnea fiartă pe o farfurie și tai-o bucățele. Spală orezul și pune-l în supă. Fierbe 10-12 minute până când orezul este gata, apoi pune bucățile de pui înapoi în oală și oprește focul. Într-un bol încăpător, bate gălbenușurile până obții o compoziție omogenă. Ia câte un polonic din supa fiartă și toarnă-l treptat, în fir subțire, peste amestecul de smântână și ou, amestecând continuu cu un tel. Repetă de 3-4 ori, până când compoziția din bol ajunge la o temperatură apropiată cu cea cu supei. Toarnă dreseala în oală, amestecând ușor.",
                    Ingredients = "600-700g piept de pui\n2,5 litri de apă\n1 ceapă mare\n1 rădăcină mică de pătrunjel\n1 felie de țelină\n80-100g orez\nsare și boabe de piper\n3 gălbenușuri\n200g smântână grasă\nsucul de la o lămâie",
                    PrepTimeMinutes = 60,
                    Servings = 6,
                    CategoryId = pranz.Id,
                    UserId = userId,
                    CreatedAt = DateTime.Now.AddDays(-4),
                    ImagePath = "/images/chickenSoup.jpg"
                },
                new Recipe
                {
                    Title = "Biscuiți cu banane și merișoare",
                    Description = "Pisează bananele într-un bol. Adaugă oul, fulgii de ovăz și merișoarele și amestecă compoziția. Împarte-o în părți egale și așează-le în tavă. Dă-i la copt pentru aproximativ 15 minute, la 170 de grade, în cuptorul preîncălzit.",
                    Ingredients = "2 banane coapte\n1 ou\n20g merișoare confiate",
                    PrepTimeMinutes = 20,
                    Servings = 5,
                    CategoryId = gustare.Id,
                    UserId = adminId,
                    CreatedAt = DateTime.Now.AddDays(-3),
                    ImagePath = "/images/biscuiti.jpg"
                },
                new Recipe
                {
                    Title = "Paste carbonara",
                    Description = "Fierbe pastele urmând instrucțiunile de pe cutie. Rumenește baconul, apoi amestecă gălbenușurile și parmezanul.",
                    Ingredients = "400g spaghete\n150g bacon\n3 gălbenușuri\n100g parmezan ras\nPiper negru proaspăt",
                    PrepTimeMinutes = 25,
                    Servings = 4,
                    CategoryId = cina.Id,
                    UserId = adminId,
                    CreatedAt = DateTime.Now.AddDays(-3),
                    ImagePath = "/images/carbonara.jpg"
                },
                new Recipe
                {
                    Title = "Negresă cu ciocolată",
                    Description = "Topește ciocolata cu untul, încorporează ouăle, zahărul și făina, apoi coace 25 de minute la 180°C.",
                    Ingredients = "200g ciocolată neagră\n150g unt\n150g zahăr\n3 ouă\n100g făină",
                    PrepTimeMinutes = 35,
                    Servings = 8,
                    CategoryId = desert.Id,
                    UserId = userId,
                    CreatedAt = DateTime.Now,
                    ImagePath = "/images/negresa.jpg"
                }
            );
            context.SaveChanges();
        }
    }
}