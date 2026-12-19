#if DEBUG
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace Fazenda40;

/// <summary>
/// Teste de desenvolvimento, ligado pelas variáveis FAZENDA40_AUTOTESTE (pasta das fotos) e FAZENDA40_SAVE
/// (save a carregar). Monta uma rede na fazenda, confere os estados e fecha o jogo sem salvar.
/// </summary>
internal sealed class AutoTeste
{
    private readonly IMonitor Monitor;
    private readonly string Pasta, Save;
    private readonly Action<bool> MostrarFios;
    private bool Carregou;
    private int Quadros;
    private string? Foto;
    private Vector2 Base;

    public static void IniciarSePedido(IModHelper helper, IMonitor monitor, Action<bool> mostrarFios)
    {
        if (Environment.GetEnvironmentVariable("FAZENDA40_AUTOTESTE") is { Length: > 0 } pasta && Environment.GetEnvironmentVariable("FAZENDA40_SAVE") is { Length: > 0 } save)
        {
            var teste = new AutoTeste(monitor, pasta, save, mostrarFios);
            helper.Events.GameLoop.UpdateTicked += teste.Atualizar;
            helper.Events.Display.Rendered += teste.Fotografar;
        }
    }

    private AutoTeste(IMonitor monitor, string pasta, string save, Action<bool> mostrarFios)
    {
        (this.Monitor, this.Pasta, this.Save, this.MostrarFios) = (monitor, pasta, save, mostrarFios);
    }

    private void Atualizar(object? sender, UpdateTickedEventArgs e)
    {
        try
        {
            this.Passo(e);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"AUTOTESTE falhou: {ex}", LogLevel.Error);
            Game1.game1.Exit();
        }
    }

    private void Passo(UpdateTickedEventArgs e)
    {
        if (!this.Carregou)
        {
            if (e.Ticks > 240)
            {
                this.Carregou = true;
                SaveGame.Load(this.Save);
                Game1.exitActiveMenu();
            }
            return;
        }
        if (!Context.IsWorldReady)
            return;

        GameLocation fazenda = Game1.getFarm();
        switch (++this.Quadros)
        {
            case 30:
                Point porta = Game1.getFarm().GetMainFarmHouseEntry();
                this.Base = new Vector2(porta.X - 4, porta.Y + 5);
                Game1.warpFarmer("Farm", porta.X, porta.Y + 8, 0);
                break;

            case 150:
                for (int x = -2; x <= 11; x++)
                {
                    for (int y = -2; y <= 4; y++)
                    {
                        fazenda.objects.Remove(this.Base + new Vector2(x, y));
                        fazenda.terrainFeatures.Remove(this.Base + new Vector2(x, y));
                    }
                }
                this.Colocar(Itens.Painel, 0);
                this.Colocar(Itens.SensorSolo, 4);
                this.Colocar(Itens.Lampada, 8);
                foreach (int x in new[] { 1, 2, 3, 5, 6, 7 })
                {
                    Fiacao.Colocar(fazenda, (this.Base + new Vector2(x, 0)).ToPoint(), Fio.Energia);
                    Fiacao.Colocar(fazenda, (this.Base + new Vector2(x, 0)).ToPoint(), Fio.Dados);
                }
                for (int x = 3; x <= 5; x++)
                {
                    Vector2 onde = this.Base + new Vector2(x, 2);
                    fazenda.terrainFeatures[onde] = new HoeDirt(0, new Crop("472", (int)onde.X, (int)onde.Y, fazenda));
                }
                Game1.timeOfDay = 900;
                break;

            case 200:
                this.Conferir("planta seca acende a lâmpada", true);
                this.Foto = "1-seco";
                break;

            case 210:
                this.MostrarFios(true);
                break;

            case 220:
                this.Foto = "2-fios";
                break;

            case 230:
                this.MostrarFios(false);
                this.MolharTudo(HoeDirt.watered);
                break;

            case 280:
                this.Conferir("planta regada apaga a lâmpada", false);
                this.MolharTudo(HoeDirt.dry);
                Fiacao.Retirar(fazenda, (this.Base + new Vector2(6, 0)).ToPoint(), Fio.Dados);
                break;

            case 330:
                this.Conferir("cabo de dados cortado deixa a lâmpada apagada", false);
                Fiacao.Colocar(fazenda, (this.Base + new Vector2(6, 0)).ToPoint(), Fio.Dados);
                break;

            case 380:
                this.Conferir("cabo refeito acende de novo", true);
                Game1.timeOfDay = 2200;
                break;

            case 430:
                this.Conferir("à noite fica sem energia", false);
                foreach (string id in new[] { Itens.Placa, Itens.FioEnergia, Itens.CaboDados, Itens.Painel, Itens.SensorSolo, Itens.Lampada })
                {
                    var receita = new CraftingRecipe(id, false);
                    this.Monitor.Log($"AUTOTESTE receita {receita.DisplayName} x{receita.numberProducedPerCraft}: {string.Join(", ", receita.recipeList.Select(p => $"{p.Value}x {receita.getNameFromIndex(p.Key)}"))} -> {receita.createItem().DisplayName}", LogLevel.Info);
                }
                this.Monitor.Log("AUTOTESTE fim", LogLevel.Info);
                Game1.game1.Exit();
                break;
        }
    }

    private void MolharTudo(int estado)
    {
        foreach (HoeDirt terra in Game1.getFarm().terrainFeatures.Values.OfType<HoeDirt>())
            terra.state.Value = estado;
    }

    private void Colocar(string id, int x)
    {
        Vector2 onde = this.Base + new Vector2(x, 0);
        var objeto = (StardewValley.Object)ItemRegistry.Create("(BC)" + id);
        bool colocou = objeto.placementAction(Game1.getFarm(), (int)onde.X * 64, (int)onde.Y * 64, Game1.player);
        this.Monitor.Log($"AUTOTESTE colocar {objeto.DisplayName}: {colocou}", LogLevel.Info);
    }

    private void Conferir(string nome, bool acesa)
    {
        Game1.getFarm().objects.TryGetValue(this.Base + new Vector2(8, 0), out StardewValley.Object? lampada);
        bool certo = lampada?.showNextIndex.Value == acesa;
        this.Monitor.Log($"AUTOTESTE {(certo ? "ok" : "FALHA")}: {nome} (chuva={Game1.getFarm().IsRainingHere()})", certo ? LogLevel.Info : LogLevel.Error);
    }

    private void Fotografar(object? sender, RenderedEventArgs e)
    {
        if (this.Foto is null)
            return;

        e.SpriteBatch.End();
        GraphicsDevice gd = Game1.graphics.GraphicsDevice;
        RenderTargetBinding[] alvos = gd.GetRenderTargets();
        int w = gd.PresentationParameters.BackBufferWidth, h = gd.PresentationParameters.BackBufferHeight;
        Color[] pixels;
        if (alvos.Length > 0 && alvos[0].RenderTarget is RenderTarget2D alvo)
        {
            (w, h) = (alvo.Width, alvo.Height);
            pixels = new Color[w * h];
            gd.SetRenderTarget(null);
            alvo.GetData(pixels);
            gd.SetRenderTargets(alvos);
        }
        else
        {
            pixels = new Color[w * h];
            gd.GetBackBufferData(pixels);
        }
        using (var textura = new Texture2D(gd, w, h))
        {
            textura.SetData(pixels);
            using var arquivo = File.Create(Path.Combine(this.Pasta, $"fazenda-{this.Foto}.png"));
            textura.SaveAsPng(arquivo, w, h);
        }
        this.Foto = null;
        e.SpriteBatch.Begin();
    }
}
#endif
