using Microsoft.Xna.Framework;
using StardewValley;

namespace Fazenda40;

/// <summary>Os fios enterrados de um lugar. Ficam nos dados do próprio lugar, então vão junto no save e no multiplayer.</summary>
internal static class Fiacao
{
    private const string Chave = "ranie.Fazenda40/Fios";

    public static Dictionary<(int X, int Y), Fio> Ler(GameLocation lugar)
    {
        var fios = new Dictionary<(int X, int Y), Fio>();
        if (!lugar.modData.TryGetValue(Chave, out string texto))
            return fios;

        foreach (string parte in texto.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] n = parte.Split(',');
            if (n.Length == 3 && int.TryParse(n[0], out int x) && int.TryParse(n[1], out int y) && int.TryParse(n[2], out int fio))
                fios[(x, y)] = (Fio)fio;
        }
        return fios;
    }

    /// <returns>Se algo mudou.</returns>
    public static bool Colocar(GameLocation lugar, Point onde, Fio tipo)
    {
        var fios = Ler(lugar);
        Fio atual = fios.GetValueOrDefault((onde.X, onde.Y));
        if (atual.HasFlag(tipo))
            return false;

        fios[(onde.X, onde.Y)] = atual | tipo;
        Salvar(lugar, fios);
        return true;
    }

    /// <returns>Se algo mudou.</returns>
    public static bool Retirar(GameLocation lugar, Point onde, Fio tipo)
    {
        var fios = Ler(lugar);
        Fio atual = fios.GetValueOrDefault((onde.X, onde.Y));
        if (!atual.HasFlag(tipo))
            return false;

        atual &= ~tipo;
        if (atual == Fio.Nenhum)
            fios.Remove((onde.X, onde.Y));
        else
            fios[(onde.X, onde.Y)] = atual;
        Salvar(lugar, fios);
        return true;
    }

    private static void Salvar(GameLocation lugar, Dictionary<(int X, int Y), Fio> fios)
    {
        if (fios.Count == 0)
            lugar.modData.Remove(Chave);
        else
            lugar.modData[Chave] = string.Join(';', fios.Select(p => $"{p.Key.X},{p.Key.Y},{(int)p.Value}"));
    }
}
