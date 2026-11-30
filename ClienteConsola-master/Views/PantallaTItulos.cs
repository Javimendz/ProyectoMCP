using ClienteConsola.Helpers;
using ClienteConsola.Models;
using ClienteConsola.Services;
using System;
using System.Threading.Tasks;

namespace ClienteConsola.Views;

// CRUD de títulos
public class PantallaTitulos
{
    private readonly TituloService _titulos;
    public PantallaTitulos(TituloService titulos) => _titulos = titulos;

    // ---------- Listar con paginación y búsqueda ----------
    public async Task ListarAsync()
    {
        int pagina = 1;
        const int tamano = 10;
        string? buscar = null;

        while (true)
        {
            var p = await _titulos.ListarAsync(pagina, tamano, buscar);
            int paginas = Math.Max(1, (int)Math.Ceiling(p.Total / (double)tamano));

            Console.Clear();
            Console.WriteLine($"TÍTULOS · {p.Total} registros · Página {pagina} de {paginas}"
                              + (buscar is null ? "" : $" · Filtro: \"{buscar}\""));
            Console.WriteLine(new string('─', 80));
            Console.WriteLine($"{"Id",5}  {"Nombre",-40} {"Tipo",-8} {"Año",5}  {"Clasif.",-8}");
            foreach (var t in p.Items)
                Console.WriteLine($"{t.Id,5}  {Consola.Cortar(t.Nombre, 40),-40} {Consola.Cortar(t.Tipo, 8),-8} {t.AnioEstreno,5}  {t.Clasificacion ?? "-",-8}");

            Console.WriteLine();
            Console.Write("[S]iguiente  [A]nterior  [B]uscar  [L]impiar filtro  [Q] volver: ");
            switch ((Console.ReadLine() ?? "").Trim().ToUpperInvariant())
            {
                case "S": if (pagina < paginas) pagina++; break;
                case "A": if (pagina > 1) pagina--; break;
                case "B": buscar = Consola.LeerOpcional("Texto a buscar"); pagina = 1; break;
                case "L": buscar = null; pagina = 1; break;
                case "Q": return;
            }
        }
    }

    // ---------- Ver ----------
    public async Task VerAsync()
    {
        int id = Consola.LeerEntero("Id del título");
        var t = await _titulos.ObtenerAsync(id);
        if (t is null) { Consola.Aviso($"No existe ningún título con Id {id}."); return; }
        Detalle(t);
    }

    // ---------- Crear ----------
    public async Task CrearAsync()
    {
        Console.WriteLine("— Nuevo título (los campos con * son obligatorios) —");
        var dto = new TituloDTO
        {
            Tipo = ElegirTipo(),
            Nombre = Consola.LeerObligatorio("Nombre *"),
            AnioEstreno = Consola.LeerEntero("Año de estreno", DateTime.Now.Year),
            Clasificacion = Consola.LeerOpcional("Clasificación (ej. TV-MA)"),
            Duracion = Consola.LeerOpcional("Duración (ej. 90 min o 2 Seasons)"),
            Descripcion = Consola.LeerOpcional("Descripción") ?? "",
            FechaAlta = DateTime.Today,
            Generos = Consola.Lista(Consola.LeerOpcional("Géneros (separados por comas)")),
            Paises = Consola.Lista(Consola.LeerOpcional("Países (separados por comas)")),
            Directores = Consola.Lista(Consola.LeerOpcional("Directores (separados por comas)")),
            Reparto = Consola.Lista(Consola.LeerOpcional("Reparto (separado por comas)"))
        };

        var creado = await _titulos.CrearAsync(dto);
        Console.WriteLine($"Título creado con Id {creado.Id}.");
    }

    // ---------- Actualizar ----------
    public async Task ActualizarAsync()
    {
        int id = Consola.LeerEntero("Id del título a modificar");
        var t = await _titulos.ObtenerAsync(id);
        if (t is null) { Consola.Aviso($"No existe ningún título con Id {id}."); return; }

        Console.WriteLine("Pulsa Enter para mantener el valor actual.");
        t.Tipo = Consola.Editar("Tipo", t.Tipo) ?? t.Tipo;
        t.Nombre = Consola.Editar("Nombre", t.Nombre) ?? t.Nombre;
        t.AnioEstreno = Consola.LeerEntero("Año de estreno", t.AnioEstreno);
        t.Clasificacion = Consola.Editar("Clasificación", t.Clasificacion);
        t.Duracion = Consola.Editar("Duración", t.Duracion);
        t.Descripcion = Consola.Editar("Descripción", t.Descripcion) ?? "";
        t.Generos = Consola.Lista(Consola.Editar("Géneros", string.Join(", ", t.Generos)));
        t.Paises = Consola.Lista(Consola.Editar("Países", string.Join(", ", t.Paises)));
        t.Directores = Consola.Lista(Consola.Editar("Directores", string.Join(", ", t.Directores)));
        t.Reparto = Consola.Lista(Consola.Editar("Reparto", string.Join(", ", t.Reparto)));

        Console.WriteLine(await _titulos.ActualizarAsync(t) ? "Título actualizado." : "El título ya no existe.");
    }

    // ---------- Eliminar ----------
    public async Task EliminarAsync()
    {
        int id = Consola.LeerEntero("Id del título a eliminar");
        var t = await _titulos.ObtenerAsync(id);
        if (t is null) { Consola.Aviso($"No existe ningún título con Id {id}."); return; }

        if (!Consola.Confirmar($"¿Eliminar \"{t.Nombre}\"?")) { Console.WriteLine("Operación cancelada."); return; }
        Console.WriteLine(await _titulos.EliminarAsync(id) ? "Título eliminado." : "El título ya no existe.");
    }

    // ---------- Auxiliares ----------
    private static void Detalle(TituloDTO t)
    {
        Console.WriteLine(new string('─', 60));
        Console.WriteLine($"Id:             {t.Id}  ({t.CodigoOriginal})");
        Console.WriteLine($"Nombre:         {t.Nombre}");
        Console.WriteLine($"Tipo:           {t.Tipo}");
        Console.WriteLine($"Año:            {t.AnioEstreno}");
        Console.WriteLine($"Clasificación:  {t.Clasificacion ?? "-"}");
        Console.WriteLine($"Duración:       {t.Duracion ?? "-"}");
        Console.WriteLine($"Alta:           {t.FechaAlta:dd/MM/yyyy}");
        Console.WriteLine($"Géneros:        {string.Join(", ", t.Generos)}");
        Console.WriteLine($"Países:         {string.Join(", ", t.Paises)}");
        Console.WriteLine($"Directores:     {string.Join(", ", t.Directores)}");
        Console.WriteLine($"Reparto:        {Consola.Cortar(string.Join(", ", t.Reparto), 200)}");
        Console.WriteLine($"Descripción:    {t.Descripcion}");
        Console.WriteLine(new string('─', 60));
    }

    private static string ElegirTipo()
    {
        while (true)
        {
            Console.Write("Tipo * (1 = Movie, 2 = TV Show): ");
            switch ((Console.ReadLine() ?? "").Trim())
            {
                case "1": return "Movie";
                case "2": return "TV Show";
                default: Consola.Aviso("Elige 1 o 2."); break;
            }
        }
    }
}