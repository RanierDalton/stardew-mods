namespace Fazenda40;

/// <summary>O que passa por um fio. Um quadrado pode ter os dois.</summary>
[Flags]
public enum Fio { Nenhum = 0, Energia = 1, Dados = 2 }

/// <summary>Um aparelho ligado às redes, com o que ele gera, gasta e informa.</summary>
public sealed class Aparelho
{
    public Aparelho(int x, int y, int gera = 0, int gasta = 0, bool temSinal = false)
    {
        (this.X, this.Y, this.Gera, this.Gasta, this.TemSinal) = (x, y, gera, gasta, temSinal);
    }

    public int X { get; }
    public int Y { get; }
    public int Gera { get; }
    public int Gasta { get; }

    /// <summary>Se o aparelho quer avisar algo. O aviso só sai se ele tiver energia.</summary>
    public bool TemSinal { get; }

    // Preenchidos por Rede.Calcular.
    public int GeradoNaRede { get; internal set; }
    public int GastoNaRede { get; internal set; }
    public bool TemEnergia { get; internal set; }

    /// <summary>Se algum aparelho com energia está avisando algo nesta rede de dados.</summary>
    public bool RecebeSinal { get; internal set; }
}

/// <summary>
/// Calcula quem está ligado a quem. Não depende do jogo, para poder ser testada fora dele.
/// Fios e aparelhos se conectam aos quatro vizinhos; energia e dados são redes separadas.
/// </summary>
public static class Rede
{
    private static readonly (int X, int Y)[] Vizinhos = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    public static void Calcular(IReadOnlyDictionary<(int X, int Y), Fio> fios, IReadOnlyCollection<Aparelho> aparelhos)
    {
        foreach (List<Aparelho> grupo in Agrupar(fios, aparelhos, Fio.Energia))
        {
            int gerado = grupo.Sum(p => p.Gera), gasto = grupo.Sum(p => p.Gasta);
            foreach (Aparelho aparelho in grupo)
            {
                aparelho.GeradoNaRede = gerado;
                aparelho.GastoNaRede = gasto;
                // Se falta energia, a rede inteira cai.
                aparelho.TemEnergia = gerado > 0 && gerado >= gasto;
            }
        }

        foreach (List<Aparelho> grupo in Agrupar(fios, aparelhos, Fio.Dados))
        {
            bool sinal = grupo.Any(p => p.TemSinal && p.TemEnergia);
            foreach (Aparelho aparelho in grupo)
                aparelho.RecebeSinal = sinal;
        }
    }

    private static IEnumerable<List<Aparelho>> Agrupar(IReadOnlyDictionary<(int X, int Y), Fio> fios, IReadOnlyCollection<Aparelho> aparelhos, Fio tipo)
    {
        Dictionary<(int X, int Y), Aparelho> porLugar = aparelhos.ToDictionary(p => (p.X, p.Y));
        var vistos = new HashSet<(int X, int Y)>();

        foreach (Aparelho inicio in aparelhos)
        {
            if (!vistos.Add((inicio.X, inicio.Y)))
                continue;

            var grupo = new List<Aparelho>();
            var fila = new Queue<(int X, int Y)>();
            fila.Enqueue((inicio.X, inicio.Y));
            while (fila.TryDequeue(out var lugar))
            {
                if (porLugar.TryGetValue(lugar, out Aparelho? aparelho))
                    grupo.Add(aparelho);

                foreach (var passo in Vizinhos)
                {
                    var vizinho = (lugar.X + passo.X, lugar.Y + passo.Y);
                    bool conduz = porLugar.ContainsKey(vizinho) || (fios.TryGetValue(vizinho, out Fio fio) && fio.HasFlag(tipo));
                    if (conduz && vistos.Add(vizinho))
                        fila.Enqueue(vizinho);
                }
            }
            yield return grupo;
        }
    }
}
