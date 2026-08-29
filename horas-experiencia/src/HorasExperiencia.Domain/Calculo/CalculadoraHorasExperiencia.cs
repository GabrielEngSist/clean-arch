using System.Globalization;
using System.Text;
using HorasExperiencia.Domain.Calendario;
using HorasExperiencia.Domain.Jornada;

namespace HorasExperiencia.Domain.Calculo;

public static class CalculadoraHorasExperiencia
{
    public static ResultadoCalculo Calcular(ParametrosCalculo parametros)
    {
        if (parametros.DataFinal < parametros.DataInicial)
        {
            throw new ArgumentException("A data final deve ser maior ou igual à data inicial.");
        }

        var avisos = parametros.Avisos.ToList();
        var feriadosPorData = AgruparFeriados(parametros.Feriados);
        var feriadosRelatorio = new List<FeriadoDescontado>();
        var feriadosJaListados = new HashSet<(DateOnly, string)>();

        var diasCorridos = parametros.DataFinal.DayNumber - parametros.DataInicial.DayNumber + 1;
        var diasUteisPossiveis = 0;
        var feriadosNacionaisUteis = 0;
        var feriadosEstaduaisUteis = 0;
        var feriadosMunicipaisUteis = 0;
        var facultativosUteis = 0;
        var extrasUsuarioUteis = 0;
        var diasFeriasExplicitas = 0;
        var diasAfastamento = 0;
        var diasTrabalhadosBrutos = 0;

        var porAno = new Dictionary<int, AccAno>();

        for (var data = parametros.DataInicial; data <= parametros.DataFinal; data = data.AddDays(1))
        {
            var ano = ObterAno(porAno, data.Year);
            ano.DiasCorridos++;

            var ehDiaDeJornada = parametros.DiasTrabalho is { Count: > 0 } &&
                                 parametros.DiasTrabalho.Contains(data.DayOfWeek);

            if (!ehDiaDeJornada)
            {
                continue;
            }

            diasUteisPossiveis++;
            ano.DiasUteisPossiveis++;

            var feriadosDoDia = feriadosPorData.GetValueOrDefault(data) ?? [];
            foreach (var feriado in feriadosDoDia)
            {
                if (feriadosJaListados.Add((feriado.Data, feriado.Nome)))
                {
                    feriadosRelatorio.Add(new FeriadoDescontado(
                        feriado.Data,
                        feriado.Nome,
                        feriado.Abrangencia,
                        CaiuEmDiaUtil: true,
                        feriado.Facultativo));
                }
            }

            var feriadoAplicavel = feriadosDoDia.FirstOrDefault();
            var emFerias = parametros.PeriodosFerias.Any(p => p.Contem(data));
            var emAfastamento = parametros.Afastamentos.Any(p => p.Contem(data));

            if (feriadoAplicavel is not null)
            {
                ano.FeriadosEmDiasUteis++;
                switch (feriadoAplicavel.Abrangencia)
                {
                    case AbrangenciaFeriado.Nacional:
                        feriadosNacionaisUteis++;
                        break;
                    case AbrangenciaFeriado.Estadual:
                        feriadosEstaduaisUteis++;
                        break;
                    case AbrangenciaFeriado.Municipal:
                        feriadosMunicipaisUteis++;
                        break;
                    case AbrangenciaFeriado.Facultativo:
                        facultativosUteis++;
                        break;
                    case AbrangenciaFeriado.InformadoPeloUsuario:
                        extrasUsuarioUteis++;
                        break;
                }

                continue;
            }

            if (emFerias)
            {
                diasFeriasExplicitas++;
                ano.DiasDeFerias++;
                continue;
            }

            if (emAfastamento)
            {
                diasAfastamento++;
                ano.DiasDeAfastamento++;
                continue;
            }

            diasTrabalhadosBrutos++;
            ano.DiasTrabalhados++;
        }

        foreach (var feriado in parametros.Feriados)
        {
            var caiuEmDiaUtil = parametros.DiasTrabalho is { Count: > 0 } &&
                                parametros.DiasTrabalho.Contains(feriado.Data.DayOfWeek) &&
                                feriado.Data >= parametros.DataInicial &&
                                feriado.Data <= parametros.DataFinal;

            if (!caiuEmDiaUtil && feriadosJaListados.Add((feriado.Data, feriado.Nome)))
            {
                feriadosRelatorio.Add(new FeriadoDescontado(
                    feriado.Data,
                    feriado.Nome,
                    feriado.Abrangencia,
                    CaiuEmDiaUtil: false,
                    feriado.Facultativo));
            }
        }

        var feriasPorEstimativa = parametros.PeriodosFerias.Count == 0 && parametros.DiasFeriasPorAno is > 0;
        decimal feriasCalendario = 0;
        decimal feriasDiasUteisEstimados = 0;
        var diasTrabalhados = diasTrabalhadosBrutos;

        if (feriasPorEstimativa)
        {
            feriasCalendario = CalcularFeriasProporcionais(
                parametros.DataInicial,
                parametros.DataFinal,
                parametros.DiasFeriasPorAno!.Value);

            var fatorSemana = parametros.DiasTrabalho is { Count: > 0 }
                ? parametros.DiasTrabalho.Count / 7m
                : 0m;

            feriasDiasUteisEstimados = decimal.Round(feriasCalendario * fatorSemana, 4, MidpointRounding.AwayFromZero);
            var desconto = Math.Min(diasTrabalhadosBrutos, (int)decimal.Round(feriasDiasUteisEstimados, 0, MidpointRounding.AwayFromZero));
            diasTrabalhados = diasTrabalhadosBrutos - desconto;

            avisos.Add(
                "As férias foram descontadas de forma proporcional, porque não foram informadas as datas em que efetivamente ocorreram. " +
                "O desconto converte os dias corridos de direito em dias da jornada (dias de férias × dias trabalhados na semana ÷ 7) e remove esse total dos dias úteis restantes após feriados e afastamentos.");
        }
        else if (parametros.PeriodosFerias.Count > 0 && parametros.DiasFeriasPorAno is not null)
        {
            feriasCalendario = CalcularFeriasProporcionais(
                parametros.DataInicial,
                parametros.DataFinal,
                parametros.DiasFeriasPorAno.Value);

            avisos.Add(
                $"Foram usadas as datas explícitas de férias ({diasFeriasExplicitas} dia(s) úteis). " +
                $"O direito proporcional no intervalo seria de {feriasCalendario:0.##} dia(s) corridos; a diferença não foi inventada nem ajustada automaticamente.");
        }

        var fracaoMeses = FracaoDeMeses(parametros.DataInicial, parametros.DataFinal);
        var fracaoSemanas = parametros.DiasTrabalho is { Count: > 0 }
            ? diasTrabalhados / (decimal)parametros.DiasTrabalho.Count
            : 0m;

        decimal? horasNormais = parametros.HorasDiarias is null
            ? null
            : decimal.Round(diasTrabalhados * parametros.HorasDiarias.Value, 4, MidpointRounding.AwayFromZero);

        decimal? horasExtras = CalcularHorasExtras(
            parametros,
            diasTrabalhados,
            fracaoSemanas,
            fracaoMeses,
            avisos);

        decimal? horasBrutas = horasNormais is null
            ? null
            : decimal.Round(horasNormais.Value + (horasExtras ?? 0), 4, MidpointRounding.AwayFromZero);

        decimal? horasProdutivas = horasBrutas is null || parametros.PercentualProdutivo is null
            ? null
            : decimal.Round(horasBrutas.Value * (parametros.PercentualProdutivo.Value / 100m), 4, MidpointRounding.AwayFromZero);

        decimal? horasPrincipais = horasProdutivas is null || parametros.PercentualAtividadePrincipal is null
            ? null
            : decimal.Round(horasProdutivas.Value * (parametros.PercentualAtividadePrincipal.Value / 100m), 4, MidpointRounding.AwayFromZero);

        foreach (var ano in porAno.Values)
        {
            ano.HorasNormais = parametros.HorasDiarias is null
                ? null
                : decimal.Round(ano.DiasTrabalhados * parametros.HorasDiarias.Value, 4, MidpointRounding.AwayFromZero);
        }

        var totais = new TotaisCalculo(
            diasCorridos,
            diasUteisPossiveis,
            diasTrabalhados,
            horasNormais,
            horasExtras,
            horasBrutas,
            horasProdutivas,
            horasPrincipais);

        var etapas = MontarEtapas(
            parametros,
            totais,
            feriadosNacionaisUteis,
            feriadosEstaduaisUteis,
            feriadosMunicipaisUteis,
            facultativosUteis,
            extrasUsuarioUteis,
            diasFeriasExplicitas,
            feriasCalendario,
            feriasDiasUteisEstimados,
            feriasPorEstimativa,
            diasAfastamento,
            diasTrabalhadosBrutos,
            fracaoSemanas,
            fracaoMeses);

        var resultado = new ResultadoCalculo
        {
            Parametros = parametros,
            Totais = totais,
            Etapas = etapas,
            PorAno = porAno.Values
                .OrderBy(a => a.Ano)
                .Select(a => new ResumoAnual(a.Ano, a.DiasCorridos, a.DiasUteisPossiveis, a.FeriadosEmDiasUteis, a.DiasDeFerias, a.DiasDeAfastamento, a.DiasTrabalhados, a.HorasNormais))
                .ToList(),
            Feriados = feriadosRelatorio.OrderBy(f => f.Data).ThenBy(f => f.Nome).ToList(),
            VariaveisAusentes = parametros.VariaveisAusentes,
            Avisos = avisos,
            Relatorio = string.Empty,
            FeriasCalendarioProporcionais = feriasCalendario,
            FeriasDiasUteisEstimados = feriasDiasUteisEstimados,
            FeriasPorEstimativa = feriasPorEstimativa,
            FracaoDeMeses = fracaoMeses,
            FracaoDeSemanasTrabalhadas = fracaoSemanas
        };

        return resultado with { Relatorio = GerarRelatorio(resultado) };
    }

