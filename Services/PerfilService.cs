using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace BibliotecaMultimedia.Api.Services;

public class PerfilService(BibliotecaDbContext db, BibliotecaService biblioteca)
{
    public async Task<PerfilSalidaDto?> ObtenerAsync(string usuarioId, int paginaFavoritas = 1, int paginaOpiniones = 1)
    {
        var usuario = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == usuarioId);
        if (usuario is null) return null;
        var q = biblioteca.Propias(usuarioId).AsNoTracking();
        var estadisticas = await q.GroupBy(e => 1).Select(g => new EstadisticasPerfilDto
        {
            Total = g.Count(),
            Peliculas = g.Count(e => e.Contenido.TipoContenido == TipoContenido.Pelicula && e.Contenido.EsAnime != true),
            Series = g.Count(e => e.Contenido.TipoContenido == TipoContenido.Serie && e.Contenido.EsAnime != true),
            Anime = g.Count(e => e.Contenido.EsAnime == true),
            Videojuegos = g.Count(e => e.Contenido.TipoContenido == TipoContenido.Videojuego),
            Pendientes = g.Count(e => e.Estado == EstadoConsumo.Pendiente), EnCurso = g.Count(e => e.Estado == EstadoConsumo.EnCurso),
            Completadas = g.Count(e => e.Estado == EstadoConsumo.Completado), EnPausa = g.Count(e => e.Estado == EstadoConsumo.EnPausa),
            Abandonadas = g.Count(e => e.Estado == EstadoConsumo.Abandonado), Favoritas = g.Count(e => e.Favorita),
            Opiniones = g.Count(e => e.Resena != null && e.Resena != "")
        }).SingleOrDefaultAsync() ?? new EstadisticasPerfilDto();
        var favoritas = await q.Where(e => e.Favorita).OrderByDescending(e => e.FechaModificacionUtc).ThenBy(e => e.EntradaBibliotecaId)
            .Skip((paginaFavoritas - 1) * 8).Take(8).ToListAsync();
        var opiniones = await q.Where(e => e.Resena != null && e.Resena != "").OrderByDescending(e => e.FechaModificacionUtc).ThenBy(e => e.EntradaBibliotecaId)
            .Skip((paginaOpiniones - 1) * 8).Take(8).ToListAsync();
        return new(usuario.Nickname, usuario.Avatar, usuario.FechaRegistroUtc, estadisticas,
            new(paginaFavoritas, 8, estadisticas.Favoritas, favoritas.Select(e => e.Salida()).ToList()),
            new(paginaOpiniones, 8, estadisticas.Opiniones, opiniones.Select(e => e.Salida()).ToList()));
    }

    public async Task<string?> ActualizarAsync(string usuarioId, PerfilActualizarDto dto)
    {
        var usuario = await db.Users.SingleOrDefaultAsync(u => u.Id == usuarioId);
        if (usuario is null) return "La cuenta ya no está disponible.";
        var normalizado = dto.Nickname.ToUpperInvariant();
        if (await db.Users.AnyAsync(u => u.Id != usuarioId && u.NicknameNormalizado == normalizado)) return "Ese nickname ya está en uso. Elige otro.";
        usuario.Nickname = dto.Nickname;
        usuario.NicknameNormalizado = normalizado;
        usuario.Avatar = dto.Avatar;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            return "Ese nickname ya está en uso. Elige otro.";
        }
        return null;
    }
}
