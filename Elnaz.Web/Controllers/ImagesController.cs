using Elnaz.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Elnaz.Web.Controllers;

public class ImagesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ImagesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("/images/product/{productId:int}")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Product(int productId)
    {
        var image = await _context.ProductImages
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.ProductId == productId);

        if (image == null || image.Data.Length == 0)
            return NotFound();

        return File(image.Data, image.ContentType);
    }
}
