using Elnaz.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Data;

public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Seed Roles
        foreach (var roleName in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Seed Admin User from Environment Variables
        var adminEmail = configuration["Admin:Email"];
        var adminPassword = configuration["Admin:Password"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, AdminRole);
                    context.CustomerProfiles.Add(new CustomerProfile
                    {
                        UserId = adminUser.Id,
                        FullName = "Elnaz Administrator",
                        PhoneNumber = "+92-300-0000000"
                    });
                    await context.SaveChangesAsync();
                    logger.LogInformation("Seeded Admin account for {Email}.", adminEmail);
                }
                else
                {
                    logger.LogWarning("Failed to seed Admin account: {Errors}",
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
        else
        {
            logger.LogWarning("Admin__Email or Admin__Password not set; skipping admin user seed.");
        }

        // 3. Seed Categories (Classic, Bracelet, Casual, Luxury, Smart)
        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Category { Name = "Classic", Description = "Timeless everyday dress watches crafted with minimalist Pakistani elegance." },
                new Category { Name = "Bracelet", Description = "Delicate link and mesh bracelet timepieces that double as fine jewellery." },
                new Category { Name = "Casual", Description = "Lightweight, comfortable leather and pastel-dial watches for daily wear." },
                new Category { Name = "Luxury", Description = "Statement mother-of-pearl and rose-gold watches for festive evenings." },
                new Category { Name = "Smart", Description = "Modern hybrid and AMOLED smartwatches designed for active women." }
            );
            await context.SaveChangesAsync();
        }

        // 4. Seed 12 Fictional Watches with real product images
        var watches = new List<(string Name, string SKU, string Desc, decimal Price, int Stock, string Cat, string Dial, string Strap, int Size, string Water)>
        {
            ("Elnaz Noor Ivory", "ELN-CLS-001", "A slender ivory-dial dress watch framed in brushed rose gold, ideal for office and formal wear.", 14500m, 18, "Classic", "Ivory", "Italian Calf Leather", 32, "3 ATM"),
            ("Elnaz Meher Charcoal", "ELN-CLS-002", "Deep charcoal sunray dial paired with slim rose-gold indices and a supple black strap.", 15900m, 14, "Classic", "Charcoal", "Stitched Leather", 34, "3 ATM"),
            ("Elnaz Gulshan Petite", "ELN-CLS-003", "Vintage-inspired 28mm case with Roman numerals and a warm champagne bezel.", 13200m, 20, "Classic", "Champagne", "Suede Leather", 28, "3 ATM"),

            ("Elnaz Zoya Mesh", "ELN-BRC-004", "Featherlight Milanese rose-gold mesh bracelet with a minimalist pearl dial.", 18500m, 12, "Bracelet", "Mother of Pearl", "Rose-Gold Milanese Mesh", 30, "5 ATM"),
            ("Elnaz Haya Link", "ELN-BRC-005", "Two-tone charcoal and rose-gold stainless steel link bracelet with butterfly clasp.", 21000m, 10, "Bracelet", "Silver Mist", "Stainless Steel Link", 32, "5 ATM"),
            ("Elnaz Sana Bangle", "ELN-BRC-006", "Sleek bangle-style cuff watch designed to stack effortlessly beside your everyday bracelets.", 17200m, 15, "Bracelet", "Rose Blush", "Polished Alloy Bangle", 26, "3 ATM"),

            ("Elnaz Farah Day", "ELN-CAS-007", "Soft taupe leather strap and clean Arabic numerals for effortless university and weekend style.", 9800m, 25, "Casual", "Warm Ivory", "Vegan Leather", 34, "3 ATM"),
            ("Elnaz Amina Pastel", "ELN-CAS-008", "Pastel rose dial with quick-release sand strap and scratch-resistant mineral glass.", 10500m, 22, "Casual", "Blush Pink", "Soft Silicone & Leather", 32, "5 ATM"),

            ("Elnaz Shahnaz Pearl", "ELN-LUX-009", "Hand-finished mother-of-pearl dial accented with crystal hour markers for Eid and weddings.", 34500m, 7, "Luxury", "Iridescent Pearl", "Rose-Gold Steel", 32, "5 ATM"),
            ("Elnaz Roshan Royale", "ELN-LUX-010", "Limited-edition sapphire-coated dress piece with fluted rose-gold bezel and date window.", 42000m, 5, "Luxury", "Midnight Charcoal", "Brushed Rose-Gold Steel", 34, "10 ATM"),

            ("Elnaz Pulse Rose", "ELN-SMT-011", "AMOLED women's smartwatch with step, sleep, and heart-rate tracking plus call alerts.", 24900m, 16, "Smart", "AMOLED Custom", "Rose-Gold Milanese", 38, "IP68"),
            ("Elnaz Aura Fit", "ELN-SMT-012", "Slim fitness and wellness smartwatch in ivory & charcoal with 7-day battery life.", 22500m, 19, "Smart", "AMOLED Custom", "Ivory Fluoroelastomer", 36, "IP68")
        };

        if (!await context.Products.AnyAsync())
        {
            var categories = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);

            for (int i = 0; i < watches.Count; i++)
            {
                var w = watches[i];
                var (imgBytes, contentType, fileName) = await LoadSeedImageAsync(i, w.SKU);

                var product = new Product
                {
                    Name = w.Name,
                    SKU = w.SKU,
                    Description = w.Desc,
                    Price = w.Price,
                    Stock = w.Stock,
                    CategoryId = categories[w.Cat],
                    DialColour = w.Dial,
                    StrapMaterial = w.Strap,
                    CaseSizeMm = w.Size,
                    WaterResistance = w.Water,
                    IsActive = true,
                    Image = new ProductImage
                    {
                        ContentType = contentType,
                        FileName = fileName,
                        Data = imgBytes
                    }
                };
                context.Products.Add(product);
            }

            await context.SaveChangesAsync();
            logger.LogInformation("Seeded 12 Elnaz watches with product images.");
        }
        else
        {
            // Upgrade any existing seeded watches that still use old .png placeholder images
            var skus = watches.Select(w => w.SKU).ToList();
            var existingProducts = await context.Products
                .Include(p => p.Image)
                .Where(p => skus.Contains(p.SKU))
                .ToListAsync();

            var updated = false;
            for (int i = 0; i < watches.Count; i++)
            {
                var sku = watches[i].SKU;
                var product = existingProducts.FirstOrDefault(p => p.SKU == sku);
                if (product == null) continue;

                if (product.Image == null || (product.Image.ContentType == "image/png" && product.Image.FileName.EndsWith(".png")))
                {
                    var (imgBytes, contentType, fileName) = await LoadSeedImageAsync(i, sku);
                    if (contentType == "image/jpeg")
                    {
                        if (product.Image == null)
                        {
                            product.Image = new ProductImage
                            {
                                ProductId = product.Id,
                                Data = imgBytes,
                                ContentType = contentType,
                                FileName = fileName
                            };
                        }
                        else
                        {
                            product.Image.Data = imgBytes;
                            product.Image.ContentType = contentType;
                            product.Image.FileName = fileName;
                            product.Image.UpdatedAt = DateTime.UtcNow;
                        }
                        updated = true;
                    }
                }
            }

            if (updated)
            {
                await context.SaveChangesAsync();
                logger.LogInformation("Updated seeded watch images to uploaded JPG photos.");
            }
        }
    }

    private static async Task<(byte[] Data, string ContentType, string FileName)> LoadSeedImageAsync(int index, string sku)
    {
        var fileName = $"watch-{(index + 1):D2}.jpg";
        var path = Path.Combine(AppContext.BaseDirectory, "SeedImages", fileName);
        if (File.Exists(path))
        {
            return (await File.ReadAllBytesAsync(path), "image/jpeg", fileName);
        }

        return (PlaceholderImageGenerator.CreateWatchPng(index), "image/png", $"{sku.ToLowerInvariant()}.png");
    }
}
