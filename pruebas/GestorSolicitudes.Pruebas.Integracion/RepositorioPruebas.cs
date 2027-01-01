using GestorSolicitudes.Infraestructura;
using GestorSolicitudes.Nucleo;
using Microsoft.EntityFrameworkCore;

namespace GestorSolicitudes.Pruebas.Integracion;

public class RepositorioPruebas(BaseDePruebas bd) : IClassFixture<BaseDePruebas>
{
    private static readonly DateTimeOffset Fecha = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);
    private static readonly Catalogo Catalogo = new([new("retraso", "logistica"), new("factura", "administracion")], ["alta", "baja"]);

    private readonly RelojFijo _reloj = new(Fecha);

    private async Task<ResultadoRecepcion> Recibir(string canal, string id, string contacto = "ana@ejemplo.test", string? mensaje = null)
    {
        await using var contexto = bd.Abrir();
        return await new ServicioRecepcion(new RepositorioSolicitudes(contexto), _reloj)
            .RecibirAsync(canal, id, contacto, mensaje ?? $"Mensaje {canal} {id}");
    }

    [Fact]
    public async Task Las_migraciones_estan_al_dia()
    {
        await using var contexto = bd.Abrir();
        Assert.False(contexto.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Conserva_la_solicitud_y_todo_su_historial()
    {
        var id = (await Recibir("historial", "1", mensaje: "¿Dónde está mi pedido? 日本")).Solicitud!.Id;
        var intento = new IntentoClasificacion("modelo", "v1", Fecha, TimeSpan.FromMilliseconds(1500), ResultadoIntento.Valido);

        await using (var contexto = bd.Abrir())
        {
            var repositorio = new RepositorioSolicitudes(contexto);
            var solicitud = (await repositorio.BuscarAsync(id))!;
            solicitud.RegistrarIntento(intento);
            solicitud.AplicarDecision(new Decision("retraso", "baja", MotivoRevision.MensajeAmbiguo));
            await repositorio.GuardarAsync();
            solicitud.Corregir("retraso", "alta", "Marta", Catalogo, Fecha);
            solicitud.Corregir("factura", "alta", "Luis", Catalogo, Fecha.AddHours(1));
            solicitud.Asignar(Catalogo);
            await repositorio.GuardarAsync();
        }

        await using var otro = bd.Abrir();
        var leida = (await new RepositorioSolicitudes(otro).BuscarAsync(id))!;
        Assert.Equal(("¿Dónde está mi pedido? 日本", Fecha), (leida.Mensaje, leida.RecibidaEn));
        Assert.Equal((EstadoSolicitud.Asignada, "administracion"), (leida.Estado, leida.Responsable));
        Assert.Equal(intento, Assert.Single(leida.Intentos));
        Assert.Equal(["Marta", "Luis"], leida.Cambios.Select(c => c.Persona));
        Assert.Equal("baja", leida.Cambios[0].UrgenciaAnterior);
    }

    [Fact]
    public async Task El_mismo_envio_se_guarda_una_sola_vez()
    {
        var primero = await Recibir("repetido", "1");
        var segundo = await Recibir("repetido", "1");
        Assert.False(primero.YaExistia);
        Assert.True(segundo.YaExistia);
        Assert.Equal(primero.Solicitud!.Id, segundo.Solicitud!.Id);
    }

    [Fact]
    public async Task El_mismo_envio_a_la_vez_se_guarda_una_sola_vez()
    {
        var resultados = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Recibir("simultaneo", "1")));
        Assert.Single(resultados, r => !r.YaExistia);
        Assert.Single(resultados.Select(r => r.Solicitud!.Id).Distinct());

        await using var contexto = bd.Abrir();
        Assert.Equal(1, await contexto.Solicitudes.CountAsync(s => s.Canal == "simultaneo"));
    }

    [Fact]
    public async Task Los_identificadores_distinguen_mayusculas()
    {
        await Recibir("mayusculas", "a1");
        Assert.False((await Recibir("mayusculas", "A1")).YaExistia);
    }

    [Fact]
    public async Task Marca_el_mismo_texto_solo_dentro_de_24_horas()
    {
        var original = await Recibir("texto", "1", mensaje: "¿Cuándo sale?");
        _reloj.Ahora = Fecha.AddHours(24);
        var repetida = await Recibir("texto", "2", mensaje: "¿cuando  sale?");
        var deOtro = await Recibir("texto", "3", "luis@ejemplo.test", "¿Cuándo sale?");
        _reloj.Ahora = Fecha.AddHours(49);
        var tardia = await Recibir("texto", "4", mensaje: "¿Cuándo sale?");

        Assert.Equal(original.Solicitud!.Id, repetida.Solicitud!.PosibleDuplicadoDe);
        Assert.Null(deOtro.Solicitud!.PosibleDuplicadoDe);
        Assert.Null(tardia.Solicitud!.PosibleDuplicadoDe);
    }

    [Fact]
    public async Task Una_solicitud_no_valida_no_se_guarda()
    {
        var resultado = await Recibir("invalida", "1", contacto: " ");
        Assert.Equal(["Falta el contacto."], resultado.Errores);
        await using var contexto = bd.Abrir();
        Assert.False(await contexto.Solicitudes.AnyAsync(s => s.Canal == "invalida"));
    }

    [Fact]
    public async Task Dos_personas_no_pueden_pisarse_los_cambios()
    {
        var id = (await Recibir("conflicto", "1")).Solicitud!.Id;
        await using var contextoA = bd.Abrir();
        await using var contextoB = bd.Abrir();
        var (a, b) = (new RepositorioSolicitudes(contextoA), new RepositorioSolicitudes(contextoB));
        var vistaA = (await a.BuscarAsync(id))!;
        var vistaB = (await b.BuscarAsync(id))!;

        vistaA.Corregir("retraso", "alta", "Marta", Catalogo, Fecha);
        await a.GuardarAsync();
        vistaB.Corregir("factura", "baja", "Luis", Catalogo, Fecha);
        await Assert.ThrowsAsync<ConflictoDeEdicionException>(() => b.GuardarAsync());
    }
}
