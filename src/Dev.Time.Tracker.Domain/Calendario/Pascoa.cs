namespace Dev.Time.Tracker.Domain.Calendario;

/// <summary>
/// Calcula a Páscoa no calendário gregoriano (algoritmo de Meeus/Jones/Butcher),
/// base dos feriados móveis cristãos.
/// </summary>
public static class Pascoa
{
    public static DateOnly Em(int ano)
    {
        if (ano < 1583)
        {
            throw new ArgumentOutOfRangeException(nameof(ano), "O calendário gregoriano aplica-se a partir de 1583.");
        }

        var a = ano % 19;
        var b = ano / 100;
        var c = ano % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var mes = (h + l - 7 * m + 114) / 31;
        var dia = ((h + l - 7 * m + 114) % 31) + 1;

        return new DateOnly(ano, mes, dia);
    }

    public static DateOnly SegundaCarnaval(int ano) => Em(ano).AddDays(-48);

    public static DateOnly TercaCarnaval(int ano) => Em(ano).AddDays(-47);

    public static DateOnly SextaSanta(int ano) => Em(ano).AddDays(-2);

    public static DateOnly CorpusChristi(int ano) => Em(ano).AddDays(60);
}
