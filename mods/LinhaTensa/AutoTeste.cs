#if DEBUG
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace LinhaTensa;

/// <summary>
/// Teste de desenvolvimento: com a variável LINHATENSA_AUTOTESTE apontando para uma pasta, abre a pescaria
/// na tela de título, salva fotos da tela nessa pasta e fecha o jogo. Não mexe em nenhum save.
/// </summary>
internal sealed class AutoTeste
{
    private readonly IMonitor Monitor;
    private readonly string Pasta;
    private BobberBar? Barra;
    private bool JogaBem = true;
    private int Quadros;
    private string? Foto;

    public static void IniciarSePedido(IModHelper helper, IMonitor monitor)
    {
        if (Environment.GetEnvironmentVariable("LINHATENSA_AUTOTESTE") is { Length: > 0 } pasta)
        {
            var teste = new AutoTeste(monitor, pasta);
            helper.Events.GameLoop.UpdateTicked += teste.Atualizar;
            helper.Events.Display.Rendered += teste.Fotografar;
            helper.Events.Input.MouseWheelScrolled += (_, e) => monitor.Log($"AUTOTESTE entrada real: roda {e.Delta}", LogLevel.Info);
            helper.Events.Input.ButtonPressed += (_, e) => monitor.Log($"AUTOTESTE entrada real: {e.Button}", LogLevel.Info);
        }
    }

    private AutoTeste(IMonitor monitor, string pasta)
    {
        this.Monitor = monitor;
        this.Pasta = pasta;
    }

    private void Atualizar(object? sender, UpdateTickedEventArgs e)
    {
        if (e.Ticks < 240)
            return;

        if (this.Barra is null)
        {
            this.Barra = NovaBarra();
            this.Quadros = 0;
            Game1.activeClickableMenu = this.Barra;
        }

        this.Quadros++;
        PescariaNoJogo pescaria = PescariaNoJogo.Obter(this.Barra, new ModConfig());
        Briga briga = pescaria.Briga;
        string nome = this.JogaBem ? "bem" : "mal";
        if (this.Quadros is 60 or 120)
            this.Foto = $"{nome}-{this.Quadros}";

        if (this.Quadros % 30 == 0)
            this.Monitor.Log($"AUTOTESTE {nome} {this.Quadros / 60f:0.0}s: tensão {briga.Tensao:0.00}, distância {briga.Distancia:0.0}/{briga.LinhaTotal:0.0}, carretilha {briga.Carretilha:0.0}, disparando {briga.Disparando}", LogLevel.Info);

        // Na vitória, para antes do fim da animação: entregar o peixe exige um save carregado.
        if (this.Barra.handledFishResult || this.Quadros > 1500)
        {
            this.Monitor.Log($"AUTOTESTE {nome}: {briga.Resultado} em {this.Quadros / 60f:0.0}s, distanceFromCatching={this.Barra.distanceFromCatching}, perfect={this.Barra.perfect}/{briga.Perfeita}, tesouro={this.Barra.treasureCaught}, fadeOut={this.Barra.fadeOut}", LogLevel.Info);
            this.Barra = null;
            if (this.JogaBem)
                this.JogaBem = false;
            else
            {
                this.Monitor.Log("AUTOTESTE fim", LogLevel.Info);
                Game1.game1.Exit();
            }
            return;
        }

        if (!this.JogaBem)
            pescaria.Girar(0.25f);
        else if (briga.Tensao > 0.7f)
            pescaria.Girar(-0.15f);
        else if (!briga.Disparando)
            pescaria.Girar(0.2f);
    }

    /// <summary>Cria o minigame sem passar pelo construtor, que depende de um save carregado.</summary>
    private static BobberBar NovaBarra()
    {
        var barra = (BobberBar)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(BobberBar));
        barra.whichFish = "136";
        barra.difficulty = 50;
        barra.bobberBarHeight = 128;
        barra.scale = 1f;
        barra.treasure = true;
        barra.perfect = true;
        barra.bobbers = new List<string>();
        barra.distanceFromCatching = 0.3f;
        return barra;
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
            using var arquivo = File.Create(Path.Combine(this.Pasta, this.Foto + ".png"));
            textura.SaveAsPng(arquivo, w, h);
        }
        this.Monitor.Log($"AUTOTESTE foto {this.Foto} {w}x{h}", LogLevel.Info);
        this.Foto = null;
        e.SpriteBatch.Begin();
    }
}
#endif