    public static decimal CalcularFeriasProporcionais(DateOnly inicio, DateOnly fim, decimal diasPorAno)
    {
        decimal total = 0;
        for (var ano = inicio.Year; ano <= fim.Year; ano++)
        {
            var inicioAno = new DateOnly(ano, 1, 1);
            var fimAno = new DateOnly(ano, 12, 31);
            var trechoInicio = inicio > inicioAno ? inicio : inicioAno;
            var trechoFim = fim < fimAno ? fim : fimAno;
            var diasNoTrecho = trechoFim.DayNumber - trechoInicio.DayNumber + 1;
            var diasNoAno = DateTime.IsLeapYear(ano) ? 366 : 365;

            total += diasNoTrecho == diasNoAno
                ? diasPorAno
                : diasPorAno * diasNoTrecho / diasNoAno;
        }

        return decimal.Round(total, 4, MidpointRounding.AwayFromZero);
    }

    public static decimal FracaoDeMeses(DateOnly inicio, DateOnly fim)
    {
        decimal fracao = 0;
        var cursor = new DateOnly(inicio.Year, inicio.Month, 1);
        var limite = new DateOnly(fim.Year, fim.Month, 1);

        while (cursor <= limite)
        {
            var inicioMes = cursor;
            var fimMes = inicioMes.AddMonths(1).AddDays(-1);
            var trechoInicio = inicio > inicioMes ? inicio : inicioMes;
            var trechoFim = fim < fimMes ? fim : fimMes;
            var diasNoMes = DateTime.DaysInMonth(cursor.Year, cursor.Month);
            var diasNoTrecho = trechoFim.DayNumber - trechoInicio.DayNumber + 1;
            fracao += diasNoTrecho / (decimal)diasNoMes;
            cursor = cursor.AddMonths(1);
        }

        return decimal.Round(fracao, 4, MidpointRounding.AwayFromZero);
    }

