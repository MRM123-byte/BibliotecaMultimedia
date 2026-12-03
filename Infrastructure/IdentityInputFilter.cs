using Microsoft.AspNetCore.Identity.Data;

namespace BibliotecaMultimedia.Api.Infrastructure;

public class IdentityInputFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        foreach (var argumento in context.Arguments)
        {
            var invalido = argumento switch
            {
                RegisterRequest r => EmailInvalido(r.Email) || PasswordInvalido(r.Password),
                LoginRequest r => EmailInvalido(r.Email) || PasswordInvalido(r.Password),
                RefreshRequest r => string.IsNullOrWhiteSpace(r.RefreshToken),
                ForgotPasswordRequest r => EmailInvalido(r.Email),
                ResetPasswordRequest r => EmailInvalido(r.Email) || PasswordInvalido(r.NewPassword) || string.IsNullOrWhiteSpace(r.ResetCode),
                InfoRequest r => r.NewEmail is not null && EmailInvalido(r.NewEmail) || r.NewPassword is not null && PasswordInvalido(r.NewPassword),
                _ => false
            };
            if (invalido)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                { ["datos"] = ["Completa los campos requeridos. Correo: hasta 256 caracteres; contraseña: hasta 128 caracteres."] });
        }
        return await next(context);
    }

    private static bool EmailInvalido(string? email) => string.IsNullOrWhiteSpace(email) || email.Length > 256;
    private static bool PasswordInvalido(string? password) => string.IsNullOrEmpty(password) || password.Length > 128;
}
