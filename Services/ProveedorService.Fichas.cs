using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Models;
using Microsoft.Extensions.Caching.Memory;

namespace BibliotecaMultimedia.Api.Services;

public partial class ProveedorService
{
    private static readonly SemaphoreSlim fichaLock = new(1, 1);

    public Task<FichaAmpliadaDto> AmpliarContenidoAsync(Contenido contenido, CancellationToken ct)
    {
        var recurso = contenido.TipoContenido == TipoContenido.Videojuego ? "game" : contenido.TipoContenido == TipoContenido.Serie ? "tv" : "movie";
        var proveedor = recurso == "game" ? "RAWG" : "TMDB";
        var referencia = contenido.Referencias.FirstOrDefault(r => r.Proveedor == proveedor && r.TipoRecurso == recurso && int.TryParse(r.IdExterno, out var n) && n > 0);
        return referencia is null ? Task.FromResult(new FichaAmpliadaDto { Avisos = ["Esta ficha no tiene una referencia externa válida para consultar información adicional."] })
            : AmpliarAsync(recurso, int.Parse(referencia.IdExterno, CultureInfo.InvariantCulture), ct);
    }

    public async Task<FichaAmpliadaDto> AmpliarAsync(string recurso, int id, CancellationToken ct)
    {
        ValidarRecurso(recurso);
        if (id <= 0) throw new ProveedorException("Identificador inválido.", 400);
        var clave = $"ficha:{recurso}:{id}";
        await fichaLock.WaitAsync(ct);
        try
        {
            if (cache.TryGetValue(clave, out FichaAmpliadaDto? guardada)) return guardada!;
            var ficha = new FichaAmpliadaDto { Proveedor = recurso == "game" ? "RAWG" : "TMDB" };
            try
            {
                if (recurso == "game") await AmpliarJuegoAsync(id, ficha, ct);
                else await AmpliarTmdbAsync(recurso, id, ficha, ct);
            }
            catch (ProveedorException ex) { ficha.Avisos.Add(ex.Message); }
            cache.Set(clave, ficha, TimeSpan.FromMinutes(ficha.Avisos.Count > 0 ? 1 : 30));
            return ficha;
        }
        finally { fichaLock.Release(); }
    }

    public async Task<PaginaExternaDto> PorGeneroAsync(string recurso, int genero, int pagina, CancellationToken ct)
    {
        ValidarRecurso(recurso);
        if (genero <= 0 || pagina < 1 || pagina > 500) throw new ProveedorException("Género o página inválidos.", 400);
        var clave = $"genero:{recurso}:{genero}:{pagina}";
        if (cache.TryGetValue(clave, out PaginaExternaDto? guardada)) return guardada!;
        var ruta = recurso == "game" ? $"games?genres={genero}&ordering=-added&page_size=20&page={pagina}"
            : $"discover/{recurso}?with_genres={genero}&sort_by=popularity.desc&include_adult=false&language=es-ES&page={pagina}";
        JsonDocument documento;
        try { documento = await ConsultarAsync(recurso, ruta, ct); }
        catch (ProveedorException ex) when (ex.Estado == 404 && pagina > 1) { return new(pagina, false, []); }
        using var json = documento;
        var mas = pagina < 500 && (recurso == "game" ? !string.IsNullOrEmpty(Texto(json.RootElement, "next")) : Numero(json.RootElement, "total_pages") > pagina);
        var resultado = new PaginaExternaDto(pagina, mas, LeerResultados(json.RootElement, recurso));
        cache.Set(clave, resultado, TimeSpan.FromMinutes(15));
        return resultado;
    }