    private static decimal? CalcularHorasExtras(
        ParametrosCalculo parametros,
        int diasTrabalhados,
        decimal fracaoSemanas,
        decimal fracaoMeses,
        List<string> avisos)
    {
        if (parametros.HorasExtras is null)
        {
            return null;
        }

        if (parametros.PeriodicidadeExtras is null)
        {
            avisos.Add("As horas extras foram informadas, mas a periodicidade (dia, semana ou mês) não. O valor não foi inventado.");
            return null;
        }

        var quantidade = parametros.HorasExtras.Value;
        var bruto = parametros.PeriodicidadeExtras switch
        {
            PeriodicidadeHorasExtras.Dia => quantidade * diasTrabalhados,
            PeriodicidadeHorasExtras.Semana => quantidade * fracaoSemanas,
            PeriodicidadeHorasExtras.Mes => quantidade * fracaoMeses,
            _ => 0m
        };

        return decimal.Round(bruto, 4, MidpointRounding.AwayFromZero);
    }

    private static Dictionary<DateOnly, List<Feriado>> AgruparFeriados(IReadOnlyList<Feriado> feriados)
    {
        var mapa = new Dictionary<DateOnly, List<Feriado>>();
        foreach (var feriado in feriados.OrderBy(f => Prioridade(f.Abrangencia)))
        {
            if (!mapa.TryGetValue(feriado.Data, out var lista))
            {
                lista = [];
                mapa[feriado.Data] = lista;
            }

            lista.Add(feriado);
        }

        return mapa;
    }

