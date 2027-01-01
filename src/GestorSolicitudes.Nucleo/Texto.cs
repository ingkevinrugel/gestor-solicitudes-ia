using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GestorSolicitudes.Nucleo;

internal static partial class Texto
{
    /// <summary>Minúsculas, sin tildes y con espacios simples, para comparar textos.</summary>
    public static string Normalizar(string texto)
    {
        var resultado = new StringBuilder(texto.Length);
        foreach (var caracter in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                resultado.Append(char.ToLowerInvariant(caracter));
        }
        return Espacios().Replace(resultado.ToString(), " ").Trim();
    }

    /// <summary>Busca palabras completas: «humo» no coincide con «humor».</summary>
    public static bool ContieneExpresion(string texto, string expresion) =>
        Regex.IsMatch(Normalizar(texto), $@"(?<!\w){Regex.Escape(Normalizar(expresion))}(?!\w)");

    public static string Huella(string contacto, string mensaje) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Normalizar(contacto)}\n{Normalizar(mensaje)}")));

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();
}
