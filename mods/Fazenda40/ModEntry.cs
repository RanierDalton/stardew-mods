using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace Fazenda40;

/// <summary>Ponto de entrada do mod.</summary>
public sealed class ModEntry : Mod
{
    /// <summary>Distância, em quadrados, em que dá para mexer nos fios.</summary>
    private const int Alcance = 6;

    private static readonly Color CorEnergia = new(255, 150, 40), CorDados = new(70, 190, 255);

    private ModConfig Config = new();
    private readonly PerScreen<bool> FiosVisiveis = new();

    /// <summary>O botão que está segurando para puxar vários fios, e se ele coloca ou retira.</summary>
    private readonly PerScreen<(SButton Botao, bool Coloca)?> Puxando = new();

    /// <summary>O estado das redes do lugar atual, para desenhar.</summary>
    private readonly PerScreen<Dictionary<Vector2, Aparelho>> Estado = new(() => new());

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        _ = new Itens(helper);

        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.Display.RenderedWorld += this.OnRenderedWorld;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
#if DEBUG
        helper.ConsoleCommands.Add("fazenda_teste", "Entrega os itens do Fazenda 4.0 para testar.", (_, _) => EntregarItens(this.Monitor));
        AutoTeste.IniciarSePedido(helper, this.Monitor, visivel => this.FiosVisiveis.Value = visivel);
#endif
    }

    private bool MostraFios => this.FiosVisiveis.Value || Itens.TipoDeFio(Game1.player.CurrentItem) != Fio.Nenhum;

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (e.IsMultipleOf(30))
        {
            // Só o dono da fazenda altera os aparelhos; os outros jogadores recebem pelo multiplayer.
            if (Context.IsMainPlayer)
            {
                foreach (GameLocation lugar in Game1.getOnlineFarmers().Select(p => p.currentLocation).Where(p => p is not null).Distinct())
                    Aparelhos.MostrarEstado(lugar);
            }
            if (Game1.currentLocation is not null)
                this.Estado.Value = Aparelhos.Calcular(Game1.currentLocation);
        }

        if (this.Puxando.Value is var (botao, coloca))
        {
            Fio tipo = Itens.TipoDeFio(Game1.player.CurrentItem);
            if (tipo == Fio.Nenhum || !Context.IsPlayerFree || !this.Helper.Input.IsDown(botao))
                this.Puxando.Value = null;
            else
                this.MexerNoFio(tipo, coloca);
        }
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (Context.IsPlayerFree && this.Config.MostrarFios.JustPressed())
            this.FiosVisiveis.Value = !this.FiosVisiveis.Value;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        bool coloca = e.Button.IsUseToolButton();
        if (!Context.IsPlayerFree || (!coloca && !e.Button.IsActionButton()))
            return;

        Fio tipo = Itens.TipoDeFio(Game1.player.CurrentItem);
        bool naBarra = Game1.onScreenMenus.OfType<Toolbar>().Any(p => p.isWithinBounds(Game1.getMouseX(true), Game1.getMouseY(true)));
        if (tipo == Fio.Nenhum || naBarra)
            return;

        this.Helper.Input.Suppress(e.Button);
        this.Puxando.Value = (e.Button, coloca);
        this.MexerNoFio(tipo, coloca);
    }

    private void MexerNoFio(Fio tipo, bool coloca)
    {
        Vector2 onde = this.Helper.Input.GetCursorPosition().Tile;
        GameLocation lugar = Game1.currentLocation;
        if (Vector2.Distance(onde, Game1.player.Tile) > Alcance || !lugar.isTileOnMap(onde))
            return;

        Item item = Game1.player.CurrentItem;
        if (coloca && Fiacao.Colocar(lugar, onde.ToPoint(), tipo))
        {
            Game1.player.Items.ReduceId(item.QualifiedItemId, 1);
            Game1.playSound("dirtyHit");
        }
        else if (!coloca && Fiacao.Retirar(lugar, onde.ToPoint(), tipo))
        {
            Item devolvido = ItemRegistry.Create(item.QualifiedItemId);
            if (Game1.player.addItemToInventory(devolvido) is Item sobra)
                Game1.createItemDebris(sobra, Game1.player.getStandingPosition(), Game1.player.FacingDirection, lugar);
            Game1.playSound("dwop");
        }
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.eventUp || !this.MostraFios)
            return;

        SpriteBatch b = e.SpriteBatch;
        var fios = Fiacao.Ler(Game1.currentLocation);
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, Game1.viewport.Width, Game1.viewport.Height), Color.Black * 0.3f);

        this.DesenharRede(b, fios, Fio.Energia, CorEnergia, -7);
        this.DesenharRede(b, fios, Fio.Dados, CorDados, 7);

        foreach (var (onde, aparelho) in this.Estado.Value)
        {
            Vector2 p = Game1.GlobalToLocal(Game1.viewport, onde * 64f);
            Color cor = aparelho.TemEnergia ? Color.LimeGreen : Color.Red;
            b.Draw(Game1.staminaRect, new Rectangle((int)p.X + 22, (int)p.Y + 22, 20, 20), Color.Black);
            b.Draw(Game1.staminaRect, new Rectangle((int)p.X + 25, (int)p.Y + 25, 14, 14), cor);
        }
    }

    /// <summary>Cada rede tem um pequeno desvio do centro, para as duas aparecerem no mesmo quadrado.</summary>
    private void DesenharRede(SpriteBatch b, Dictionary<(int X, int Y), Fio> fios, Fio tipo, Color cor, int desvio)
    {
        bool Conduz(int x, int y) => (fios.TryGetValue((x, y), out Fio f) && f.HasFlag(tipo)) || this.Estado.Value.ContainsKey(new Vector2(x, y));
        void Traco(int x, int y, int largura, int altura) => b.Draw(Game1.staminaRect, new Rectangle(x, y, largura, altura), cor);

        const int l = 8;
        foreach (var ((x, y), fio) in fios)
        {
            if (!fio.HasFlag(tipo))
                continue;

            Vector2 p = Game1.GlobalToLocal(Game1.viewport, new Vector2(x, y) * 64f);
            (int px, int py) = ((int)p.X, (int)p.Y);
            (int cx, int cy) = (px + 32 + desvio, py + 32 + desvio);
            if (Conduz(x + 1, y)) Traco(cx, cy - l / 2, px + 64 - cx, l);
            if (Conduz(x - 1, y)) Traco(px, cy - l / 2, cx - px, l);
            if (Conduz(x, y + 1)) Traco(cx - l / 2, cy, l, py + 64 - cy);
            if (Conduz(x, y - 1)) Traco(cx - l / 2, py, l, cy - py);
            Traco(cx - 6, cy - 6, 12, 12);
        }
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsPlayerFree || !this.MostraFios)
            return;

        // O aparelho tem dois quadrados de altura: aceita apontar para os dois.
        Vector2 cursor = this.Helper.Input.GetCursorPosition().Tile;
        if (!this.Estado.Value.TryGetValue(cursor, out Aparelho? aparelho) && !this.Estado.Value.TryGetValue(cursor + new Vector2(0, 1), out aparelho))
            return;

        var t = this.Helper.Translation;
        var linhas = new List<string>
        {
            t.Get("rede.energia", new { gerado = aparelho.GeradoNaRede, gasto = aparelho.GastoNaRede }),
            t.Get(aparelho.TemEnergia ? "rede.ligado" : aparelho.GeradoNaRede == 0 ? "rede.sem-fonte" : "rede.falta")
        };
        if (aparelho.TemEnergia)
            linhas.Add(t.Get(aparelho.RecebeSinal ? "rede.com-aviso" : "rede.sem-aviso"));
        IClickableMenu.drawHoverText(e.SpriteBatch, string.Join("\n", linhas), Game1.smallFont);
    }

#if DEBUG
    private static void EntregarItens(IMonitor monitor)
    {
        if (!Context.IsWorldReady)
        {
            monitor.Log("Carregue um save primeiro.", LogLevel.Info);
            return;
        }

        (string Id, int Quantidade)[] itens =
        {
            ("(BC)" + Itens.Painel, 2), ("(BC)" + Itens.SensorSolo, 2), ("(BC)" + Itens.Lampada, 2),
            ("(O)" + Itens.FioEnergia, 50), ("(O)" + Itens.CaboDados, 50)
        };
        foreach (var (id, quantidade) in itens)
        {
            if (Game1.player.addItemToInventory(ItemRegistry.Create(id, quantidade)) is Item sobra)
                Game1.createItemDebris(sobra, Game1.player.getStandingPosition(), 2, Game1.currentLocation);
        }
        monitor.Log("Itens entregues. O que não coube na mochila caiu no chão.", LogLevel.Info);
    }
#endif
}
