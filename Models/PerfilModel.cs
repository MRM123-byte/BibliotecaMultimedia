using BibliotecaMultimedia.Api.DTOs;

namespace BibliotecaMultimedia.Api.Models;

public class PerfilModel
{
    public PerfilSalidaDto Perfil { get; set; } = null!;
    public PerfilActualizarDto Edicion { get; set; } = new();
}

public static class Avatares
{
    public static readonly IReadOnlyDictionary<string, (string Icono, string Nombre)> Opciones = new Dictionary<string, (string, string)>
    {
        ["estrella"] = ("★", "Estrella"), ["cine"] = ("🎬", "Cine"), ["luna"] = ("☾", "Luna"),
        ["juego"] = ("🎮", "Videojuegos"), ["libro"] = ("📚", "Lectura"), ["mascara"] = ("🎭", "Teatro")
    };
    public static string Icono(string codigo) => Opciones.TryGetValue(codigo, out var avatar) ? avatar.Icono : "★";
}
