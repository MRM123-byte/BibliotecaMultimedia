using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiController, Route("api/perfil"), Authorize(Policy = "UsuarioApi")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PerfilApiController(PerfilService perfiles) : ControllerBase
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet, ProducesResponseType<PerfilSalidaDto>(200), ProducesResponseType(401), ProducesResponseType(400)]
    public async Task<IActionResult> Obtener([FromQuery, Range(1, 1000000)] int paginaFavoritas = 1, [FromQuery, Range(1, 1000000)] int paginaOpiniones = 1)
    {
        var perfil = await perfiles.ObtenerAsync(UsuarioId, paginaFavoritas, paginaOpiniones);
        return perfil is null ? NotFound() : Ok(perfil);
    }

    [HttpPut, ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(401), ProducesResponseType(409)]
    public async Task<IActionResult> Actualizar(PerfilActualizarDto dto)
    {
        var error = await perfiles.ActualizarAsync(UsuarioId, dto);
        return error is null ? NoContent() : Problem(statusCode: 409, title: error);
    }
}
