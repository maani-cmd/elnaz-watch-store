using Elnaz.Web.Data;
using Elnaz.Web.Models.Entities;
using Elnaz.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Elnaz.Tests;

public static class TestDbFactory
{
    public static ApplicationDbContext CreateSqliteContext(out SqliteConnection connection)
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    public static async Task<(ApplicationUser User, Address Address, Category Category, Product Watch)> SeedBasicAsync(
        ApplicationDbContext db,
        decimal price = 15000m,
        int stock = 10)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "customer@elnaz.pk",
            Email = "customer@elnaz.pk"
        };
        db.Users.Add(user);

        var address = new Address
        {
            UserId = user.Id,
            Label = "Home",
            RecipientName = "Sana Tariq",
            Phone = "+92-300-1112233",
            AddressLine1 = "House 12, Street 4",
            City = "Lahore",
            Province = "Punjab",
            IsDefault = true
        };
        db.Addresses.Add(address);

        var category = new Category { Name = "Classic", Description = "Classic watches" };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var watch = new Product
        {
            Name = "Elnaz Noor Ivory",
            SKU = $"ELN-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
            Description = "Ivory watch",
            Price = price,
            Stock = stock,
            CategoryId = category.Id,
            DialColour = "Ivory",
            StrapMaterial = "Leather",
            CaseSizeMm = 32,
            WaterResistance = "3 ATM",
            IsActive = true
        };
        db.Products.Add(watch);
        await db.SaveChangesAsync();

        return (user, address, category, watch);
    }
}
