using System.ComponentModel.DataAnnotations;
using BibliotecaMultimedia.Api.Models;

namespace BibliotecaMultimedia.Api.DTOs;

public class BibliotecaCrearDto
{
    [Range(1, int.MaxValue)] public int ContenidoId { get; set; }
    [EnumDataType(typeof(EstadoConsumo))] public EstadoConsumo Estado { get; set; } = EstadoConsumo.Pendiente;
}
public class BibliotecaActualizarDto
{
    [EnumDataType(typeof(EstadoConsumo))] public EstadoConsumo Estado { get; set; }
    [Range(1, 10)] public byte? Puntuacion { get; set; }
    [StringLength(4000)] public string? Resena { get; set; }
    public bool ResenaPublica { get; set; }
}
public record BibliotecaSalidaDto(int EntradaBibliotecaId, int ContenidoId, string Titulo,
    TipoContenido TipoContenido, bool? EsAnime, EstadoConsumo Estado, byte? Puntuacion, string? Resena,
    DateTime FechaAgregadoUtc, DateTime FechaModificacionUtc, bool ResenaPublica, bool Favorita);
public record ResenaPublicaDto(string Resena, byte? Puntuacion, DateTime FechaModificacionUtc, string Nickname);
public class FavoritaDto
{
    [Required] public bool? Favorita { get; set; }
}
public record UsuarioSalidaDto(string UsuarioId, string Email, DateTime FechaRegistroUtc);
