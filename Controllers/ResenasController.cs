using System.ComponentModel.DataAnnotations;
using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiController, Route("api/contenidos/{id:int}/resenas")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ResenasController(BibliotecaDbContext db, BibliotecaService biblioteca) : ControllerBase
{
    [HttpGet, ProducesResponseType<PaginaDto<ResenaPublicaDto>>(200), ProducesResponseType<ProblemDetails>(404), ProducesResponseType<ValidationProblemDetails>(400)]
    public async Task<ActionResult<PaginaDto<ResenaPublicaDto>>> Listar(int id,
        [FromQuery, Range(1, 1000000)] int pagina = 1, [FromQuery, Range(1, 100)] int tamano = 10)
    {
        if (!await db.Contenidos.AnyAsync(c => c.ContenidoId == id)) return NotFound();
        var consulta = biblioteca.Publicas(id);
        return Ok(new PaginaDto<ResenaPublicaDto>(pagina, tamano, await consulta.CountAsync(),
            await consulta.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync()));
    }
}
