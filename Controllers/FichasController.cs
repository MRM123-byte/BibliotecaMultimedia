using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiController, Route("api/contenidos/{id:int}/ficha"), EnableRateLimiting("Proveedores")]
public class FichasController(BibliotecaDbContext db, ProveedorService proveedores) : ControllerBase
{
    [HttpGet, ProducesResponseType<FichaAmpliadaDto>(200), ProducesResponseType(404), ProducesResponseType(429)]
    public async Task<ActionResult<FichaAmpliadaDto>> Obtener(int id, CancellationToken ct)
    {
        var contenido = await db.Contenidos.AsNoTracking().Include(c => c.Referencias).SingleOrDefaultAsync(c => c.ContenidoId == id, ct);
        if (contenido is null) return NotFound();
        return Ok(await proveedores.AmpliarContenidoAsync(contenido, ct));
    }
}
