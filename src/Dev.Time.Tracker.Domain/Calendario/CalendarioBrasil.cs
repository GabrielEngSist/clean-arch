using Dev.Time.Tracker.Domain.Localizacao;
using Dev.Time.Tracker.Domain.Texto;

namespace Dev.Time.Tracker.Domain.Calendario;

/// <summary>
/// Calendário brasileiro com feriados nacionais oficiais, estaduais das 27 UFs
/// e municipais das capitais e de cidades de grande porte.
/// Feriados móveis usam a Páscoa gregoriana do ano informado.
/// </summary>
public static class CalendarioBrasil
{
    public static IReadOnlyList<Feriado> Obter(
        int ano,
        string? uf,
        string? cidade,
        bool incluirPontosFacultativos)
    {
        var feriados = new List<Feriado>();
        feriados.AddRange(Nacionais(ano));

        if (incluirPontosFacultativos)
        {
            feriados.AddRange(PontosFacultativosNacionais(ano));
        }

        if (!string.IsNullOrWhiteSpace(uf))
        {
            feriados.AddRange(Estaduais(ano, uf));
        }

        if (!string.IsNullOrWhiteSpace(cidade) && !string.IsNullOrWhiteSpace(uf))
        {
            feriados.AddRange(Municipais(ano, uf, cidade));
        }

        return feriados
            .GroupBy(f => (f.Data, f.Nome, f.Abrangencia))
            .Select(g => g.First())
            .OrderBy(f => f.Data)
            .ToList();
    }

    public static bool CidadeNoCatalogo(string? cidade, string? uf)
    {
        if (string.IsNullOrWhiteSpace(cidade) || string.IsNullOrWhiteSpace(uf))
        {
            return false;
        }

        var chaveCidade = Normalizador.SemAcentos(cidade);
        var ufNorm = uf.ToUpperInvariant();
        return MunicipaisFixos.Any(m => m.Uf == ufNorm && Normalizador.Equivale(m.Cidade, chaveCidade));
    }

    private static IEnumerable<Feriado> Nacionais(int ano)
    {
        yield return Fixo(ano, 1, 1, "Confraternização Universal", AbrangenciaFeriado.Nacional);
        yield return new Feriado(Pascoa.SextaSanta(ano), "Sexta-feira Santa", AbrangenciaFeriado.Nacional);
        yield return Fixo(ano, 4, 21, "Tiradentes", AbrangenciaFeriado.Nacional);
        yield return Fixo(ano, 5, 1, "Dia do Trabalho", AbrangenciaFeriado.Nacional);
        yield return Fixo(ano, 9, 7, "Independência do Brasil", AbrangenciaFeriado.Nacional);
        yield return Fixo(ano, 10, 12, "Nossa Senhora Aparecida", AbrangenciaFeriado.Nacional);
        yield return Fixo(ano, 11, 2, "Finados", AbrangenciaFeriado.Nacional);
        yield return Fixo(ano, 11, 15, "Proclamação da República", AbrangenciaFeriado.Nacional);

        if (ano >= 2024)
        {
            yield return Fixo(ano, 11, 20, "Dia Nacional de Zumbi e da Consciência Negra", AbrangenciaFeriado.Nacional);
        }

        yield return Fixo(ano, 12, 25, "Natal", AbrangenciaFeriado.Nacional);
    }

    private static IEnumerable<Feriado> PontosFacultativosNacionais(int ano)
    {
        yield return new Feriado(Pascoa.SegundaCarnaval(ano), "Carnaval (segunda-feira)", AbrangenciaFeriado.Facultativo, Facultativo: true);
        yield return new Feriado(Pascoa.TercaCarnaval(ano), "Carnaval (terça-feira)", AbrangenciaFeriado.Facultativo, Facultativo: true);
        yield return new Feriado(Pascoa.CorpusChristi(ano), "Corpus Christi", AbrangenciaFeriado.Facultativo, Facultativo: true);
    }

