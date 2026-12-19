using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace Fazenda40;

/// <summary>Lê os aparelhos colocados no mundo, calcula as redes e mostra o resultado neles.</summary>
internal static class Aparelhos
{
    public const int EnergiaNoSol = 3, EnergiaNaChuva = 1;

    /// <summary>O sensor olha um quadrado de 9×9 com ele no centro.</summary>
    public const int AlcanceDoSensor = 4;

    public static Dictionary<Vector2, Aparelho> Calcular(GameLocation lugar)
    {
        var aparelhos = new Dictionary<Vector2, Aparelho>();
        foreach (var (onde, objeto) in lugar.objects.Pairs)
        {
            (int x, int y) = ((int)onde.X, (int)onde.Y);
            Aparelho? aparelho = objeto.QualifiedItemId switch
            {
                "(BC)" + Itens.Painel => new Aparelho(x, y, gera: GeracaoSolar(lugar)),
                "(BC)" + Itens.SensorSolo => new Aparelho(x, y, gasta: 1, temSinal: TemPlantaComSede(lugar, x, y)),
                "(BC)" + Itens.Lampada => new Aparelho(x, y, gasta: 1),
                _ => null
            };
            if (aparelho is not null)
                aparelhos[onde] = aparelho;
        }

        if (aparelhos.Count > 0)
            Rede.Calcular(Fiacao.Ler(lugar), aparelhos.Values);
        return aparelhos;
    }

    /// <summary>Troca a imagem dos aparelhos conforme o estado.</summary>
    public static void MostrarEstado(GameLocation lugar)
    {
        foreach (var (onde, aparelho) in Calcular(lugar))
        {
            SObject objeto = lugar.objects[onde];
            bool ativo = objeto.QualifiedItemId switch
            {
                "(BC)" + Itens.Painel => aparelho.Gera > 0,
                "(BC)" + Itens.SensorSolo => aparelho.TemEnergia && aparelho.TemSinal,
                _ => aparelho.TemEnergia && aparelho.RecebeSinal
            };
            if (objeto.showNextIndex.Value != ativo)
                objeto.showNextIndex.Value = ativo;
        }
    }

    private static int GeracaoSolar(GameLocation lugar)
    {
        if (!lugar.IsOutdoors || Game1.timeOfDay >= Game1.getTrulyDarkTime(lugar))
            return 0;
        return lugar.IsRainingHere() ? EnergiaNaChuva : EnergiaNoSol;
    }

    private static bool TemPlantaComSede(GameLocation lugar, int x, int y)
    {
        for (int i = x - AlcanceDoSensor; i <= x + AlcanceDoSensor; i++)
        {
            for (int j = y - AlcanceDoSensor; j <= y + AlcanceDoSensor; j++)
            {
                var onde = new Vector2(i, j);
                HoeDirt? terra = null;
                if (lugar.terrainFeatures.TryGetValue(onde, out TerrainFeature feicao))
                    terra = feicao as HoeDirt;
                if (terra is null && lugar.objects.TryGetValue(onde, out SObject objeto) && objeto is IndoorPot vaso)
                    terra = vaso.hoeDirt.Value;
                if (terra is not null && terra.needsWatering() && !terra.isWatered())
                    return true;
            }
        }
        return false;
    }
}
