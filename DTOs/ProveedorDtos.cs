using System.ComponentModel.DataAnnotations;

namespace BibliotecaMultimedia.Api.DTOs;

public class ImportarDto
{
    [Required, RegularExpression("^(movie|tv|game)$")]
    public string Recurso { get; set; } = "";
    [Range(1, int.MaxValue)] public int IdExterno { get; set; }
}

public record ResultadoExterno(int IdExterno, string Recurso, string Titulo, string? ImagenUrl, DateOnly? Fecha, bool? EsAnime);
public record PaginaExternaDto(int Pagina, bool HayMas, IReadOnlyList<ResultadoExterno> Resultados);
public record GrupoPopularesDto(string Titulo, string Descripcion, IReadOnlyList<ResultadoExterno> Obras, string? Aviso = null);
public class DescubrirModel
{
    public string? Buscar { get; set; }
    public int Pagina { get; set; } = 1;
    public bool HayMas { get; set; }
    public string Recurso { get; set; } = "todos";
    public bool SoloAnime { get; set; }
    public bool TmdbDisponible { get; set; }
    public bool RawgDisponible { get; set; }
    public string? Error { get; set; }
    public IReadOnlyList<ResultadoExterno> Resultados { get; set; } = [];
}
