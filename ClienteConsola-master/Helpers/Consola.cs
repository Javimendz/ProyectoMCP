using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ClienteConsola.Helpers;

// Lectura y escritura reutilizables por todas las pantallas
public static class Consola
{
    public static void Cabecera(string subtitulo)
    {
        Console.Clear();
        Console.WriteLine("╔══════════════════════════════════════════╗");
        Console.WriteLine("║        NETFLIX · CLIENTE DE CONSOLA      ║");
        Console.WriteLine("╚══════════════════════════════════════════╝");
        Console.WriteLine(subtitulo);
        Console.WriteLine();
    }

    public static string? LeerOpcional(string etiqueta)
    {
        Console.Write($"{etiqueta}: ");
        string? s = Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(s) ? null : s;
    }

    public static string LeerObligatorio(string etiqueta)
    {
        while (true)
        {
            string? s = LeerOpcional(etiqueta);
            if (s is not null) return s;
            Aviso("Este campo es obligatorio.");
        }
    }

    public static int LeerEntero(string etiqueta, int? porDefecto = null)
    {
        while (true)
        {
            Console.Write(porDefecto is null ? $"{etiqueta}: " : $"{etiqueta} [{porDefecto}]: ");
            string? s = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(s) && porDefecto is not null) return porDefecto.Value;
            if (int.TryParse(s, out int n)) return n;
            Aviso("Introduce un número entero.");
        }
    }

    // Muestra el valor actual y lo conserva si se pulsa Enter
    public static string? Editar(string etiqueta, string? actual)
    {
        Console.Write($"{etiqueta} [{Cortar(actual ?? "-", 60)}]: ");
        string? s = Console.ReadLine();
        return string.IsNullOrWhiteSpace(s) ? actual : s.Trim();
    }

    public static List<string> Lista(string? texto) =>
        string.IsNullOrWhiteSpace(texto)
            ? new List<string>()
            : texto.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();

    public static string LeerPassword()
    {
        var sb = new StringBuilder();
        ConsoleKeyInfo k;
        while ((k = Console.ReadKey(intercept: true)).Key != ConsoleKey.Enter)
        {
            if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) sb.Length--; }
            else if (!char.IsControl(k.KeyChar)) sb.Append(k.KeyChar);
        }
        Console.WriteLine();
        return sb.ToString();
    }

    public static bool Confirmar(string pregunta)
    {
        Console.Write($"{pregunta} (s/n): ");
        return (Console.ReadLine() ?? "").Trim().ToLowerInvariant() is "s" or "si" or "sí";
    }

    public static string Cortar(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
    public static void Aviso(string m) => Console.WriteLine($"⚠ {m}");
    public static void Error(string m) => Console.WriteLine($"✖ {m}");

    public static void Pausa()
    {
        Console.WriteLine();
        Console.Write("Pulsa Enter para continuar…");
        Console.ReadLine();
    }
}