    private static int Prioridade(AbrangenciaFeriado abrangencia) => abrangencia switch
    {
        AbrangenciaFeriado.Nacional => 0,
        AbrangenciaFeriado.Estadual => 1,
        AbrangenciaFeriado.Municipal => 2,
        AbrangenciaFeriado.InformadoPeloUsuario => 3,
        AbrangenciaFeriado.Facultativo => 4,
        _ => 5
    };

    private static AccAno ObterAno(Dictionary<int, AccAno> mapa, int ano)
    {
        if (!mapa.TryGetValue(ano, out var acc))
        {
            acc = new AccAno { Ano = ano };
            mapa[ano] = acc;
        }

        return acc;
    }

    private static List<EtapaCalculo> MontarEtapas(
        ParametrosCalculo parametros,
        TotaisCalculo totais,
        int nacionais,
        int estaduais,
        int municipais,
        int facultativos,
        int extrasUsuario,
        int feriasExplicitas,
        decimal feriasCalendario,
        decimal feriasUteisEstimadas,
        bool feriasEstimativa,
        int afastamentos,
        int trabalhadosAntesFeriasEstimadas,
        decimal fracaoSemanas,
        decimal fracaoMeses)
    {
        var diasJornada = parametros.DiasTrabalho is { Count: > 0 }
            ? DiasDaSemanaParser.Descrever(parametros.DiasTrabalho)
            : "não informados";

        var etapas = new List<EtapaCalculo>
        {
            new(
                1,
                "Dias corridos no período",
                "Contagem inclusiva de todos os dias do calendário entre a data inicial e a data final, sem usar médias anuais.",
                totais.TotalDiasCorridos,
                "dias",
                [
                    $"Início: {parametros.DataInicial:dd/MM/yyyy}",
                    $"Fim: {parametros.DataFinal:dd/MM/yyyy}",
                    $"Fórmula: data final − data inicial + 1 = {totais.TotalDiasCorridos}"
                ]),
            new(
                2,
                "Dias úteis reais da jornada",
                "Dias cuja weekday coincide com os dias normalmente trabalhados, percorridos dia a dia.",
                totais.TotalDiasUteisPossiveis,
                "dias",
                [
                    $"Jornada: {diasJornada}",
                    $"Total de dias úteis possíveis no período: {totais.TotalDiasUteisPossiveis}"
                ]),
            new(
                3,
                "Feriados nacionais em dias úteis",
                "Feriados nacionais que caíram em dia da jornada. Feriados em fins de semana (ou fora da jornada) não reduzem o total de dias úteis.",
                nacionais,
                "dias",
                [
                    $"Feriados nacionais descontados em dia útil: {nacionais}"
                ]),
            new(
                4,
                "Feriados estaduais e municipais em dias úteis",
                "Feriados da UF e do município informados, apenas quando coincidem com um dia da jornada e ainda não tinham sido descontados como feriado nacional.",
                estaduais + municipais + extrasUsuario,
                "dias",
                [
                    $"Estaduais em dia útil: {estaduais}",
                    $"Municipais em dia útil: {municipais}",
                    $"Informados pelo usuário em dia útil: {extrasUsuario}"
                ]),
            new(
                5,
                "Férias no intervalo",
                feriasEstimativa
                    ? "Direito de férias proporcional/completo no intervalo, convertido em dias da jornada por falta de datas específicas."
                    : "Dias da jornada que caíram dentro dos períodos de férias informados.",
                feriasEstimativa ? feriasUteisEstimadas : feriasExplicitas,
                feriasEstimativa ? "dias úteis estimados" : "dias úteis",
                feriasEstimativa
                    ?
                    [
                        $"Direito em dias corridos no intervalo: {feriasCalendario:0.####}",
                        $"Conversão para dias da jornada: {feriasUteisEstimadas:0.####}",
                        "Anos completos recebem a cota integral; o restante é proporcional aos dias corridos daquele ano."
                    ]
                    :
                    [
                        $"Dias úteis em férias (datas explícitas): {feriasExplicitas}",
                        parametros.DiasFeriasPorAno is null
                            ? "Cota anual de férias não informada; apenas as datas explícitas foram usadas."
                            : $"Cota anual informada: {parametros.DiasFeriasPorAno} dia(s)/ano (referência, sem ajuste automático)."
                    ]),
            new(
                6,
                "Afastamentos e ausências",
                "Licenças, atestados e outros períodos sem trabalho informados, descontados apenas nos dias da jornada e sem duplicar feriado ou férias já removidos.",
                afastamentos,
                "dias",
                [
                    $"Dias úteis em afastamento: {afastamentos}",
                    parametros.Afastamentos.Count == 0
                        ? "Nenhum período de afastamento informado."
                        : $"{parametros.Afastamentos.Count} período(s) informado(s)."
                ]),
            new(
                7,
                "Horas normais de trabalho",
                "Dias efetivamente trabalhados × jornada diária.",
                totais.TotalHorasNormais,
                "horas",
                [
                    $"Dias trabalhados após descontos: {totais.TotalDiasEfetivamenteTrabalhados}" +
                    (feriasEstimativa ? $" (antes da estimativa de férias: {trabalhadosAntesFeriasEstimadas})" : string.Empty),
                    parametros.HorasDiarias is null
                        ? "Horas normais = D × H, com H = horas diárias (não informado)."
                        : $"Horas diárias: {parametros.HorasDiarias}",
                    facultativos > 0
                        ? $"Pontos facultativos descontados em dia útil (Carnaval, Corpus Christi etc.): {facultativos}"
                        : "Nenhum ponto facultativo descontado em dia útil."
                ]),
            new(
                8,
                "Horas extras",
                "Acumuladas à parte, conforme a periodicidade informada, sobre o tempo efetivamente trabalhado ou sobre a fração real de semanas/meses do período.",
                totais.TotalHorasExtras,
                "horas",
                [
                    parametros.HorasExtras is null
                        ? "Horas extras não informadas. Fórmula: E_dia × dias trabalhados, ou E_semana × (dias trabalhados ÷ dias na jornada semanal), ou E_mês × fração real de meses."
                        : $"Quantidade informada: {parametros.HorasExtras} hora(s) por {parametros.PeriodicidadeExtras?.ToString().ToLowerInvariant() ?? "periodicidade não informada"}",
                    $"Fração de semanas trabalhadas: {fracaoSemanas:0.####}",
                    $"Fração real de meses no período: {fracaoMeses:0.####}"
                ]),
            new(
                9,
                "Horas efetivamente produtivas",
                "Horas brutas × percentual produtivo, descontando pausas, reuniões improdutivas, interrupções e distrações.",
                totais.TotalHorasProdutivas,
                "horas",
                [
                    parametros.PercentualProdutivo is null
                        ? "Horas produtivas = horas brutas × P / 100, com P não informado."
                        : $"Percentual produtivo: {parametros.PercentualProdutivo}%",
                    totais.TotalHorasBrutas is null
                        ? "Horas brutas ainda não calculáveis."
                        : $"Horas brutas (normais + extras): {totais.TotalHorasBrutas:0.####}"
                ]),
            new(
                10,
                "Horas da atividade principal",
                "Aplicado sobre as horas produtivas: tempo dedicado diretamente à atividade principal.",
                totais.TotalHorasAtividadePrincipal,
                "horas",
                [
                    parametros.PercentualAtividadePrincipal is null
                        ? "Horas da atividade principal = horas produtivas × A / 100, com A não informado."
                        : $"Percentual da atividade principal: {parametros.PercentualAtividadePrincipal}%"
                ])
        };

        return etapas;
    }

