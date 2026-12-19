// Confere a lógica das redes sem abrir o jogo.
using Fazenda40;

int falhas = 0;
void Conferir(string nome, bool certo)
{
    Console.WriteLine($"{(certo ? "ok   " : "FALHA")} {nome}");
    if (!certo) falhas++;
}

// Painel em (0,0), sensor em (4,0) e lâmpada em (8,0), com fios entre eles.
Aparelho Painel(int gera = 3) => new(0, 0, gera: gera);
Aparelho Sensor(bool seco = true) => new(4, 0, gasta: 1, temSinal: seco);
Aparelho Lampada() => new(8, 0, gasta: 1);
Dictionary<(int X, int Y), Fio> Fios(Fio tipo, params int[] xs) => xs.ToDictionary(x => (x, 0), _ => tipo);
const Fio Ambos = Fio.Energia | Fio.Dados;
int[] tudo = { 1, 2, 3, 5, 6, 7 };

Aparelho p = Painel(), s = Sensor(), l = Lampada();
Rede.Calcular(Fios(Ambos, tudo), new[] { p, s, l });
Conferir("ligado: todos com energia e a lâmpada recebe o aviso", s.TemEnergia && l.TemEnergia && l.RecebeSinal);
Conferir("soma da rede é 3 gerados e 2 gastos", p.GeradoNaRede == 3 && p.GastoNaRede == 2);

(p, s, l) = (Painel(), Sensor(seco: false), Lampada());
Rede.Calcular(Fios(Ambos, tudo), new[] { p, s, l });
Conferir("terra molhada: sem aviso", l.TemEnergia && !l.RecebeSinal);

(p, s, l) = (Painel(), Sensor(), Lampada());
Rede.Calcular(Fios(Fio.Energia, tudo), new[] { p, s, l });
Conferir("só fio elétrico: energia sim, aviso não", l.TemEnergia && !l.RecebeSinal);

(p, s, l) = (Painel(), Sensor(), Lampada());
Rede.Calcular(Fios(Fio.Dados, tudo), new[] { p, s, l });
Conferir("só cabo de dados: sem energia e sem aviso", !l.TemEnergia && !l.RecebeSinal);

(p, s, l) = (Painel(gera: 1), Sensor(), Lampada());
Rede.Calcular(Fios(Ambos, tudo), new[] { p, s, l });
Conferir("falta energia: a rede inteira cai", !s.TemEnergia && !l.TemEnergia && !l.RecebeSinal);

(p, s, l) = (Painel(gera: 0), Sensor(), Lampada());
Rede.Calcular(Fios(Ambos, tudo), new[] { p, s, l });
Conferir("noite: nada funciona", !p.TemEnergia && !l.TemEnergia);

(p, s, l) = (Painel(), Sensor(), Lampada());
Rede.Calcular(Fios(Ambos, 1, 2, 3, 5, 7), new[] { p, s, l });
Conferir("fio cortado: sensor liga, lâmpada não", s.TemEnergia && !l.TemEnergia && !l.RecebeSinal);

var a = new Aparelho(0, 0, gera: 3);
var b = new Aparelho(1, 1, gasta: 1);
Rede.Calcular(new Dictionary<(int, int), Fio>(), new[] { a, b });
Conferir("diagonal não conecta", !b.TemEnergia);

Console.WriteLine(falhas == 0 ? "Tudo certo." : $"{falhas} falha(s).");
return falhas;
