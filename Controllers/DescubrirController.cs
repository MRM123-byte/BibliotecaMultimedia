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
    public async Task<IActionResult> Index(string? buscar, string recurso = "todos", bool soloAnime = false, int pagina = 1, CancellationToken ct = default)
    {
        if (!ModelState.IsValid || pagina < 1 || pagina > 500 || buscar?.Length > 100 || recurso is not ("todos" or "movie" or "tv" or "anime" or "game") || recurso == "game" && soloAnime) return BadRequest();
        if (recurso == "anime") soloAnime = true;
        var model = new DescubrirModel { Buscar = buscar, Recurso = recurso, SoloAnime = soloAnime, Pagina = pagina, TmdbDisponible = proveedores.TmdbDisponible, RawgDisponible = proveedores.RawgDisponible };
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            if (recurso is "todos" or "anime")
            {
                var obras = new List<ResultadoExterno>();
                var errores = new List<string>();
                foreach (var tipo in soloAnime ? new[] { "movie", "tv" } : new[] { "movie", "tv", "game" })
                {
                    try
                    {
                        var resultado = await proveedores.BuscarPaginaAsync(tipo, buscar, soloAnime, pagina, ct);
                        obras.AddRange(resultado.Resultados);
                        model.HayMas |= resultado.HayMas;
                    }
                    catch (ProveedorException ex) { errores.Add($"{(tipo == "game" ? "RAWG" : "TMDB")}: {ex.Message}"); }
                }
                model.Resultados = obras;
                if (errores.Count > 0)
                {
                    model.Error = string.Join(" ", errores.Distinct());
                    if (obras.Count == 0) Response.StatusCode = 503;
                }
            }
            else
            {
                try
                {
                    var resultado = await proveedores.BuscarPaginaAsync(recurso, buscar, soloAnime, pagina, ct);
                    model.Resultados = resultado.Resultados;
                    model.HayMas = resultado.HayMas;
                }
                catch (ProveedorException ex) { model.Error = ex.Message; Response.StatusCode = ex.Estado; }
            }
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
