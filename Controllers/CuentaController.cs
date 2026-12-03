using BibliotecaMultimedia.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BibliotecaMultimedia.Api.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
[AutoValidateAntiforgeryToken]
[Route("cuenta")]
[EnableRateLimiting("Acceso")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CuentaController(UserManager<Usuario> usuarios, SignInManager<Usuario> sesiones) : Controller
{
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
    public IActionResult Registro() => View(new AccesoModel());

    [HttpPost("registro")]
    public async Task<IActionResult> Registro(AccesoModel model)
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

