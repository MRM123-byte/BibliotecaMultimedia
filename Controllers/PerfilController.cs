using System.Security.Claims;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Models;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiExplorerSettings(IgnoreApi = true), Authorize(Policy = "UsuarioWeb"), AutoValidateAntiforgeryToken]
[Route("mi-perfil"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PerfilController(PerfilService perfiles, BibliotecaService biblioteca) : Controller
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(int paginaFavoritas = 1, int paginaOpiniones = 1)
    {
        if (!ModelState.IsValid || paginaFavoritas < 1 || paginaFavoritas > 1000000 || paginaOpiniones < 1 || paginaOpiniones > 1000000) return BadRequest();
        var perfil = await perfiles.ObtenerAsync(UsuarioId, paginaFavoritas, paginaOpiniones);
        return perfil is null ? NotFound() : View(new PerfilModel { Perfil = perfil, Edicion = new() { Nickname = perfil.Nickname ?? "", Avatar = perfil.Avatar } });
    }

    [HttpPost("editar")]
    public async Task<IActionResult> Editar(PerfilActualizarDto dto)
    {
        if (ModelState.IsValid)
        {
            var error = await perfiles.ActualizarAsync(UsuarioId, dto);
            if (error is null) { TempData["Exito"] = "Perfil actualizado. Tu nickname identifica tus opiniones públicas."; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError("", error);
        }
        var perfil = await perfiles.ObtenerAsync(UsuarioId);
        if (perfil is null) return NotFound();
        Response.StatusCode = 400;
        return View("Index", new PerfilModel { Perfil = perfil, Edicion = dto });
    }

    [HttpPost("favoritas/{id:int}")]
    public async Task<IActionResult> Favorita(int id, FavoritaDto dto, string? returnUrl)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (!await biblioteca.MarcarFavoritaAsync(UsuarioId, id, dto.Favorita!.Value)) return NotFound();
        TempData["Exito"] = dto.Favorita.Value ? "Obra marcada como favorita." : "Obra retirada de favoritas.";
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/mi-perfil#favoritas");
    }
}
