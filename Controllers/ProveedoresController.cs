using System.ComponentModel.DataAnnotations;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiController, Route("api/proveedores"), Authorize(Policy = "UsuarioApi"), EnableRateLimiting("Proveedores")]
[ProducesResponseType(401), ProducesResponseType(429), ProducesResponseType<ProblemDetails>(503)]
public class ProveedoresController(ProveedorService proveedores) : ControllerBase
{
    [HttpGet("buscar"), ProducesResponseType<IReadOnlyList<ResultadoExterno>>(200), ProducesResponseType<ValidationProblemDetails>(400)]
    public async Task<IActionResult> Buscar([FromQuery, Required, RegularExpression("^(movie|tv|game)$")] string recurso,
        [FromQuery, Required, StringLength(100, MinimumLength = 1)] string titulo, [FromQuery] bool soloAnime = false, CancellationToken ct = default)
    {
        try { return Ok(await proveedores.BuscarAsync(recurso, titulo, soloAnime, ct)); }
        catch (ProveedorException ex) { return Problem(statusCode: ex.Estado, title: ex.Message); }
    }

    [HttpPost("importar"), ProducesResponseType(200), ProducesResponseType<ValidationProblemDetails>(400), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Importar(ImportarDto dto, CancellationToken ct)
    {
        try { var id = await proveedores.ImportarAsync(dto, ct); return Ok(new { contenidoId = id, url = $"/api/contenidos/{id}" }); }
        catch (ProveedorException ex) { return Problem(statusCode: ex.Estado, title: ex.Message); }
    }
}
