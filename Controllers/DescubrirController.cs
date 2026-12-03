using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiExplorerSettings(IgnoreApi = true), AutoValidateAntiforgeryToken, Authorize(Policy = "UsuarioWeb"), EnableRateLimiting("Proveedores")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DescubrirController(ProveedorService proveedores) : Controller
{
    [HttpGet("descubrir")]
    public async Task<IActionResult> Index(string? buscar, string recurso = "movie", bool soloAnime = false, CancellationToken ct = default)
    {
        var model = new DescubrirModel { Buscar = buscar, Recurso = recurso, SoloAnime = soloAnime, TmdbDisponible = proveedores.TmdbDisponible, RawgDisponible = proveedores.RawgDisponible };
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            try { model.Resultados = await proveedores.BuscarAsync(recurso, buscar, soloAnime, ct); }
            catch (ProveedorException ex) { model.Error = ex.Message; Response.StatusCode = ex.Estado; }
        }
        return View(model);
    }

    [HttpPost("descubrir/importar")]
    public async Task<IActionResult> Importar(ImportarDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        try { var id = await proveedores.ImportarAsync(dto, ct); TempData["Exito"] = "Ficha disponible en el catálogo. Ya puedes añadirla a tu biblioteca."; return Redirect($"/obra/{id}"); }
        catch (ProveedorException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index), new { recurso = dto.Recurso }); }
    }
}