    private static string GerarRelatorio(ResultadoCalculo resultado)
    {
        var cultura = CultureInfo.GetCultureInfo("pt-BR");
        var texto = new StringBuilder();
        var p = resultado.Parametros;
        var t = resultado.Totais;

        texto.AppendLine("RELATÓRIO DE HORAS DE EXPERIÊNCIA PROFISSIONAL");
        texto.AppendLine(new string('=', 64));
        texto.AppendLine();
        texto.AppendLine("Parâmetros");
        texto.AppendLine($"- Período: {p.DataInicial:dd/MM/yyyy} a {p.DataFinal:dd/MM/yyyy}");
        texto.AppendLine($"- Local: {DescreverLocal(p)}");
        texto.AppendLine($"- Jornada: {(p.HorasDiarias?.ToString("0.##", cultura) ?? "[não informado]")} h/dia");
        texto.AppendLine($"- Dias trabalhados: {(p.DiasTrabalho is { Count: > 0 } ? DiasDaSemanaParser.Descrever(p.DiasTrabalho) : "[não informado]")}");
        texto.AppendLine($"- Tempo produtivo: {(p.PercentualProdutivo?.ToString("0.##", cultura) ?? "[não informado]")}%");
        texto.AppendLine($"- Atividade principal: {(p.PercentualAtividadePrincipal?.ToString("0.##", cultura) ?? "[não informado]")}%");
        texto.AppendLine($"- Horas extras: {DescreverExtras(p, cultura)}");
        texto.AppendLine($"- Férias: {DescreverFerias(p, resultado, cultura)}");
        texto.AppendLine($"- Afastamentos: {(p.Afastamentos.Count == 0 ? "nenhum informado" : string.Join("; ", p.Afastamentos.Select(a => $"{a.Inicio:dd/MM/yyyy}–{a.Fim:dd/MM/yyyy} ({a.Motivo ?? "sem motivo"})")))}");
        texto.AppendLine();

        if (resultado.VariaveisAusentes.Count > 0)
        {
            texto.AppendLine("Variáveis não informadas (nenhum valor foi inventado)");
            foreach (var v in resultado.VariaveisAusentes)
            {
                texto.AppendLine($"- {v.Nome}: {v.Descricao}");
                if (!string.IsNullOrWhiteSpace(v.Impacto))
                {
                    texto.AppendLine($"  Impacto: {v.Impacto}");
                }

                if (!string.IsNullOrWhiteSpace(v.FormulaParametrizada))
                {
                    texto.AppendLine($"  Fórmula: {v.FormulaParametrizada}");
                }
            }

            texto.AppendLine();
        }

        if (resultado.Avisos.Count > 0)
        {
            texto.AppendLine("Avisos");
            foreach (var aviso in resultado.Avisos)
            {
                texto.AppendLine($"- {aviso}");
            }

            texto.AppendLine();
        }

        texto.AppendLine("Etapas do cálculo");
        foreach (var etapa in resultado.Etapas)
        {
            var valor = etapa.Valor is null ? "não calculado" : etapa.Valor.Value.ToString("N4", cultura);
            texto.AppendLine($"{etapa.Numero}. {etapa.Titulo}: {valor} {etapa.Unidade}".Trim());
            texto.AppendLine($"   {etapa.Descricao}");
            foreach (var detalhe in etapa.Detalhes)
            {
                texto.AppendLine($"   - {detalhe}");
            }
        }

        texto.AppendLine();
        texto.AppendLine("Resumo por ano civil");
        foreach (var ano in resultado.PorAno)
        {
            texto.AppendLine(
                $"- {ano.Ano}: {ano.DiasCorridos} corridos, {ano.DiasUteisPossiveis} úteis possíveis, " +
                $"{ano.FeriadosEmDiasUteis} feriados em dia útil, {ano.DiasDeFerias} férias (datas), " +
                $"{ano.DiasDeAfastamento} afastamentos, {ano.DiasTrabalhados} trabalhados" +
                (ano.HorasNormais is null ? string.Empty : $", {ano.HorasNormais.Value.ToString("N2", cultura)} h normais"));
        }

        var feriadosUteis = resultado.Feriados.Where(f => f.CaiuEmDiaUtil).ToList();
        if (feriadosUteis.Count > 0)
        {
            texto.AppendLine();
            texto.AppendLine("Feriados que caíram em dia da jornada");
            foreach (var feriado in feriadosUteis)
            {
                var tipo = feriado.Facultativo ? "facultativo" : feriado.Abrangencia.ToString().ToLowerInvariant();
                texto.AppendLine($"- {feriado.Data:dd/MM/yyyy} — {feriado.Nome} ({tipo})");
            }
        }

        texto.AppendLine();
        texto.AppendLine("Totais");
        texto.AppendLine(new string('-', 64));
        texto.AppendLine($"Total de dias úteis possíveis no período: {t.TotalDiasUteisPossiveis}");
        texto.AppendLine($"Total de dias efetivamente trabalhados: {t.TotalDiasEfetivamenteTrabalhados}");
        texto.AppendLine($"Total de horas normais trabalhadas: {Fmt(t.TotalHorasNormais, cultura)}");
        texto.AppendLine($"Total de horas extras: {Fmt(t.TotalHorasExtras, cultura)}");
        texto.AppendLine($"Total de horas brutas trabalhadas: {Fmt(t.TotalHorasBrutas, cultura)}");
        texto.AppendLine($"Total de horas efetivamente produtivas: {Fmt(t.TotalHorasProdutivas, cultura)}");
        texto.AppendLine($"Total de horas dedicadas diretamente à atividade principal: {Fmt(t.TotalHorasAtividadePrincipal, cultura)}");

        return texto.ToString();
    }

    private static string Fmt(decimal? valor, CultureInfo cultura)
        => valor is null ? "não calculado (variável ausente)" : valor.Value.ToString("N4", cultura);

    private static string DescreverLocal(ParametrosCalculo p)
    {
        if (p.Local is null)
        {
            return "[não informado]";
        }

        var partes = new[] { p.Local.Cidade, p.Local.Estado, p.Local.Pais }
            .Where(x => !string.IsNullOrWhiteSpace(x));
        return string.Join(", ", partes);
    }

    private static string DescreverExtras(ParametrosCalculo p, CultureInfo cultura)
    {
        if (p.HorasExtras is null)
        {
            return "[não informado]";
        }

        var periodo = p.PeriodicidadeExtras switch
        {
            PeriodicidadeHorasExtras.Dia => "dia",
            PeriodicidadeHorasExtras.Semana => "semana",
            PeriodicidadeHorasExtras.Mes => "mês",
            _ => "[periodicidade não informada]"
        };

        return $"{p.HorasExtras.Value.ToString("0.##", cultura)} h / {periodo}";
    }

    private static string DescreverFerias(ParametrosCalculo p, ResultadoCalculo r, CultureInfo cultura)
    {
        var partes = new List<string>();
        if (p.DiasFeriasPorAno is not null)
        {
            partes.Add($"{p.DiasFeriasPorAno.Value.ToString("0.##", cultura)} dia(s)/ano");
        }

        if (p.PeriodosFerias.Count > 0)
        {
            partes.Add(string.Join("; ", p.PeriodosFerias.Select(a => $"{a.Inicio:dd/MM/yyyy}–{a.Fim:dd/MM/yyyy}")));
        }

        if (r.FeriasPorEstimativa)
        {
            partes.Add($"estimativa proporcional de {r.FeriasCalendarioProporcionais.ToString("0.##", cultura)} dia(s) corridos");
        }

        return partes.Count == 0 ? "[não informado]" : string.Join(" | ", partes);
    }

    private sealed class AccAno
    {
        public int Ano { get; init; }
        public int DiasCorridos { get; set; }
        public int DiasUteisPossiveis { get; set; }
        public int FeriadosEmDiasUteis { get; set; }
        public int DiasDeFerias { get; set; }
        public int DiasDeAfastamento { get; set; }
        public int DiasTrabalhados { get; set; }
        public decimal? HorasNormais { get; set; }
    }
}