    private static IEnumerable<Feriado> Estaduais(int ano, string uf)
    {
        foreach (var (_, mes, dia, nome) in EstaduaisFixos.Where(e => e.Uf == uf.ToUpperInvariant()))
        {
            if (ano < 2024 && nome.Contains("Consciência Negra", StringComparison.OrdinalIgnoreCase))
            {
                yield return Fixo(ano, mes, dia, nome, AbrangenciaFeriado.Estadual, uf);
            }
            else if (!nome.Contains("Consciência Negra", StringComparison.OrdinalIgnoreCase))
            {
                yield return Fixo(ano, mes, dia, nome, AbrangenciaFeriado.Estadual, uf);
            }
        }

        if (ano < 2024 && uf.ToUpperInvariant() is "AL" or "AM" or "AP" or "MG" or "MT" or "RJ" or "SP")
        {
            yield return Fixo(ano, 11, 20, "Dia da Consciência Negra", AbrangenciaFeriado.Estadual, uf);
        }
    }

    private static IEnumerable<Feriado> Municipais(int ano, string uf, string cidade)
    {
        var ufNorm = uf.ToUpperInvariant();
        foreach (var item in MunicipaisFixos.Where(m => m.Uf == ufNorm && Normalizador.Equivale(m.Cidade, cidade)))
        {
            yield return Fixo(ano, item.Mes, item.Dia, item.Nome, AbrangenciaFeriado.Municipal, ufNorm, item.Cidade);
        }
    }

    private static Feriado Fixo(
        int ano,
        int mes,
        int dia,
        string nome,
        AbrangenciaFeriado abrangencia,
        string? uf = null,
        string? cidade = null)
        => new(new DateOnly(ano, mes, dia), nome, abrangencia, uf, cidade);

    private static readonly (string Uf, int Mes, int Dia, string Nome)[] EstaduaisFixos =
    [
        ("AC", 1, 23, "Dia do Evangélico"),
        ("AC", 3, 8, "Dia Internacional da Mulher (Acre)"),
        ("AC", 6, 15, "Aniversário do estado do Acre"),
        ("AC", 9, 5, "Dia da Amazônia"),
        ("AC", 11, 17, "Tratado de Petrópolis"),
        ("AL", 6, 24, "São João"),
        ("AL", 6, 29, "São Pedro"),
        ("AL", 9, 16, "Emancipação política de Alagoas"),
        ("AM", 9, 5, "Dia da Amazônia"),
        ("AM", 12, 8, "Nossa Senhora da Conceição"),
        ("AP", 3, 19, "São José, padroeiro do Amapá"),
        ("AP", 10, 5, "Criação do estado do Amapá"),
        ("BA", 7, 2, "Independência da Bahia"),
        ("CE", 3, 25, "Data magna do Ceará"),
        ("DF", 11, 30, "Dia do Evangélico"),
        ("GO", 7, 26, "Fundação de Goiás"),
        ("MA", 7, 28, "Adesão do Maranhão à Independência"),
        ("MS", 10, 11, "Criação do estado de Mato Grosso do Sul"),
        ("PA", 8, 15, "Adesão do Pará à Independência"),
        ("PB", 8, 5, "Fundação da Paraíba"),
        ("PE", 3, 6, "Revolução Pernambucana"),
        ("PI", 10, 19, "Dia do Piauí"),
        ("PR", 12, 19, "Emancipação política do Paraná"),
        ("RJ", 4, 23, "São Jorge"),
        ("RN", 10, 3, "Mártires de Cunhaú e Uruaçu"),
        ("RO", 1, 4, "Criação do estado de Rondônia"),
        ("RO", 6, 18, "Dia do Evangélico"),
        ("RR", 10, 5, "Criação do estado de Roraima"),
        ("RS", 9, 20, "Revolução Farroupilha"),
        ("SC", 8, 11, "Dia de Santa Catarina"),
        ("SE", 7, 8, "Emancipação política de Sergipe"),
        ("SP", 7, 9, "Revolução Constitucionalista de 1932"),
        ("TO", 3, 18, "Autonomia do Tocantins"),
        ("TO", 10, 5, "Criação do estado do Tocantins")
    ];

