using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaMultimedia.Api.Services;

public class BibliotecaService(BibliotecaDbContext db)
{
    public IQueryable<ResenaPublicaDto> Publicas(int contenidoId) => db.EntradasBiblioteca.AsNoTracking()
        .Where(e => e.ContenidoId == contenidoId && e.ResenaPublica && e.Resena != null && e.Resena != "")
        .OrderByDescending(e => e.FechaModificacionUtc).ThenBy(e => e.EntradaBibliotecaId)
        .Select(e => new ResenaPublicaDto(e.Resena!, e.Puntuacion, e.FechaModificacionUtc, e.Usuario.Nickname ?? "Lector de la comunidad"));

    public IQueryable<EntradaBiblioteca> Propias(string usuarioId) => db.EntradasBiblioteca
        .Include(e => e.Contenido).Where(e => e.UsuarioId == usuarioId);

    public async Task<(EntradaBiblioteca? Entrada, string? Error)> AgregarAsync(string usuarioId, int contenidoId, EstadoConsumo estado = EstadoConsumo.Pendiente)
    {
        if (!Enum.IsDefined(estado)) return (null, "Estado no válido");
        var contenido = await db.Contenidos.FindAsync(contenidoId);
        if (contenido is null) return (null, "El contenido indicado no existe");
        if (await Propias(usuarioId).AnyAsync(e => e.ContenidoId == contenidoId))
            return (null, "La obra ya está en tu biblioteca");
        var entrada = new EntradaBiblioteca { UsuarioId = usuarioId, Contenido = contenido, Estado = estado };
        db.EntradasBiblioteca.Add(entrada);
        await db.SaveChangesAsync();
        return (entrada, null);
    }

    public async Task<bool> ActualizarAsync(string usuarioId, int id, BibliotecaActualizarDto dto)
    {
        var entrada = await Propias(usuarioId).SingleOrDefaultAsync(e => e.EntradaBibliotecaId == id);
        if (entrada is null) return false;
        entrada.Estado = dto.Estado;
        entrada.Puntuacion = dto.Puntuacion;
        entrada.Resena = string.IsNullOrWhiteSpace(dto.Resena) ? null : dto.Resena.Trim();
        entrada.ResenaPublica = entrada.Resena is not null && dto.ResenaPublica;
        entrada.FechaModificacionUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EliminarAsync(string usuarioId, int id)
    {
        var entrada = await Propias(usuarioId).SingleOrDefaultAsync(e => e.EntradaBibliotecaId == id);
        if (entrada is null) return false;
        db.EntradasBiblioteca.Remove(entrada);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarcarFavoritaAsync(string usuarioId, int id, bool favorita)
    {
        var entrada = await db.EntradasBiblioteca.SingleOrDefaultAsync(e => e.UsuarioId == usuarioId && e.EntradaBibliotecaId == id);
        if (entrada is null) return false;
        entrada.Favorita = favorita;
        entrada.FechaModificacionUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return true;
    }
}
