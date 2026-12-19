using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Objects;

namespace Fazenda40;

/// <summary>Adiciona os itens, as receitas e as imagens ao jogo.</summary>
internal sealed class Itens
{
    private const string Prefixo = "ranie.Fazenda40_";
    public const string Placa = Prefixo + "Placa", FioEnergia = Prefixo + "FioEnergia", CaboDados = Prefixo + "CaboDados";
    public const string Painel = Prefixo + "Painel", SensorSolo = Prefixo + "SensorSolo", Lampada = Prefixo + "Lampada";

    private const string ImagemPecas = "Mods/ranie.Fazenda40/Pecas", ImagemAparelhos = "Mods/ranie.Fazenda40/Aparelhos";
    private const int NivelDeCultivo = 6;

    /// <summary>Ingredientes, quantidade produzida e se o resultado é um aparelho.</summary>
    private static readonly Dictionary<string, (string Ingredientes, int Quantidade, bool Aparelho)> Receitas = new()
    {
        [Placa] = ("336 1 338 2", 1, false),
        [FioEnergia] = ("334 1", 10, false),
        [CaboDados] = ("335 1 338 1", 10, false),
        [Painel] = ("338 5 335 2 334 1", 1, true),
        [SensorSolo] = ($"{Placa} 1 334 1", 1, true),
        [Lampada] = ($"{Placa} 1 82 1", 1, true)
    };

    private readonly ITranslationHelper Textos;

    public Itens(IModHelper helper)
    {
        this.Textos = helper.Translation;
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.Content.LocaleChanged += (_, _) =>
        {
            helper.GameContent.InvalidateCache("Data/Objects");
            helper.GameContent.InvalidateCache("Data/BigCraftables");
        };
        helper.Events.GameLoop.DayStarted += (_, _) => EnsinarReceitas();
    }

    public static Fio TipoDeFio(Item? item)
    {
        return item?.QualifiedItemId switch
        {
            "(O)" + FioEnergia => Fio.Energia,
            "(O)" + CaboDados => Fio.Dados,
            _ => Fio.Nenhum
        };
    }

    /// <summary>Quem já passou do nível não recebe a receita ao subir, então ela é ensinada aqui.</summary>
    private static void EnsinarReceitas()
    {
        if (Game1.player.FarmingLevel < NivelDeCultivo)
            return;
        foreach (string id in Receitas.Keys)
            Game1.player.craftingRecipes.TryAdd(id, 0);
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(ImagemPecas))
            e.LoadFromModFile<Texture2D>("assets/pecas.png", AssetLoadPriority.Medium);
        else if (e.NameWithoutLocale.IsEquivalentTo(ImagemAparelhos))
            e.LoadFromModFile<Texture2D>("assets/aparelhos.png", AssetLoadPriority.Medium);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset =>
            {
                var dados = asset.AsDictionary<string, ObjectData>().Data;
                dados[Placa] = this.CriarPeca(Placa, "placa", 0, 350);
                dados[FioEnergia] = this.CriarPeca(FioEnergia, "fio-energia", 1, 5);
                dados[CaboDados] = this.CriarPeca(CaboDados, "cabo-dados", 2, 15);
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/BigCraftables"))
            e.Edit(asset =>
            {
                var dados = asset.AsDictionary<string, BigCraftableData>().Data;
                dados[Painel] = this.CriarAparelho(Painel, "painel", 0);
                dados[SensorSolo] = this.CriarAparelho(SensorSolo, "sensor-solo", 2);
                dados[Lampada] = this.CriarAparelho(Lampada, "lampada", 4);
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(asset =>
            {
                var dados = asset.AsDictionary<string, string>().Data;
                foreach (var (id, r) in Receitas)
                    dados[id] = $"{r.Ingredientes}/Home/{id} {r.Quantidade}/{(r.Aparelho ? "true" : "false")}/s Farming {NivelDeCultivo}/";
            });
    }

    private ObjectData CriarPeca(string id, string texto, int imagem, int preco)
    {
        return new ObjectData
        {
            Name = id,
            DisplayName = this.Textos.Get($"item.{texto}.nome"),
            Description = this.Textos.Get($"item.{texto}.descricao"),
            Type = "Basic",
            Category = StardewValley.Object.buildingResources,
            Price = preco,
            Texture = ImagemPecas,
            SpriteIndex = imagem,
            ContextTags = new List<string> { "not_placeable" }
        };
    }

    private BigCraftableData CriarAparelho(string id, string texto, int imagem)
    {
        return new BigCraftableData
        {
            Name = id,
            DisplayName = this.Textos.Get($"item.{texto}.nome"),
            Description = this.Textos.Get($"item.{texto}.descricao"),
            Price = 0,
            Texture = ImagemAparelhos,
            SpriteIndex = imagem
        };
    }
}
