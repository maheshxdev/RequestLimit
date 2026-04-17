using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    [HttpGet]
    [RateLimit]
    public IActionResult GetProducts()
    {
        return Ok(new { data = "List of products", status = "Success" });
    }

    [HttpGet("info")]
    public IActionResult GetPublicInfo()
    {
        return Ok(new { data = "Publicly accessible info" });
    }
}