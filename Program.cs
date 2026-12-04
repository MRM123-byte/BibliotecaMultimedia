using Microsoft.OpenApi;
using BibliotecaMultimedia.Api.Data;
using BibliotecaMultimedia.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Text.Json.Serialization;
using BibliotecaMultimedia.Api.Infrastructure;
using System.Threading.RateLimiting;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 65536);
builder.Services.AddScoped<BibliotecaService>();
builder.Services.AddScoped<PerfilService>();
builder.Services.AddScoped<ProveedorService>();
builder.Services.AddScoped<ICorreoRecuperacion, CorreoRecuperacion>();
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(30));
builder.Services.AddMemoryCache();
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
{
    options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
    options.RefreshTokenExpiration = TimeSpan.FromDays(1);
});
foreach (var (nombre, url) in new[] { ("TMDB", "https://api.themoviedb.org/3/"), ("RAWG", "https://api.rawg.io/api/") })
    builder.Services.AddHttpClient(nombre, client =>
    {
        client.BaseAddress = new Uri(url);
        client.Timeout = TimeSpan.FromSeconds(8);
        client.MaxResponseContentBufferSize = 2 * 1024 * 1024;
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails
        { Status = 429, Title = "Demasiadas solicitudes. Espera un minuto y vuelve a intentarlo." }, ct);
    };
    options.AddPolicy("Proveedores", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.AddPolicy("Acceso", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ =>
            new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddDbContext<BibliotecaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Biblioteca")));
builder.Services.AddIdentityApiEndpoints<Usuario>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<BibliotecaDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/cuenta/ingresar";
    options.AccessDeniedPath = "/cuenta/denegado";
    options.Cookie.Name = "Biblioteca.Sesion";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = false;
});
builder.Services.AddAuthorization(options => { options.AddPolicy("UsuarioWeb", policy => policy.AddAuthenticationSchemes(IdentityConstants.ApplicationScheme).RequireAuthenticatedUser()); options.AddPolicy("UsuarioApi", policy =>
    policy.AddAuthenticationSchemes(IdentityConstants.BearerScheme).RequireAuthenticatedUser()); });
builder.Services.AddControllersWithViews().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Biblioteca Multimedia API",
        Version = "v1",
        Description = "Mauricio Rivero Mendez. Inicia sesión en /api/auth/login (useCookies=false), copia accessToken y pégalo en Authorize. Catálogo: lectura pública y edición para Catalogador. Biblioteca: privada. TMDB/RAWG requieren configuración local."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "Token opaco de ASP.NET Core Identity (no es un JWT). Pega solamente accessToken."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();
if (args.Contains("--seed"))
{
    if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("La carga de prueba solo se permite en Development.");
    await DatosPrueba.CargarAsync(app.Services, app.Configuration);
    Console.WriteLine("Datos de prueba cargados. Las cuentas y obras existentes no fueron reemplazadas.");
    return;
}
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else { app.UseHsts(); app.UseHttpsRedirection(); }
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    if (context.Request.Path.StartsWithSegments("/cuenta/restablecer")) context.Response.Headers["Referrer-Policy"] = "no-referrer";
    if (!context.Request.Path.StartsWithSegments("/swagger"))
        context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' https:; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'";
    if (context.Request.Path.StartsWithSegments("/api/auth") &&
        new[] { "useCookies", "useSessionCookies" }.Any(key => context.Request.Query[key].Any(value => bool.TryParse(value, out var enabled) && enabled)))
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new { title = "La API utiliza tokens. Inicia sesión web desde /cuenta/ingresar." });
        return;
    }
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
var identidad = app.MapGroup("/api/auth").WithTags("Autenticacion").RequireRateLimiting("Acceso");
identidad.AddEndpointFilter<IdentityInputFilter>();
identidad.AddEndpointFilter(async (context, next) =>
{
    if (context.HttpContext.Request.Path.StartsWithSegments("/api/auth/manage") &&
        !(await context.HttpContext.AuthenticateAsync(IdentityConstants.BearerScheme)).Succeeded)
        return Results.Unauthorized();
    return await next(context);
});
identidad.MapIdentityApi<Usuario>();
app.MapControllers();
app.MapControllerRoute("web", "{controller=Inicio}/{action=Index}/{id?}");
app.Run();
