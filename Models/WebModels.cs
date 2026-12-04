using System.ComponentModel.DataAnnotations;

namespace BibliotecaMultimedia.Api.Models;

public class AccesoModel
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Escribe tu contraseña."), StringLength(128, MinimumLength = 8), DataType(DataType.Password)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class RegistroModel : AccesoModel
{
    [Required(ErrorMessage = "Confirma tu contraseña."), Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden."), StringLength(128), DataType(DataType.Password)]
    public string Confirmacion { get; set; } = "";
}

public class RecuperarModel
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
}

public class RestablecerModel : RecuperarModel
{
    [Required, StringLength(4096)]
    public string Codigo { get; set; } = "";
    [Required(ErrorMessage = "Escribe la nueva contraseña."), StringLength(128, MinimumLength = 8), DataType(DataType.Password)]
    public string Password { get; set; } = "";
    [Required, Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden."), DataType(DataType.Password), StringLength(128)]
    public string Confirmacion { get; set; } = "";
}

public class CatalogoModel
{
    public bool MostrarPopulares { get; set; }
    public IReadOnlyList<BibliotecaMultimedia.Api.DTOs.GrupoPopularesDto> Grupos { get; set; } = [];
    public List<Contenido> Contenidos { get; set; } = [];
    public string? Buscar { get; set; }
    public string? Categoria { get; set; }
    public int Pagina { get; set; } = 1;
    public int Total { get; set; }
    public int Paginas => Math.Max(1, (int)Math.Ceiling(Total / 12d));
}

public class BibliotecaModel
{
    public List<EntradaBiblioteca> Entradas { get; set; } = [];
    public List<Genero> Generos { get; set; } = [];
    public string? Buscar { get; set; }
    public EstadoConsumo? Estado { get; set; }
    public string? Categoria { get; set; }
    public int? GeneroId { get; set; }
    public string Orden { get; set; } = "fecha";
    public int Pagina { get; set; } = 1;
    public int Total { get; set; }
    public int Paginas => Math.Max(1, (int)Math.Ceiling(Total / 12d));
    public int Pendientes { get; set; }
    public int Completados { get; set; }
}

public class DetalleModel
{
    public BibliotecaMultimedia.Api.DTOs.FichaAmpliadaDto Ficha { get; set; } = new();
    public List<BibliotecaMultimedia.Api.DTOs.ResenaPublicaDto> ResenasPublicas { get; set; } = [];
    public int PaginaResenas { get; set; } = 1;
    public int TotalResenas { get; set; }
    public Contenido Contenido { get; set; } = null!;
    public EntradaBiblioteca? Entrada { get; set; }
}

public class GeneroExplorarModel
{
    public Genero Genero { get; set; } = null!;
    public string Recurso { get; set; } = "movie";
    public int Pagina { get; set; } = 1;
    public bool HayMas { get; set; }
    public string? Aviso { get; set; }
    public IReadOnlyList<BibliotecaMultimedia.Api.DTOs.ResultadoExterno> Resultados { get; set; } = [];
    public List<Contenido> Locales { get; set; } = [];
}

public static class Etiquetas
{
    public static string Estado(EstadoConsumo estado) => estado switch
    {
        EstadoConsumo.EnCurso => "En curso",
        EstadoConsumo.EnPausa => "En pausa",
        _ => estado.ToString()
    };
    public static string Tipo(Contenido contenido) => contenido.EsAnime == true ? "Anime" : contenido.TipoContenido switch
    {
        TipoContenido.Pelicula => "Película",
        TipoContenido.Serie => "Serie",
        _ => "Videojuego"
    };
}
