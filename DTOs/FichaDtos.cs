namespace BibliotecaMultimedia.Api.DTOs;

public record DatoFichaDto(string Etiqueta, string Valor);
public record PersonaFichaDto(string Nombre, string Papel, string? ImagenUrl);
public class FichaAmpliadaDto
{
    public string? Proveedor { get; set; }
    public List<DatoFichaDto> Datos { get; set; } = [];
    public List<DatoFichaDto> Equipo { get; set; } = [];
    public List<PersonaFichaDto> Reparto { get; set; } = [];
    public string? NotaReparto { get; set; }
    public string? TrailerUrl { get; set; }
    public string? TrailerNombre { get; set; }
    public string? AvisoTrailer { get; set; }
    public List<string> Imagenes { get; set; } = [];
    public IReadOnlyList<ResultadoExterno> Relacionadas { get; set; } = [];
    public string TituloRelacionadas { get; set; } = "Más del estilo";
    public List<string> Avisos { get; set; } = [];
}
