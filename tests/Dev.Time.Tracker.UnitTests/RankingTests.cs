using Dev.Time.Tracker.Domain.Ranking;

namespace Dev.Time.Tracker.UnitTests;

public class RankingTests
{
    [Fact]
    public void Exemplo_oficial_2500_horas_e_fanatico()
    {
        var r = CalculadoraRanking.Calcular(2500, 100, 10, 2, "exemplo");
        var t6 = 10_000d * 36d / 169d;
        var t7 = 10_000d * 49d / 169d;

        Assert.Equal(10_000, r.Hmax);
        Assert.Equal(1_000_000, r.XpImortal);
        Assert.Equal(250_000, r.XpTotal);
        Assert.Equal(6, r.Indice);
        Assert.Equal("Fanático", r.Titulo);
        Assert.Equal("Especialista", r.ProximoTitulo);
        Assert.False(r.EImortal);
        Assert.Equal(t6 * 100, r.XpAtualDoRanking, 8);
        Assert.Equal(t7 * 100, r.XpProximoRanking!.Value, 8);
        Assert.Equal((t7 * 100) - 250_000, r.XpRestante, 8);
        Assert.Equal(t7 - 2500, r.HorasRestantes, 8);
        Assert.Equal(((250_000 - t6 * 100) / (t7 * 100 - t6 * 100)) * 100, r.ProgressoNoRanking, 8);
        Assert.Equal(25, r.ProgressoAteImortal);
    }

    [Fact]
    public void Iniciante_com_poucas_horas()
    {
        var r = CalculadoraRanking.Calcular(10, 100, 10, 2, "teste");
        Assert.Equal("Iniciante", r.Titulo);
        Assert.Equal(0, r.Indice);
        Assert.Equal("Novato", r.ProximoTitulo);
        Assert.True(r.HorasRestantes > 0);
    }

    [Fact]
    public void Intermediario_coincide_com_fanatico()
    {
        var r = CalculadoraRanking.Calcular(2500, 100, 10, 2, "teste");
        Assert.Equal("Fanático", r.Titulo);
    }

    [Fact]
    public void Proximo_de_imortal_e_grao_mestre()
    {
        var r = CalculadoraRanking.Calcular(9500, 100, 10, 2, "teste");
        Assert.Equal("Grão Mestre", r.Titulo);
        Assert.Equal("Imortal", r.ProximoTitulo);
        Assert.True(r.HorasRestantes > 0);
        Assert.True(r.ProgressoAteImortal > 90);
    }

    [Fact]
    public void Acima_de_imortal_estabiliza_com_excedente()
    {
        var r = CalculadoraRanking.Calcular(12_000, 100, 10, 2, "teste");
        Assert.Equal("Imortal", r.Titulo);
        Assert.True(r.EImortal);
        Assert.Equal(100, r.ProgressoNoRanking);
        Assert.Equal(100, r.ProgressoAteImortal);
        Assert.Null(r.ProximoTitulo);
        Assert.Equal(0, r.XpRestante);
        Assert.Equal(0, r.HorasRestantes);
        Assert.Equal(200_000, r.XpExcedente);
    }

    [Fact]
    public void T_de_zero_e_imortal_batem_os_extremos()
    {
        Assert.Equal(0, CalculadoraRanking.LimiteHoras(0, 10_000, 2));
        Assert.Equal(10_000, CalculadoraRanking.LimiteHoras(13, 10_000, 2));
    }

    [Fact]
    public void Curva_maior_atrasa_os_rankings_intermediarios()
    {
        var p1 = CalculadoraRanking.LimiteHoras(7, 10_000, 1);
        var p2 = CalculadoraRanking.LimiteHoras(7, 10_000, 2);
        var p3 = CalculadoraRanking.LimiteHoras(7, 10_000, 3);

        Assert.True(p3 < p2);
        Assert.True(p2 < p1);
        Assert.True(p1 < 10_000);
    }
}
