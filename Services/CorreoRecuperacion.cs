using System.Net;
using System.Net.Mail;

namespace BibliotecaMultimedia.Api.Services;

public interface ICorreoRecuperacion
{
    bool Disponible { get; }
    Task EnviarAsync(string destinatario, string enlace, CancellationToken ct);
}

public class CorreoRecuperacion(IConfiguration config) : ICorreoRecuperacion
{
    public bool Disponible => new[] { "Host", "Remitente", "Usuario", "Password" }
        .All(campo => !string.IsNullOrWhiteSpace(config[$"Correo:{campo}"]));

    public async Task EnviarAsync(string destinatario, string enlace, CancellationToken ct)
    {
        using var mensaje = new MailMessage(config["Correo:Remitente"]!, destinatario)
        {
            Subject = "Recuperar acceso a Biblioteca Multimedia",
            Body = $"Recibimos una solicitud para cambiar tu contraseña. Abre este enlace antes de 30 minutos:\n\n{enlace}\n\nSi no lo solicitaste, ignora este correo. Tu contraseña no ha cambiado.",
            IsBodyHtml = false
        };
        using var cliente = new SmtpClient(config["Correo:Host"], config.GetValue("Correo:Puerto", 587))
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(config["Correo:Usuario"], config["Correo:Password"])
        };
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromSeconds(15));
        await cliente.SendMailAsync(mensaje, limite.Token);
    }
}
