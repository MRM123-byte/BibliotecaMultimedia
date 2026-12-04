using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.DTOs;
using BibliotecaMultimedia.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace BibliotecaMultimedia.Api.Services;

public class ProveedorException(string mensaje, int estado = 503) : Exception(mensaje)
{
    public int Estado { get; } = estado;
}

public partial class ProveedorService(IHttpClientFactory clientes, IConfiguration config, BibliotecaDbContext db, IMemoryCache cache)
{
    private static readonly SemaphoreSlim popularesLock = new(1, 1);
    public bool TmdbDisponible => !string.IsNullOrWhiteSpace(config["Proveedores:TmdbToken"]);
    public bool RawgDisponible => !string.IsNullOrWhiteSpace(config["Proveedores:RawgKey"]);

    public async Task<IReadOnlyList<GrupoPopularesDto>> PopularesAsync(string? categoria, CancellationToken ct)
    {
        var meses = Math.Clamp(config.GetValue("Descubrimiento:JuegosMeses", 12), 1, 24);
        var hoy = DateTime.UtcNow.Date;
        var desde = hoy.AddMonths(-meses).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hasta = hoy.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fuentes = new List<(string Recurso, string Ruta, string Titulo, string Descripcion, int Cantidad)>();
        if (categoria == "anime")
        {
            foreach (var recurso in new[] { "movie", "tv" })
                fuentes.Add((recurso, $"discover/{recurso}?with_genres=16&with_original_language=ja&sort_by=popularity.desc&include_adult=false&language=es-ES&page=1",
                    recurso == "movie" ? "Películas de anime populares" : "Series de anime populares", "TMDB · popularidad actual; animación en japonés como aproximación al anime.", 6));
        }
        else
        {
            if (categoria is null or "" or "peliculas") fuentes.Add(("movie", "trending/movie/week?language=es-ES", "Películas esta semana", "Tendencias semanales de TMDB.", categoria == "peliculas" ? 12 : 8));
            if (categoria is null or "" or "series") fuentes.Add(("tv", "trending/tv/week?language=es-ES", "Series esta semana", "Tendencias semanales de TMDB.", categoria == "series" ? 12 : 8));
            if (categoria is null or "" or "videojuegos") fuentes.Add(("game", $"games?dates={desde},{hasta}&ordering=-added&page_size=12", "Videojuegos recientes destacados", $"RAWG · lanzados en los últimos {meses} meses, ordenados por incorporaciones a bibliotecas de sus usuarios.", categoria == "videojuegos" ? 12 : 8));
        }
        var grupos = new List<GrupoPopularesDto>();
        foreach (var fuente in fuentes)
        {
            var clave = "populares:" + fuente.Ruta;
            await popularesLock.WaitAsync(ct);
            try
            {
                if (!cache.TryGetValue(clave, out GrupoPopularesDto? grupo))
                {
                    try
                    {
                        using var json = await ConsultarAsync(fuente.Recurso, fuente.Ruta, ct);
                        var obras = new List<ResultadoExterno>();
                        if (json.RootElement.TryGetProperty("results", out var lista) && lista.ValueKind == JsonValueKind.Array)
                            foreach (var item in lista.EnumerateArray().Take(20))
                            {
                                if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("id", out var id) || !id.TryGetInt32(out var numero) || numero <= 0) continue;
                                if (item.TryGetProperty("adult", out var adulto) && adulto.ValueKind == JsonValueKind.True) continue;
                                obras.Add(new(numero, fuente.Recurso, Limitar(Texto(item, fuente.Recurso == "movie" ? "title" : "name"), 500) ?? "Sin título", Imagen(item, fuente.Recurso), Fecha(item, fuente.Recurso), EsAnime(item, fuente.Recurso)));
                            }
                        grupo = new(fuente.Titulo, fuente.Descripcion, obras);
                        cache.Set(clave, grupo, TimeSpan.FromMinutes(Math.Clamp(config.GetValue("Descubrimiento:CacheMinutos", 15), 1, 60)));
                    }
                    catch (ProveedorException ex)
                    {
                        grupo = new(fuente.Titulo, fuente.Descripcion, [], ex.Message);
                        cache.Set(clave, grupo, TimeSpan.FromMinutes(1));
                    }
                }
                grupos.Add(grupo! with { Obras = grupo!.Obras.Take(fuente.Cantidad).ToList() });
            }
            finally { popularesLock.Release(); }
        }
        return grupos;
    }

    public async Task<IReadOnlyList<ResultadoExterno>> BuscarAsync(string recurso, string texto, bool soloAnime, CancellationToken ct)
        => (await BuscarPaginaAsync(recurso, texto, soloAnime, 1, ct)).Resultados;

    public async Task<PaginaExternaDto> BuscarPaginaAsync(string recurso, string texto, bool soloAnime, int pagina, CancellationToken ct)
    {
        ValidarRecurso(recurso);
        if (pagina < 1 || pagina > 500) throw new ProveedorException("La página debe estar entre 1 y 500.", 400);
        if (string.IsNullOrWhiteSpace(texto) || texto.Length > 100) throw new ProveedorException("Escribe un título de entre 1 y 100 caracteres.", 400);
        var clave = $"busqueda:{recurso}:{soloAnime}:{pagina}:{texto.Trim().ToLowerInvariant()}";
        if (cache.TryGetValue(clave, out PaginaExternaDto? guardados)) return guardados!;
        var query = Uri.EscapeDataString(texto.Trim());
        JsonDocument documento;
        try { documento = await ConsultarAsync(recurso, recurso == "game" ? $"games?search={query}&page_size=20&page={pagina}" : $"search/{recurso}?query={query}&language=es-ES&include_adult=false&page={pagina}", ct); }
        catch (ProveedorException ex) when (ex.Estado == 404 && pagina > 1)
        {
            var vacia = new PaginaExternaDto(pagina, false, []);
            cache.Set(clave, vacia, TimeSpan.FromMinutes(3));
            return vacia;
        }
        using var json = documento;
        var resultados = new List<ResultadoExterno>();
        if (json.RootElement.TryGetProperty("results", out var lista) && lista.ValueKind == JsonValueKind.Array)
        foreach (var item in lista.EnumerateArray().Take(20))
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("id", out var id) || !id.TryGetInt32(out var numero) || numero <= 0) continue;
            var anime = EsAnime(item, recurso);
            if (soloAnime && anime != true) continue;
            resultados.Add(new(numero, recurso, Limitar(Texto(item, recurso == "movie" ? "title" : "name"), 500) ?? "Sin título", Imagen(item, recurso), Fecha(item, recurso), anime));
        }
        var hayMas = pagina < 500 && (recurso == "game"
            ? json.RootElement.TryGetProperty("next", out var siguiente) && siguiente.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(siguiente.GetString())
            : json.RootElement.TryGetProperty("total_pages", out var paginas) && paginas.TryGetInt32(out var total) && pagina < total);
        var salida = new PaginaExternaDto(pagina, hayMas, resultados);
        cache.Set(clave, salida, TimeSpan.FromMinutes(3));
        return salida;
    }

    public async Task<int> ImportarAsync(ImportarDto dto, CancellationToken ct)
    {
        ValidarRecurso(dto.Recurso);
        if (dto.IdExterno <= 0) throw new ProveedorException("Identificador externo inválido.", 400);
        var proveedor = dto.Recurso == "game" ? "RAWG" : "TMDB";
        var externo = dto.IdExterno.ToString(CultureInfo.InvariantCulture);
        var existente = await db.ReferenciasExternas.Where(r => r.Proveedor == proveedor && r.TipoRecurso == dto.Recurso && r.IdExterno == externo).Select(r => (int?)r.ContenidoId).SingleOrDefaultAsync(ct);
        if (existente.HasValue) return existente.Value;
        using var json = await ConsultarAsync(dto.Recurso, dto.Recurso == "game" ? $"games/{externo}?" : $"{dto.Recurso}/{externo}?language=es-ES", ct);
        var item = json.RootElement;
        var titulo = Texto(item, dto.Recurso == "movie" ? "title" : "name");
        if (string.IsNullOrWhiteSpace(titulo)) throw new ProveedorException("El proveedor devolvió una ficha incompleta.");
        var contenido = new Contenido
        {
            Titulo = Limitar(titulo, 500)!, TipoContenido = dto.Recurso == "movie" ? TipoContenido.Pelicula : dto.Recurso == "tv" ? TipoContenido.Serie : TipoContenido.Videojuego,
            EsAnime = EsAnime(item, dto.Recurso), Descripcion = Limitar(Texto(item, dto.Recurso == "game" ? "description_raw" : "overview"), 10000),
            ImagenUrl = Imagen(item, dto.Recurso), FechaLanzamiento = Fecha(item, dto.Recurso),
            Referencias = [new() { Proveedor = proveedor, TipoRecurso = dto.Recurso, IdExterno = externo }]
        };
        if (item.TryGetProperty("genres", out var generos) && generos.ValueKind == JsonValueKind.Array)
        foreach (var genero in generos.EnumerateArray().Take(30))
        {
            if (!genero.TryGetProperty("id", out var id) || !id.TryGetInt32(out var numero) || numero <= 0) continue;
            var nombre = Texto(genero, "name");
            if (string.IsNullOrWhiteSpace(nombre)) continue;
            var codigo = $"{proveedor}_{numero}";
            if (contenido.Generos.Any(g => g.Genero?.Codigo == codigo)) continue;
            var entidad = await db.Generos.SingleOrDefaultAsync(g => g.Codigo == codigo, ct) ?? new Genero { Codigo = codigo, Nombre = Limitar(nombre, 100)! };
            contenido.Generos.Add(new ContenidoGenero { Genero = entidad });
        }
        db.Contenidos.Add(contenido);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var ganador = await db.ReferenciasExternas.Where(r => r.Proveedor == proveedor && r.TipoRecurso == dto.Recurso && r.IdExterno == externo).Select(r => (int?)r.ContenidoId).SingleOrDefaultAsync(ct);
            if (ganador.HasValue) return ganador.Value;
            throw new ProveedorException("Otra importación modificó el catálogo. Intenta nuevamente.", 409);
        }
        return contenido.ContenidoId;
    }

    private async Task<JsonDocument> ConsultarAsync(string recurso, string ruta, CancellationToken ct)
    {
        var juego = recurso == "game";
        if (juego ? !RawgDisponible : !TmdbDisponible) throw new ProveedorException("Este proveedor aún no está configurado. Puedes seguir usando el catálogo local.");
        using var solicitud = new HttpRequestMessage(HttpMethod.Get, juego ? ruta + "&key=" + Uri.EscapeDataString(config["Proveedores:RawgKey"]!) : ruta);
        if (!juego) solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["Proveedores:TmdbToken"]);
        try
        {
            var cliente = clientes.CreateClient(juego ? "RAWG" : "TMDB");
            using var respuesta = await cliente.SendAsync(solicitud, ct);
            if (respuesta.StatusCode == HttpStatusCode.NotFound) throw new ProveedorException("La ficha ya no está disponible en el proveedor.", 404);
            if (respuesta.StatusCode == HttpStatusCode.TooManyRequests) throw new ProveedorException("El proveedor alcanzó su límite temporal. Intenta más tarde.");
            if (!respuesta.IsSuccessStatusCode) throw new ProveedorException("No se pudo consultar el proveedor. El catálogo local sigue disponible.");
            var bytes = await respuesta.Content.ReadAsByteArrayAsync(ct);
            var documento = JsonDocument.Parse(bytes);
            if (documento.RootElement.ValueKind != JsonValueKind.Object)
            {
                documento.Dispose();
                throw new ProveedorException("El proveedor devolvió una ficha inesperada.");
            }
            return documento;
        }
        catch (HttpRequestException) { throw new ProveedorException("No se pudo conectar con el proveedor. Intenta más tarde."); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new ProveedorException("El proveedor tardó demasiado en responder."); }
        catch (JsonException) { throw new ProveedorException("El proveedor devolvió una respuesta inesperada."); }
    }

    private static void ValidarRecurso(string recurso)
    {
        if (recurso is not ("movie" or "tv" or "game")) throw new ProveedorException("Tipo de recurso inválido.", 400);
    }
    private static string? Texto(JsonElement elemento, string nombre) => elemento.ValueKind == JsonValueKind.Object && elemento.TryGetProperty(nombre, out var valor) && valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;
    private static string? Limitar(string? valor, int maximo) => valor is null ? null : valor[..Math.Min(valor.Length, maximo)];
    private static DateOnly? Fecha(JsonElement item, string recurso) => DateOnly.TryParseExact(Texto(item, recurso == "movie" ? "release_date" : recurso == "tv" ? "first_air_date" : "released"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null;
    private static string? Imagen(JsonElement item, string recurso)
    {
        var valor = Texto(item, recurso == "game" ? "background_image" : "poster_path");
        if (recurso != "game") return valor is not null && valor.StartsWith('/') && !valor.Contains("..") ? "https://image.tmdb.org/t/p/w500" + valor : null;
        return Uri.TryCreate(valor, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.Host == "media.rawg.io" ? Limitar(valor, 2048) : null;
    }
    private static bool? EsAnime(JsonElement item, string recurso)
    {
        if (recurso == "game") return false;
        var animacion = item.TryGetProperty("genre_ids", out var ids) && ids.ValueKind == JsonValueKind.Array && ids.EnumerateArray().Any(id => id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var n) && n == 16);
        if (item.TryGetProperty("genres", out var generos) && generos.ValueKind == JsonValueKind.Array)
            animacion |= generos.EnumerateArray().Any(g => g.ValueKind == JsonValueKind.Object && g.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var n) && n == 16);
        return animacion && Texto(item, "original_language") == "ja" ? true : null;
    }
}
