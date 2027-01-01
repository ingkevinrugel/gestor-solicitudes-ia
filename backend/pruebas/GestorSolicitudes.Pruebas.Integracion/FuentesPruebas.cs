using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Pruebas.Integracion;

public class FuentesPruebas(BaseDePruebas bd) : IClassFixture<BaseDePruebas>
{
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");

    // En Madrid ya es martes 3 de noviembre de 2026.
    private static readonly RelojFijo Reloj = new(new(2026, 11, 2, 23, 30, 0, TimeSpan.Zero));

    private static readonly DatosDeEjemplo Ejemplos = new(
        [new("taza", "tazas", 4.5m, 1200), new("silla", "sillas", 18m, 0, 7), new("mesa", "mesas", 90m, 0)],
        [new("4471", "ana@ejemplo.test", EstadoPedido.EnCamino, 0), new("4472", "ana@ejemplo.test", EstadoPedido.EnPreparacion, 2),
            new("4473", "ana@ejemplo.test", EstadoPedido.EnCamino, -1), new("4474", "ana@ejemplo.test", EstadoPedido.Entregado, 1)]);

    private async Task<GestorContexto> AbrirConEjemplos()
    {
        var contexto = bd.Abrir();
        await Ejemplos.CargarAsync(contexto, Reloj, Madrid);
        return contexto;
    }

    private static Solicitud De(string mensaje, string contacto = "ana@ejemplo.test") =>
        Solicitud.Crear("formulario", "1", contacto, mensaje, Reloj.Ahora).Solicitud!;

    [Theory]
    [InlineData("¿Dónde está el pedido 4471?", "ANA@ejemplo.test", "Tu pedido 4471 está en camino. La llegada prevista es el martes 3 de noviembre.")]
    [InlineData("pedido nº4472, ¿cuándo llega?", "ana@ejemplo.test", "Tu pedido 4472 se está preparando. La llegada prevista es el jueves 5 de noviembre.")]
    [InlineData("¿Dónde está el pedido 4471?", "luis@ejemplo.test", null)] // Es de otra persona.
    [InlineData("¿Dónde está mi pedido?", "ana@ejemplo.test", null)]
    [InlineData("¿Dónde están el 4471 y el 4472?", "ana@ejemplo.test", null)]
    [InlineData("¿Dónde están el 4471 y el 9999?", "ana@ejemplo.test", null)]
    [InlineData("¿Dónde está el pedido 44710?", "ana@ejemplo.test", null)]
    [InlineData("¿Dónde está el pedido 4473?", "ana@ejemplo.test", null)] // Va con retraso.
    [InlineData("¿Dónde está el pedido 4474?", "ana@ejemplo.test", null)] // Consta como entregado.
    public async Task Un_pedido_solo_se_cuenta_a_su_dueño_y_si_va_a_tiempo(string mensaje, string contacto, string? esperado)
    {
        await using var contexto = await AbrirConEjemplos();
        Assert.Equal(esperado, await new FuentePedidos(contexto, Reloj, Madrid).ResponderAsync("pedido", De(mensaje, contacto), default));
    }

    [Theory]
    [InlineData("stock-taza", "Tazas: tenemos 1.200 unidades disponibles. Cada una cuesta 4,50 €, sin IVA.")]
    [InlineData("stock-silla", "Sillas: ahora mismo no nos quedan. Esperamos recibir más el martes 10 de noviembre.")]
    [InlineData("stock-mesa", null)] // No se sabe cuándo llegan: lo mira una persona.
    public async Task El_dato_de_un_producto_sale_de_la_base(string codigo, string? esperado)
    {
        await using var contexto = await AbrirConEjemplos();
        var fuente = new FuenteProductos(contexto, Reloj, Madrid);
        Assert.Contains(codigo, (await fuente.OpcionesAsync(default)).Select(o => o.Codigo));
        Assert.Equal(esperado, await fuente.ResponderAsync(codigo, De("¿Os quedan?"), default));
    }

    [Fact]
    public async Task Volver_a_cargar_los_ejemplos_solo_renueva_las_fechas()
    {
        await using (await AbrirConEjemplos()) { }
        await using var contexto = bd.Abrir();
        var despues = new RelojFijo(Reloj.Ahora.AddDays(30));
        await Ejemplos.CargarAsync(contexto, despues, Madrid);
        Assert.Equal((3, 4), (await contexto.Set<Producto>().CountAsync(), await contexto.Set<Pedido>().CountAsync()));
        Assert.NotNull(await new FuentePedidos(contexto, despues, Madrid).ResponderAsync("pedido", De("¿Y el 4471?"), default));
        await Ejemplos.CargarAsync(contexto, Reloj, Madrid);
    }
}
