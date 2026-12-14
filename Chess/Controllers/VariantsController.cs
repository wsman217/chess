namespace Chess.Controllers;

using Models;
using Variants;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/variants")]
public sealed class VariantsController : ControllerBase
{
    [HttpGet]
    public ActionResult<List<VariantDto>> GetAll()
    {
        var variants = VariantRegistry.All
            .Select(v => new VariantDto(v.Id, v.Name, v.Description))
            .ToList();
        return Ok(variants);
    }
}