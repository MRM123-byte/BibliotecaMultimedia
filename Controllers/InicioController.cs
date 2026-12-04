using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Models;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class InicioController(BibliotecaDbContext db, BibliotecaService biblioteca, ProveedorService proveedores) : Controller
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/")]
    public async Task<IActionResult> Index(string? buscar, string? categoria, int pagina = 1, string vista = "populares", CancellationToken ct = default)
    {
        buscar = buscar?.Trim();
        if (buscar?.Length > 100 || pagina < 1 || pagina > 1000000) return BadRequest();
        if (categoria is not (null or "" or "peliculas" or "series" or "anime" or "videojuegos")) return BadRequest();
        if (vista != "local" && string.IsNullOrEmpty(buscar))
            return View(new CatalogoModel { MostrarPopulares = true, Categoria = categoria, Grupos = await proveedores.PopularesAsync(categoria, ct) });
        var consulta = Categoria(db.Contenidos.AsNoTracking(), categoria);
        if (!string.IsNullOrEmpty(buscar)) consulta = consulta.Where(c => c.Titulo.Contains(buscar));
        return View(new CatalogoModel
        {
            Buscar = buscar, Categoria = categoria, Pagina = pagina, Total = await consulta.CountAsync(),
            Contenidos = await consulta.OrderByDescending(c => c.FechaCreacionUtc).ThenBy(c => c.ContenidoId).Skip((pagina - 1) * 12).Take(12).ToListAsync()
        });
    }

    [HttpGet("obra/{id:int}")]
    public async Task<IActionResult> Obra(int id, int paginaResenas = 1)
    {
        if (paginaResenas < 1 || paginaResenas > 1000000) return BadRequest();
        var contenido = await db.Contenidos.AsNoTracking().AsSplitQuery().Include(c => c.Referencias)
            .Include(c => c.Generos).ThenInclude(g => g.Genero).SingleOrDefaultAsync(c => c.ContenidoId == id);
        if (contenido is null) return View("NoEncontrado");
        var entrada = User.Identity?.IsAuthenticated == true ? await biblioteca.Propias(UsuarioId).AsNoTracking().SingleOrDefaultAsync(e => e.ContenidoId == id) : null;
        var resenas = biblioteca.Publicas(id);
        return View(new DetalleModel { Contenido = contenido, Entrada = entrada, PaginaResenas = paginaResenas,
            TotalResenas = await resenas.CountAsync(), ResenasPublicas = await resenas.Skip((paginaResenas - 1) * 10).Take(10).ToListAsync() });
    }

    [HttpGet("mi-biblioteca"), Authorize(Policy = "UsuarioWeb")]
    public async Task<IActionResult> Biblioteca(string? buscar, EstadoConsumo? estado, string? categoria, int? generoId, string orden = "fecha", int pagina = 1)
    {
        if (!ModelState.IsValid || buscar?.Length > 100 || pagina < 1 || pagina > 1000000 || (estado.HasValue && !Enum.IsDefined(estado.Value))) return BadRequest();
        var propias = biblioteca.Propias(UsuarioId).AsNoTracking();
        var consulta = propias;
        if (!string.IsNullOrWhiteSpace(buscar)) consulta = consulta.Where(e => e.Contenido.Titulo.Contains(buscar.Trim()));
        if (estado.HasValue) consulta = consulta.Where(e => e.Estado == estado);
        if (generoId.HasValue) consulta = consulta.Where(e => e.Contenido.Generos.Any(g => g.GeneroId == generoId));
        var ids = Categoria(db.Contenidos, categoria).Select(c => c.ContenidoId);
        consulta = consulta.Where(e => ids.Contains(e.ContenidoId));
        var ordenada = orden switch
        {
            "titulo" => consulta.OrderBy(e => e.Contenido.Titulo).ThenBy(e => e.EntradaBibliotecaId),
            "puntuacion" => consulta.OrderByDescending(e => e.Puntuacion.HasValue).ThenByDescending(e => e.Puntuacion).ThenBy(e => e.EntradaBibliotecaId),
            _ => consulta.OrderByDescending(e => e.FechaModificacionUtc).ThenBy(e => e.EntradaBibliotecaId)
        };
        return View(new BibliotecaModel
        {
            Buscar = buscar, Estado = estado, Categoria = categoria, GeneroId = generoId, Orden = orden, Pagina = pagina,
            Total = await consulta.CountAsync(), Pendientes = await propias.CountAsync(e => e.Estado == EstadoConsumo.Pendiente),
            Completados = await propias.CountAsync(e => e.Estado == EstadoConsumo.Completado),
            Entradas = await ordenada.Skip((pagina - 1) * 12).Take(12).ToListAsync(), Generos = await db.Generos.AsNoTracking().OrderBy(g => g.Nombre).ToListAsync()
        });
    }

    [HttpPost("mi-biblioteca/agregar"), Authorize(Policy = "UsuarioWeb")]
    public async Task<IActionResult> Agregar(BibliotecaCrearDto dto)
    {
        if (!ModelState.IsValid) return BadRequest();
        var (_, error) = await biblioteca.AgregarAsync(UsuarioId, dto.ContenidoId, dto.Estado);
        TempData[error is null ? "Exito" : "Error"] = error ?? $"Obra añadida a tu biblioteca: {Etiquetas.Estado(dto.Estado)}.";
        return RedirectToAction(nameof(Obra), new { id = dto.ContenidoId });
    }

    [HttpPost("mi-biblioteca/{id:int}/guardar"), Authorize(Policy = "UsuarioWeb")]
    public async Task<IActionResult> Guardar(int id, BibliotecaActualizarDto dto)
    {
        var entrada = await biblioteca.Propias(UsuarioId).AsNoTracking().SingleOrDefaultAsync(e => e.EntradaBibliotecaId == id);
        if (entrada is null) return NotFound();
        if (!ModelState.IsValid)
        {
            Response.StatusCode = 400;
            return View("Obra", new DetalleModel { Contenido = await db.Contenidos.Include(c => c.Generos).ThenInclude(g => g.Genero).Include(c => c.Referencias).SingleAsync(c => c.ContenidoId == entrada.ContenidoId), Entrada = entrada });
        }
        await biblioteca.ActualizarAsync(UsuarioId, id, dto);
        TempData["Exito"] = "Cambios guardados en tu biblioteca.";
        return RedirectToAction(nameof(Biblioteca));
    }

    [HttpPost("mi-biblioteca/{id:int}/retirar"), Authorize(Policy = "UsuarioWeb")]
    public async Task<IActionResult> Retirar(int id)
    {
        if (!await biblioteca.EliminarAsync(UsuarioId, id)) return NotFound();
        TempData["Exito"] = "Obra retirada de tu biblioteca.";
        return RedirectToAction(nameof(Biblioteca));
    }

    [HttpGet("acerca")]
    public IActionResult Acerca() => View();

    private static IQueryable<Contenido> Categoria(IQueryable<Contenido> consulta, string? categoria) => categoria switch
    {
        "peliculas" => consulta.Where(c => c.TipoContenido == TipoContenido.Pelicula),
        "series" => consulta.Where(c => c.TipoContenido == TipoContenido.Serie),
        "anime" => consulta.Where(c => c.EsAnime == true),
        "videojuegos" => consulta.Where(c => c.TipoContenido == TipoContenido.Videojuego),
        _ => consulta
    };
}

