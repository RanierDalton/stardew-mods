// Joga milhares de pescarias com jogadores simulados para conferir o equilíbrio.
using LinhaTensa;

const float Dt = 1f / 60f;
const int Partidas = 1500;

// Cada jogador reage com atraso, às vezes se distrai (repete a última ação por um tempo) e usa a vara ou não.
var jogadores = new (string Nome, float Reacao, float Distracao, Func<Visao, (float Giros, float Vara)> Decidir)[]
{
    ("experiente", 0.25f, 0.10f, v => (v.Tensao > 0.75f ? -10 : v.Disparando ? 0 : 14, -v.Lado)),
    ("exper. sem vara", 0.25f, 0.10f, v => (v.Tensao > 0.75f ? -10 : v.Disparando ? 0 : 14, 0)),
    ("mediano", 0.40f, 0.25f, v => (v.Tensao > 0.8f ? -8 : v.Disparando ? 0 : 12, -v.Lado * 0.7f)),
    ("iniciante", 0.55f, 0.40f, v => (v.Tensao > 0.8f ? -8 : v.Tensao > 0.6f ? 0 : 12, 0)),
    ("só puxa", 0f, 0f, _ => (14, 0)),
    ("parado", 0f, 0f, _ => (0, 0)),
};
var peixes = new (string Nome, float Dif, Temperamento T, int Barra)[]
{
    ("carpa (15), nv 0", 15, Temperamento.Misto, 96),
    ("sardinha (30), nv 2", 30, Temperamento.Arisco, 112),
    ("sardinha (30), nv 5", 30, Temperamento.Arisco, 136),
    ("robalo (50), nv 4", 50, Temperamento.Misto, 128),
    ("baiacu (80), nv 6", 80, Temperamento.Flutuante, 144),
    ("polvo (95), nv 10", 95, Temperamento.Mergulhador, 176),
    ("lendário (110), nv 10", 110, Temperamento.Misto, 176),
    ("lendário (110), nv 0", 110, Temperamento.Misto, 96),
};

Console.WriteLine($"{"peixe",-24}" + string.Concat(jogadores.Select(j => $"{j.Nome,-22}")));
foreach (var p in peixes)
{
    Console.Write($"{p.Nome,-24}");
    foreach (var j in jogadores)
    {
        int ganhou = 0, perfeitas = 0; float tempo = 0;
        for (int s = 0; s < Partidas; s++)
        {
            var b = new Briga(p.Dif, p.T, p.Barra, 1f, new Random(s));
            var fila = new Queue<Visao>();
            var erro = new Random(s + 100_000);
            (float Giros, float Vara) acao = default;
            float t = 0, distraido = 0;
            while (b.Resultado == Resultado.EmAndamento && t < 180)
            {
                fila.Enqueue(new Visao(b.Tensao, b.Disparando, b.Lado));
                var v = fila.Count > j.Reacao / Dt ? fila.Dequeue() : fila.Peek();
                distraido -= Dt;
                if (distraido <= 0)
                {
                    acao = j.Decidir(v);
                    if (erro.NextDouble() < j.Distracao * Dt)
                        distraido = 0.4f + (float)erro.NextDouble() * 0.8f;
                }
                b.Atualizar(Dt, acao.Giros * Dt, acao.Vara);
                t += Dt;
            }
            tempo += t;
            if (b.Resultado == Resultado.Pescado) { ganhou++; if (b.Perfeita) perfeitas++; }
        }
        Console.Write($"{100 * ganhou / Partidas,3}% ({100 * perfeitas / Partidas,3}%p) {tempo / Partidas,4:0}s   ");
    }
    Console.WriteLine();
}

internal readonly record struct Visao(float Tensao, bool Disparando, int Lado);
