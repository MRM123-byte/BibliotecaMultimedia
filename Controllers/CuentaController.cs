using BibliotecaMultimedia.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using BibliotecaMultimedia.Api.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using System.Text;
using System.Net.Mail;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
[AutoValidateAntiforgeryToken]
[Route("cuenta")]
[EnableRateLimiting("Acceso")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CuentaController(UserManager<Usuario> usuarios, SignInManager<Usuario> sesiones,
    ICorreoRecuperacion correo, IConfiguration config, IMemoryCache cache, ILogger<CuentaController> logger) : Controller
{
    [HttpGet("recuperar")]
    public IActionResult Recuperar() => View(new RecuperarModel());

    [HttpPost("recuperar")]
    public async Task<IActionResult> Recuperar(RecuperarModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(model);
        if (!correo.Disponible || !Uri.TryCreate(config["Correo:UrlPublica"], UriKind.Absolute, out var origen)
            || origen.Scheme != "https" || !string.IsNullOrEmpty(origen.UserInfo)
            || origen.AbsolutePath != "/" || !string.IsNullOrEmpty(origen.Query) || !string.IsNullOrEmpty(origen.Fragment))
        {
            Response.StatusCode = 503;
            ModelState.AddModelError("", "La recuperación por correo aún no está disponible. Inténtalo cuando se haya configurado el envío.");
            return View(model);
        }
        var email = model.Email.Trim();
        var clave = "recuperar:" + usuarios.NormalizeEmail(email);
        if (!cache.TryGetValue(clave, out _))
        {
            cache.Set(clave, true, TimeSpan.FromMinutes(2));
            var usuario = await usuarios.FindByEmailAsync(email);
            if (usuario is not null)
            {
                var token = await usuarios.GeneratePasswordResetTokenAsync(usuario);
                var codigo = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var enlace = QueryHelpers.AddQueryString(new Uri(origen, "/cuenta/restablecer").AbsoluteUri,
                    new Dictionary<string, string?> { ["email"] = email, ["codigo"] = codigo });
                try { await correo.EnviarAsync(email, enlace, ct); }
                catch (Exception ex) when (ex is SmtpException or OperationCanceledException or FormatException or InvalidOperationException or ArgumentException)
                {
                    logger.LogWarning("No se pudo enviar un correo de recuperación. Revisar la configuración SMTP.");
                }
            }
        }
        return View("RecuperacionSolicitada");
    }

    [HttpGet("restablecer")]
    public IActionResult Restablecer(string? email, string? codigo)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || string.IsNullOrWhiteSpace(codigo) || codigo.Length > 4096) return BadRequest();
        return View(new RestablecerModel { Email = email, Codigo = codigo });
    }

    [HttpPost("restablecer")]
    public async Task<IActionResult> Restablecer(RestablecerModel model)
    {
        if (!ModelState.IsValid) return View(model);
        IdentityResult resultado = IdentityResult.Failed();
        try
        {
            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Codigo));
            var usuario = await usuarios.FindByEmailAsync(model.Email.Trim());
            if (usuario is not null) resultado = await usuarios.ResetPasswordAsync(usuario, token, model.Password);
        }
        catch (FormatException) { }
        if (!resultado.Succeeded)
        {
            ModelState.AddModelError("", "No se pudo cambiar la contraseña. El enlace puede ser inválido, haber caducado o haberse usado. Solicita otro y usa una contraseña con mayúscula, minúscula, número y símbolo.");
            Response.StatusCode = 400;
            return View(model);
        }
        await sesiones.SignOutAsync();
        return View("ContrasenaRestablecida");
    }

    [HttpGet("ingresar")]
    public IActionResult Ingresar(string? returnUrl) => View(new AccesoModel { ReturnUrl = returnUrl });

    [HttpPost("ingresar")]
    public async Task<IActionResult> Ingresar(AccesoModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var resultado = await sesiones.PasswordSignInAsync(model.Email.Trim(), model.Password, false, true);
        if (resultado.Succeeded) return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : "/mi-biblioteca");
        ModelState.AddModelError("", "No se pudo iniciar sesión. Comprueba tus datos o espera unos minutos si hubo varios intentos.");
        return View(model);
    }

    [HttpGet("registro")]
    public IActionResult Registro() => View(new RegistroModel());

    [HttpPost("registro")]
    public async Task<IActionResult> Registro(RegistroModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = model.Email.Trim();
        var usuario = new Usuario { UserName = email, Email = email };
        var resultado = await usuarios.CreateAsync(usuario, model.Password);
        if (resultado.Succeeded)
        {
            await sesiones.SignInAsync(usuario, false);
            return Redirect("/mi-biblioteca");
        }
        ModelState.AddModelError("", "No se pudo crear la cuenta. Utiliza otro correo y una contraseña de al menos 8 caracteres con mayúscula, minúscula, número y símbolo.");
        return View(model);
    }

    [HttpPost("salir"), Authorize(Policy = "UsuarioWeb")]
    public async Task<IActionResult> Salir()
    {
        await sesiones.SignOutAsync();
        return Redirect("/");
    }

    [HttpGet("denegado")]
    public IActionResult Denegado() { Response.StatusCode = 403; return View(); }
}

