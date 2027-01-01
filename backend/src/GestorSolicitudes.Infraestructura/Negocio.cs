using System.Globalization;
using System.Text.RegularExpressions;
using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Infraestructura;

// Sustituyen al programa de ventas y almacén que tendría una empresa real. Para usar el suyo se cambian las dos fuentes.

public sealed class Producto
{
    public required string Codigo { get; init; }
    public required string Nombre { get; init; }
    public decimal Precio { get; init; }
    public int Existencias { get; init; }

    /// <summary>Cuándo se esperan más, si se sabe.</summary>
    public DateOnly? Reposicion { get; set; }
}

public enum EstadoPedido { EnPreparacion, EnCamino, Entregado }

public sealed class Pedido
{
    public required string Numero { get; init; }

    /// <summary>El estado solo se comunica a esta dirección.</summary>
    public required string Correo { get; init; }
    public EstadoPedido Estado { get; init; }
    public DateOnly LlegadaPrevista { get; set; }
}

public sealed partial class FuentePedidos(GestorContexto contexto, TimeProvider reloj, TimeZoneInfo zona) : IFuenteDeRespuestas
{
    public static readonly Opcion Opcion = new("pedido", "pregunta dónde está o cuándo llega un pedido que ya hizo", "el estado y la fecha de llegada");

    public Task<IReadOnlyList<Opcion>> OpcionesAsync(CancellationToken cancelacion) => Task.FromResult<IReadOnlyList<Opcion>>([Opcion]);

    /// <summary>Solo contesta si el pedido es de quien escribe y va a tiempo. Un retraso lo explica una persona.</summary>
    public async Task<string?> ResponderAsync(string codigo, Solicitud solicitud, CancellationToken cancelacion)
    {
        var numeros = Numeros().Matches(solicitud.Mensaje).Select(n => n.Value).Distinct().Take(10).ToList();
        var correo = solicitud.Correo;
        var hoy = Textos.Hoy(reloj, zona);
        var pedidos = await contexto.Set<Pedido>().AsNoTracking()
            .Where(p => numeros.Contains(p.Numero) && p.Correo == correo).Take(2).ToListAsync(cancelacion);

        if (numeros.Count != 1 || pedidos is not [var pedido] || pedido.Estado == EstadoPedido.Entregado || pedido.LlegadaPrevista < hoy)
            return null;
        var estado = pedido.Estado == EstadoPedido.EnCamino ? "está en camino" : "se está preparando";
        return $"Tu pedido {pedido.Numero} {estado}. La llegada prevista es el {Textos.Fecha(pedido.LlegadaPrevista)}.";
    }

    [GeneratedRegex(@"(?<!\d)\d{4,12}(?!\d)")]
    private static partial Regex Numeros();
}

public sealed class FuenteProductos(GestorContexto contexto, TimeProvider reloj, TimeZoneInfo zona) : IFuenteDeRespuestas
{
    /// <summary>Todos van en las instrucciones del modelo. Con un catálogo mayor habría que buscar antes los parecidos.</summary>
    public const int Maximo = 100;
    private const string Prefijo = "stock-";

    public static Opcion Opcion(string codigo, string nombre) =>
        new(Prefijo + codigo, $"pregunta si hay {nombre}, si tenemos una cantidad o cuánto cuesta", "las unidades disponibles y el precio");

    public async Task<IReadOnlyList<Opcion>> OpcionesAsync(CancellationToken cancelacion) =>
        await contexto.Set<Producto>().AsNoTracking().OrderBy(p => p.Codigo).Take(Maximo)
            .Select(p => Opcion(p.Codigo, p.Nombre)).ToListAsync(cancelacion);

    public async Task<string?> ResponderAsync(string codigo, Solicitud solicitud, CancellationToken cancelacion)
    {
        var producto = await contexto.Set<Producto>().AsNoTracking()
            .FirstOrDefaultAsync(p => Prefijo + p.Codigo == codigo, cancelacion);
        return producto switch
        {
            { Existencias: > 0 } p => $"{Textos.Mayuscula(p.Nombre)}: tenemos {p.Existencias.ToString("N0", Textos.Cultura)} unidades disponibles. Cada una cuesta {p.Precio.ToString("N2", Textos.Cultura)} €, sin IVA.",
            { Reposicion: { } llegada } p when llegada >= Textos.Hoy(reloj, zona) => $"{Textos.Mayuscula(p.Nombre)}: ahora mismo no nos quedan. Esperamos recibir más el {Textos.Fecha(llegada)}.",
            _ => null
        };
    }
}

internal static class Textos
{
    public static DateOnly Hoy(TimeProvider reloj, TimeZoneInfo zona) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zona).DateTime);
    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");
    public static string Mayuscula(string texto) => char.ToUpper(texto[0], Cultura) + texto[1..];
    public static string Fecha(DateOnly fecha) => fecha.ToString("dddd d 'de' MMMM", Cultura);
}

public sealed record ProductoDeEjemplo(string Codigo, string Nombre, decimal Precio, int Existencias, int? DiasParaReponer = null);

public sealed record PedidoDeEjemplo(string Numero, string Correo, EstadoPedido Estado, int DiasParaLlegar);

/// <summary>Datos ficticios para probar. Solo se cargan en desarrollo.</summary>
public sealed record DatosDeEjemplo(IReadOnlyList<ProductoDeEjemplo> Productos, IReadOnlyList<PedidoDeEjemplo> Pedidos)
{
    public Task<bool> EstanCargadosAsync(GestorContexto contexto, CancellationToken cancelacion = default) =>
        contexto.Set<Producto>().AnyAsync(cancelacion);

    /// <summary>Añade lo que falte. Las fechas se renuevan para que los ejemplos no caduquen.</summary>
    public async Task CargarAsync(GestorContexto contexto, TimeProvider reloj, TimeZoneInfo zona, CancellationToken cancelacion = default)
    {
        var hoy = Textos.Hoy(reloj, zona);
        foreach (var ejemplo in Productos)
        {
            DateOnly? reposicion = ejemplo.DiasParaReponer is { } dias ? hoy.AddDays(dias) : null;
            if (await contexto.Set<Producto>().FindAsync([ejemplo.Codigo], cancelacion) is { } producto)
                producto.Reposicion = reposicion;
            else
                contexto.Add(new Producto
                {
                    Codigo = ejemplo.Codigo, Nombre = ejemplo.Nombre, Precio = ejemplo.Precio, Existencias = ejemplo.Existencias, Reposicion = reposicion
                });
        }
        foreach (var ejemplo in Pedidos)
        {
            var llegada = hoy.AddDays(ejemplo.DiasParaLlegar);
            if (await contexto.Set<Pedido>().FindAsync([ejemplo.Numero], cancelacion) is { } pedido)
                pedido.LlegadaPrevista = llegada;
            else
                contexto.Add(new Pedido { Numero = ejemplo.Numero, Correo = ejemplo.Correo, Estado = ejemplo.Estado, LlegadaPrevista = llegada });
        }
        await contexto.SaveChangesAsync(cancelacion);
    }
}
