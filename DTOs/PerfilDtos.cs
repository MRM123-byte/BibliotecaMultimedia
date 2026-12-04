using System.ComponentModel.DataAnnotations;

namespace BibliotecaMultimedia.Api.DTOs;

public class PerfilActualizarDto
{
    [Required(ErrorMessage = "Elige un nickname."), StringLength(30, MinimumLength = 3), RegularExpression("^[A-Za-z0-9_]+$", ErrorMessage = "Usa letras sin tildes, números o guion bajo.")]
    public string Nickname { get; set; } = "";
    [Required, RegularExpression("^(estrella|cine|luna|juego|libro|mascara)$")]
    public string Avatar { get; set; } = "estrella";
}

public class EstadisticasPerfilDto
{
    public int Total { get; set; }
    public int Peliculas { get; set; }
    public int Series { get; set; }
    public int Anime { get; set; }
    public int Videojuegos { get; set; }
    public int Pendientes { get; set; }
    public int EnCurso { get; set; }
    public int Completadas { get; set; }
    public int EnPausa { get; set; }
    public int Abandonadas { get; set; }
    public int Favoritas { get; set; }
    public int Opiniones { get; set; }
}

public record PerfilSalidaDto(string? Nickname, string Avatar, DateTime FechaRegistroUtc, EstadisticasPerfilDto Estadisticas,
    PaginaDto<BibliotecaSalidaDto> Favoritas, PaginaDto<BibliotecaSalidaDto> Opiniones);