    private async Task AmpliarTmdbAsync(string recurso, int id, FichaAmpliadaDto ficha, CancellationToken ct)
    {
        var clasificacion = recurso == "movie" ? "release_dates" : "content_ratings";
        using var json = await ConsultarAsync(recurso, $"{recurso}/{id}?language=es-ES&append_to_response=credits,videos,images,recommendations,{clasificacion}&include_image_language=es,en,null&include_video_language=es,en,null", ct);
        var item = json.RootElement;
        if (recurso == "movie") AgregarNumero(ficha.Datos, "Duración", Numero(item, "runtime"), " min");
        else
        {
            AgregarNumero(ficha.Datos, "Temporadas", Numero(item, "number_of_seasons"));
            AgregarNumero(ficha.Datos, "Episodios", Numero(item, "number_of_episodes"));
            AgregarDato(ficha.Equipo, "Creadores", Nombres(item, "created_by"));
        }
        AgregarDato(ficha.Datos, "Estado de producción", EstadoProduccion(Texto(item, "status")));
        var votos = Numero(item, "vote_count");
        AgregarDato(ficha.Datos, "Valoración TMDB", votos > 0 ? $"{Decimal(item, "vote_average"):0.0}/10 · {votos} votos" : "Sin valoraciones disponibles");
        AgregarDato(ficha.Datos, "Clasificación por edad", ClasificacionTmdb(Objeto(item, clasificacion), recurso));
        AgregarDato(ficha.Equipo, "Compañías de producción", Nombres(item, "production_companies"));
        var creditos = Objeto(item, "credits");
        var equipo = Lista(creditos, "crew");
        AgregarDato(ficha.Equipo, "Dirección", string.Join(", ", equipo.Where(e => Texto(e, "job") == "Director").Select(e => Texto(e, "name")).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().Take(8)));
        AgregarDato(ficha.Equipo, "Guion e historia", string.Join(", ", equipo.Where(e => Texto(e, "job") is "Screenplay" or "Writer" or "Story" or "Teleplay").Select(e => Texto(e, "name")).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().Take(8)));
        foreach (var persona in Lista(creditos, "cast").OrderBy(e => Numero(e, "order")).Take(8))
        {
            var nombre = Texto(persona, "name");
            if (!string.IsNullOrWhiteSpace(nombre)) ficha.Reparto.Add(new(Limitar(nombre, 200)!, Limitar(Texto(persona, "character"), 300) ?? "Personaje no indicado", ImagenTmdb(Texto(persona, "profile_path"))));
        }
        ficha.NotaReparto = recurso == "tv" ? "Reparto y equipo de la última temporada registrados en TMDB; pueden variar entre temporadas." : "Créditos registrados en TMDB.";
        var video = Lista(Objeto(item, "videos"), "results")
            .Where(v => Texto(v, "site") == "YouTube" && Texto(v, "type") == "Trailer" && Regex.IsMatch(Texto(v, "key") ?? "", "^[A-Za-z0-9_-]{11}$"))
            .OrderByDescending(v => Verdadero(v, "official")).ThenByDescending(v => Texto(v, "iso_639_1") == "es").FirstOrDefault();
        if (video.ValueKind == JsonValueKind.Object)
        {
            ficha.TrailerUrl = "https://www.youtube.com/watch?v=" + Texto(video, "key");
            ficha.TrailerNombre = $"Ver tráiler · {Texto(video, "iso_639_1") ?? "idioma no indicado"}{(Verdadero(video, "official") ? " · oficial" : "")}";
        }
        var imagenes = Objeto(item, "images");
        ficha.Imagenes = Lista(imagenes, "backdrops").Concat(Lista(imagenes, "posters"))
            .Select(i => ImagenTmdb(Texto(i, "file_path"))).OfType<string>().Distinct().Take(6).ToList();
        ficha.Relacionadas = LeerResultados(Objeto(item, "recommendations"), recurso).Where(r => r.IdExterno != id).Take(8).ToList();
        if (ficha.Relacionadas.Count == 0)
        {
            var genero = Lista(item, "genres").Select(g => Numero(g, "id")).FirstOrDefault(n => n > 0);
            if (genero > 0)
            {
                ficha.TituloRelacionadas = "Más de este género";
                try { ficha.Relacionadas = (await PorGeneroAsync(recurso, genero, 1, ct)).Resultados.Where(r => r.IdExterno != id).Take(8).ToList(); }
                catch (ProveedorException) { ficha.Avisos.Add("Las obras relacionadas no están disponibles en este momento."); }
            }
        }
    }

