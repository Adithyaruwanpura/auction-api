using Microsoft.AspNetCore.Mvc;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private static readonly Dictionary<string, string[]> Categories = new()
    {
        ["Electronics"] = new[] { "Mobiles", "Laptops", "TVs", "Cameras" },
        ["Furniture"] = new[] { "Tables", "Chairs", "Beds", "Sofas" },
        ["Vehicles"] = new[] { "Cars", "Motorbikes", "Trucks" },
        ["Antiques"] = new[] { "Coins", "Paintings", "Clocks" },
        ["Jewellery"] = new[] { "Rings", "Necklaces", "Bracelets" },
        ["Arts"] = new[] { "Paintings", "Sculptures", "Crafts" }
    };

    [HttpGet]
    public IActionResult GetAll() => Ok(Categories);
}