    private static readonly (string Cidade, string Uf, int Mes, int Dia, string Nome)[] MunicipaisFixos =
    [
        ("Rio Branco", "AC", 12, 28, "Aniversário de Rio Branco"),
        ("Maceió", "AL", 12, 5, "Aniversário de Maceió"),
        ("Macapá", "AP", 2, 4, "Aniversário de Macapá"),
        ("Manaus", "AM", 10, 24, "Aniversário de Manaus"),
        ("Salvador", "BA", 3, 29, "Aniversário de Salvador"),
        ("Salvador", "BA", 6, 24, "São João"),
        ("Salvador", "BA", 12, 8, "Nossa Senhora da Conceição"),
        ("Feira de Santana", "BA", 9, 18, "Aniversário de Feira de Santana"),
        ("Fortaleza", "CE", 4, 13, "Aniversário de Fortaleza"),
        ("Vitória", "ES", 9, 8, "Nossa Senhora da Vitória"),
        ("Goiânia", "GO", 10, 24, "Aniversário de Goiânia"),
        ("São Luís", "MA", 9, 8, "Aniversário de São Luís"),
        ("Cuiabá", "MT", 4, 8, "Aniversário de Cuiabá"),
        ("Campo Grande", "MS", 8, 26, "Aniversário de Campo Grande"),
        ("Belo Horizonte", "MG", 12, 12, "Aniversário de Belo Horizonte"),
        ("Uberlândia", "MG", 8, 31, "Aniversário de Uberlândia"),
        ("Juiz de Fora", "MG", 5, 31, "Aniversário de Juiz de Fora"),
        ("Contagem", "MG", 6, 30, "Aniversário de Contagem"),
        ("Belém", "PA", 1, 12, "Aniversário de Belém"),
        ("João Pessoa", "PB", 8, 5, "Aniversário de João Pessoa"),
        ("Recife", "PE", 3, 12, "Aniversário de Recife"),
        ("Recife", "PE", 7, 16, "Nossa Senhora do Carmo"),
        ("Jaboatão dos Guararapes", "PE", 5, 4, "Aniversário de Jaboatão dos Guararapes"),
        ("Teresina", "PI", 8, 16, "Aniversário de Teresina"),
        ("Curitiba", "PR", 3, 29, "Aniversário de Curitiba"),
        ("Curitiba", "PR", 9, 8, "Nossa Senhora da Luz dos Pinhais"),
        ("Londrina", "PR", 12, 10, "Aniversário de Londrina"),
        ("Maringá", "PR", 5, 10, "Aniversário de Maringá"),
        ("Rio de Janeiro", "RJ", 1, 20, "São Sebastião"),
        ("Niterói", "RJ", 11, 22, "Aniversário de Niterói"),
        ("São Gonçalo", "RJ", 9, 21, "Aniversário de São Gonçalo"),
        ("Duque de Caxias", "RJ", 12, 25, "Aniversário de Duque de Caxias"),
        ("Nova Iguaçu", "RJ", 11, 15, "Aniversário de Nova Iguaçu"),
        ("Natal", "RN", 11, 21, "Nossa Senhora da Apresentação"),
        ("Porto Alegre", "RS", 3, 26, "Aniversário de Porto Alegre"),
        ("Caxias do Sul", "RS", 6, 20, "Aniversário de Caxias do Sul"),
        ("Porto Velho", "RO", 10, 2, "Aniversário de Porto Velho"),
        ("Boa Vista", "RR", 7, 9, "Aniversário de Boa Vista"),
        ("Florianópolis", "SC", 3, 23, "Aniversário de Florianópolis"),
        ("Joinville", "SC", 3, 9, "Aniversário de Joinville"),
        ("Blumenau", "SC", 9, 2, "Aniversário de Blumenau"),
        ("São Paulo", "SP", 1, 25, "Aniversário de São Paulo"),
        ("Campinas", "SP", 7, 14, "Aniversário de Campinas"),
        ("Guarulhos", "SP", 12, 8, "Nossa Senhora da Conceição"),
        ("Santos", "SP", 1, 26, "Aniversário de Santos"),
        ("São Bernardo do Campo", "SP", 8, 20, "Aniversário de São Bernardo do Campo"),
        ("Santo André", "SP", 4, 8, "Aniversário de Santo André"),
        ("Osasco", "SP", 2, 19, "Aniversário de Osasco"),
        ("São José dos Campos", "SP", 7, 27, "Aniversário de São José dos Campos"),
        ("Ribeirão Preto", "SP", 6, 19, "Aniversário de Ribeirão Preto"),
        ("Sorocaba", "SP", 8, 15, "Aniversário de Sorocaba"),
        ("Aracaju", "SE", 3, 17, "Aniversário de Aracaju"),
        ("Palmas", "TO", 5, 20, "Aniversário de Palmas"),
        ("Brasília", "DF", 4, 21, "Fundação de Brasília")
    ];
}
