using HorasExperiencia.Domain.Calendario;
using HorasExperiencia.Domain.Calculo;
using HorasExperiencia.Domain.Jornada;

namespace HorasExperiencia.UnitTests;

public class CalculadoraTests
{
    private static readonly HashSet<DayOfWeek> SegASex =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
    ];

    [Fact]
    public void Desconta_feriado_estadual_em_dia_util_de_sao_paulo()
    {
        var resultado = CalculadoraHorasExperiencia.Calcular(new ParametrosCalculo
        {
            DataInicial = new DateOnly(2024, 7, 8),
            DataFinal = new DateOnly(2024, 7, 12),
            HorasDiarias = 8,
            DiasTrabalho = SegASex,
            PercentualProdutivo = 70,
            PercentualAtividadePrincipal = 80,
            Feriados = CalendarioBrasil.Obter(2024, "SP", "São Paulo", incluirPontosFacultativos: false)
        });

        Assert.Equal(5, resultado.Totais.TotalDiasCorridos);
        Assert.Equal(5, resultado.Totais.TotalDiasUteisPossiveis);
        Assert.Equal(4, resultado.Totais.TotalDiasEfetivamenteTrabalhados);
        Assert.Equal(32m, resultado.Totais.TotalHorasNormais);
        Assert.Equal(32m, resultado.Totais.TotalHorasBrutas);
        Assert.Equal(22.4m, resultado.Totais.TotalHorasProdutivas);
        Assert.Equal(17.92m, resultado.Totais.TotalHorasAtividadePrincipal);
        Assert.Contains(resultado.Feriados, f => f.Data == new DateOnly(2024, 7, 9) && f.CaiuEmDiaUtil);
    }

    [Fact]
    public void Nao_desconta_independencia_quando_cai_no_sabado()
    {
        var resultado = CalculadoraHorasExperiencia.Calcular(new ParametrosCalculo
        {
            DataInicial = new DateOnly(2024, 9, 6),
            DataFinal = new DateOnly(2024, 9, 9),
            HorasDiarias = 8,
            DiasTrabalho = SegASex,
            Feriados = CalendarioBrasil.Obter(2024, "SP", "São Paulo", false)
        });

        Assert.Equal(2, resultado.Totais.TotalDiasUteisPossiveis);
        Assert.Equal(2, resultado.Totais.TotalDiasEfetivamenteTrabalhados);
        Assert.Contains(resultado.Feriados, f => f.Data == new DateOnly(2024, 9, 7) && !f.CaiuEmDiaUtil);
    }

    [Fact]
    public void Pontos_facultativos_de_carnaval_sao_opcionais()
    {
        var comFacultativos = CalculadoraHorasExperiencia.Calcular(new ParametrosCalculo
        {
            DataInicial = new DateOnly(2024, 2, 12),
            DataFinal = new DateOnly(2024, 2, 13),
            HorasDiarias = 8,
            DiasTrabalho = SegASex,
            Feriados = CalendarioBrasil.Obter(2024, "SP", "São Paulo", true)
        });

        var semFacultativos = CalculadoraHorasExperiencia.Calcular(new ParametrosCalculo
        {
            DataInicial = new DateOnly(2024, 2, 12),
            DataFinal = new DateOnly(2024, 2, 13),
            HorasDiarias = 8,
            DiasTrabalho = SegASex,
            Feriados = CalendarioBrasil.Obter(2024, "SP", "São Paulo", false)
        });

        Assert.Equal(0, comFacultativos.Totais.TotalDiasEfetivamenteTrabalhados);
        Assert.Equal(2, semFacultativos.Totais.TotalDiasEfetivamenteTrabalhados);
    }

    [Fact]
    public void Ferias_de_ano_completo_usam_cota_integral()
    {
        var direito = CalculadoraHorasExperiencia.CalcularFeriasProporcionais(
            new DateOnly(2024, 1, 1),
            new DateOnly(2024, 12, 31),
            30);

        Assert.Equal(30m, direito);
    }

    [Fact]
    public void Ferias_proporcionais_em_ano_nao_bissexto()
    {
        var direito = CalculadoraHorasExperiencia.CalcularFeriasProporcionais(
            new DateOnly(2023, 1, 1),
            new DateOnly(2023, 6, 30),
            30);

        Assert.Equal(14.8767m, direito);
    }

    [Fact]
    public void Horas_extras_semanais_usam_dias_efetivamente_trabalhados()
    {
        var resultado = CalculadoraHorasExperiencia.Calcular(new ParametrosCalculo
        {
            DataInicial = new DateOnly(2024, 7, 8),
            DataFinal = new DateOnly(2024, 7, 12),
            HorasDiarias = 8,
            DiasTrabalho = SegASex,
            HorasExtras = 2,
            PeriodicidadeExtras = PeriodicidadeHorasExtras.Semana,
            Feriados = CalendarioBrasil.Obter(2024, "SP", "São Paulo", false)
        });

        Assert.Equal(4, resultado.Totais.TotalDiasEfetivamenteTrabalhados);
        Assert.Equal(1.6m, resultado.Totais.TotalHorasExtras);
        Assert.Equal(33.6m, resultado.Totais.TotalHorasBrutas);
    }

    [Fact]
    public void Nao_inventa_horas_quando_jornada_falta()
    {
        var resultado = CalculadoraHorasExperiencia.Calcular(new ParametrosCalculo
        {
            DataInicial = new DateOnly(2024, 1, 2),
            DataFinal = new DateOnly(2024, 1, 2),
            DiasTrabalho = SegASex,
            VariaveisAusentes =
            [
                new VariavelAusente("Horas diárias", "não informada", null, "D × H")
            ]
        });

        Assert.Equal(1, resultado.Totais.TotalDiasEfetivamenteTrabalhados);
        Assert.Null(resultado.Totais.TotalHorasNormais);
        Assert.Contains("não calculado", resultado.Relatorio, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Fracao_de_janeiro_completo_e_um_mes()
    {
        var fracao = CalculadoraHorasExperiencia.FracaoDeMeses(
            new DateOnly(2024, 1, 1),
            new DateOnly(2024, 1, 31));

        Assert.Equal(1m, fracao);
    }

    [Fact]
    public void Aniversario_de_sao_paulo_cai_em_dia_util_em_2024()
    {
        var feriados = CalendarioBrasil.Obter(2024, "SP", "São Paulo", false);
        Assert.Contains(feriados, f => f.Data == new DateOnly(2024, 1, 25) && f.Abrangencia == AbrangenciaFeriado.Municipal);
        Assert.Contains(feriados, f => f.Data == new DateOnly(2024, 11, 20) && f.Abrangencia == AbrangenciaFeriado.Nacional);
    }
}
