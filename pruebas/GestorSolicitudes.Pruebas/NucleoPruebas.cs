using GestorSolicitudes.Nucleo;

namespace GestorSolicitudes.Pruebas;

public class NucleoPruebas
{
    [Fact]
    public void El_nucleo_solo_depende_de_NET() =>
        Assert.All(typeof(Solicitud).Assembly.GetReferencedAssemblies(), a => Assert.StartsWith("System.", a.Name));

    [Fact]
    public void El_catalogo_rechaza_configuraciones_incorrectas()
    {
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([], ["alta"]));
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([new("a", "x"), new("A", "y")], ["alta"]));
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([new("a", " ")], ["alta"]));
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([new(new string('a', 101), "x")], ["alta"]));
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([new("a", new string('x', 201))], ["alta"]));
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([new("a", "x")], ["alta"], [" "]));
        Assert.Throws<DatoNoValidoException>(() => new Catalogo([new("a", "x")], ["alta"], guia: new string('x', 4_001)));
    }
}
