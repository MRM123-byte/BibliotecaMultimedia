using Microsoft.AspNetCore.Identity;

namespace BibliotecaMultimedia.Api.Models;

public class Usuario : IdentityUser
{
    public string? Nickname { get; set; }
    public string? NicknameNormalizado { get; set; }
    public string Avatar { get; set; } = "estrella";
    public DateTime FechaRegistroUtc { get; set; } = DateTime.UtcNow;
    public ICollection<EntradaBiblioteca> Biblioteca { get; set; } = [];
}