    private async Task AmpliarJuegoAsync(int id, FichaAmpliadaDto ficha, CancellationToken ct)
    {
        ficha.TituloRelacionadas = "Más de este género";
        ficha.AvisoTrailer = "Tráiler no disponible para este videojuego.";
        using var json = await ConsultarAsync("game", $"games/{id}?", ct);
        var item = json.RootElement;
        AgregarDato(ficha.Equipo, "Desarrolladora", Nombres(item, "developers"));
        AgregarDato(ficha.Equipo, "Editora (publisher)", Nombres(item, "publishers"));
        AgregarDato(ficha.Datos, "Plataformas", string.Join(", ", Lista(item, "platforms").Select(p => Texto(Objeto(p, "platform"), "name")).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().Take(12)));
        AgregarDato(ficha.Datos, "Clasificación ESRB", Texto(Objeto(item, "esrb_rating"), "name") ?? "No disponible");
        var votos = Numero(item, "ratings_count");
        AgregarDato(ficha.Datos, "Valoración RAWG", votos > 0 ? $"{Decimal(item, "rating"):0.0}/5 · {votos} votos" : "Sin valoraciones disponibles");
        AgregarNumero(ficha.Datos, "Metacritic", Numero(item, "metacritic"), "/100");
        try
        {
            using var capturas = await ConsultarAsync("game", $"games/{id}/screenshots?page_size=6", ct);
            ficha.Imagenes = Lista(capturas.RootElement, "results").Select(i => ImagenRawg(Texto(i, "image"))).OfType<string>().Distinct().Take(6).ToList();
        }
        catch (ProveedorException) { ficha.Avisos.Add("La galería no está disponible en este momento."); }
        var genero = Lista(item, "genres").Select(g => Numero(g, "id")).FirstOrDefault(n => n > 0);
        if (genero > 0)
        {
            try { ficha.Relacionadas = (await PorGeneroAsync("game", genero, 1, ct)).Resultados.Where(r => r.IdExterno != id).Take(8).ToList(); }
            catch (ProveedorException) { ficha.Avisos.Add("Las obras del mismo género no están disponibles en este momento."); }
        }
    }

    private static List<ResultadoExterno> LeerResultados(JsonElement root, string recurso) => Lista(root, "results")
        .Where(e => Numero(e, "id") > 0 && !Verdadero(e, "adult"))
        .Take(20).Select(e => new ResultadoExterno(Numero(e, "id"), recurso, Limitar(Texto(e, recurso == "movie" ? "title" : "name"), 500) ?? "Sin título", Imagen(e, recurso), Fecha(e, recurso), EsAnime(e, recurso))).ToList();
    private static JsonElement Objeto(JsonElement root, string nombre) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Object ? v : default;
    private static IEnumerable<JsonElement> Lista(JsonElement root, string nombre) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object) : [];
    private static int Numero(JsonElement root, string nombre) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : 0;
    private static decimal Decimal(JsonElement root, string nombre) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var n) ? n : 0;
    private static bool Verdadero(JsonElement root, string nombre) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.True;
    private static string Nombres(JsonElement root, string nombre) => string.Join(", ", Lista(root, nombre).Select(e => Texto(e, "name")).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().Take(12));
    private static void AgregarDato(List<DatoFichaDto> datos, string etiqueta, string? valor) => datos.Add(new(etiqueta, string.IsNullOrWhiteSpace(valor) ? "No disponible" : Limitar(valor, 1500)!));
    private static void AgregarNumero(List<DatoFichaDto> datos, string etiqueta, int numero, string sufijo = "") => AgregarDato(datos, etiqueta, numero > 0 ? numero.ToString(CultureInfo.InvariantCulture) + sufijo : null);
    private static string? ImagenTmdb(string? ruta) => ruta is not null && ruta.Length < 200 && Regex.IsMatch(ruta, "^/[A-Za-z0-9_-]+\\.(jpg|png|webp)$") ? "https://image.tmdb.org/t/p/w780" + ruta : null;
    private static string? ImagenRawg(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https" && u.Host == "media.rawg.io" && string.IsNullOrEmpty(u.UserInfo) && u.IsDefaultPort ? Limitar(url, 2048) : null;
    private static string? EstadoProduccion(string? estado) => estado switch { "Released" => "Estrenada", "Returning Series" => "En emisión", "Ended" => "Finalizada", "Canceled" => "Cancelada", "In Production" => "En producción", "Post Production" => "Posproducción", "Planned" => "Planeada", _ => estado };
    private static string ClasificacionTmdb(JsonElement root, string recurso)
    {
        var resultados = Lista(root, "results").OrderBy(e => Texto(e, "iso_3166_1") switch { "BO" => 0, "ES" => 1, "US" => 2, _ => 3 });
        foreach (var pais in resultados)
        {
            var valores = recurso == "movie" ? Lista(pais, "release_dates").Select(r => Texto(r, "certification")) : new[] { Texto(pais, "rating") };
            var calificaciones = valores.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().Take(3).ToList();
            if (calificaciones.Count > 0) return $"{string.Join(" / ", calificaciones)} · {Texto(pais, "iso_3166_1") ?? "país no indicado"}";
        }
        return "No disponible";
    }
}
