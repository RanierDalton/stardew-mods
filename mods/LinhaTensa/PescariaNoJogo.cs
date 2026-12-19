using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace LinhaTensa;

/// <summary>Liga a <see cref="LinhaTensa.Briga"/> ao minigame do jogo: controles, sons, tela e resultado.</summary>
internal sealed class PescariaNoJogo
{
    /// <summary>Cliques de roda equivalentes a uma volta completa do analógico.</summary>
    private const float GirosPorVolta = 6f;

    /// <summary>Cliques de roda por segundo ao segurar a tecla.</summary>
    private const float GirosPorSegundoNaTecla = 10f;

    private const float SegundosParaTesouro = 5f;

    /// <summary>Uma pescaria por minigame aberto; some sozinha quando ele fecha.</summary>
    private static readonly ConditionalWeakTable<BobberBar, PescariaNoJogo> Pescarias = new();

    /// <summary>O aviso de pescaria perfeita, que é privado no jogo.</summary>
    private static readonly FieldInfo TextoBrilhante = AccessTools.Field(typeof(BobberBar), "sparkleText");

    private readonly BobberBar Barra;
    internal Briga Briga { get; }
    private float GirosPendentes;
    private float? AnguloAnterior;
    private float Vara;

    private PescariaNoJogo(BobberBar barra, ModConfig config)
    {
        this.Barra = barra;

        float multiplicador = Math.Clamp(config.Dificuldade, 0.1f, 3f);
        if (barra.beginnersRod)
            multiplicador *= 0.85f;
        this.Briga = new Briga(barra.difficulty, (Temperamento)barra.motionType, barra.bobberBarHeight, multiplicador, Game1.random);
    }

    public static PescariaNoJogo Obter(BobberBar barra, ModConfig config)
    {
        return Pescarias.GetValue(barra, b => new PescariaNoJogo(b, config));
    }

    public void Girar(float giros)
    {
        this.GirosPendentes += giros;
    }

    /// <returns>Se o minigame original deve rodar neste quadro, para concluir a pescaria.</returns>
    public bool Atualizar(GameTime time, ITranslationHelper textos)
    {
        float dt = Math.Min(0.05f, (float)time.ElapsedGameTime.TotalSeconds);
        this.LerControles(dt);

        bool disparavaAntes = this.Briga.Disparando;
        this.Briga.Atualizar(dt, this.GirosPendentes, this.Vara);
        this.GirosPendentes = 0f;

        Game1.player.CurrentTool?.tickUpdate(time, Game1.player);
        this.AtualizarEfeitos(disparavaAntes);

        if (this.Barra.treasure && !this.Barra.treasureCaught && this.Briga.SegundosFirme >= SegundosParaTesouro)
        {
            this.Barra.treasureCaught = true;
            Game1.playSound("newArtifact");
        }

        if (this.Briga.Resultado == Resultado.EmAndamento)
            return false;

        this.Concluir(textos);
        return true;
    }

    private void LerControles(float dt)
    {
        KeyboardState teclado = Game1.input.GetKeyboardState();
        GamePadState controle = Game1.input.GetGamePadState();

        if (Game1.isOneOfTheseKeysDown(teclado, Game1.options.moveDownButton))
            this.GirosPendentes += GirosPorSegundoNaTecla * dt;
        if (Game1.isOneOfTheseKeysDown(teclado, Game1.options.moveUpButton))
            this.GirosPendentes -= GirosPorSegundoNaTecla * dt;

        // Analógico direito: sentido horário recolhe, anti-horário dá linha.
        Vector2 direito = controle.ThumbSticks.Right;
        if (direito.Length() > 0.5f)
        {
            float angulo = MathF.Atan2(direito.Y, direito.X);
            if (this.AnguloAnterior is float anterior)
                this.GirosPendentes -= MathHelper.WrapAngle(angulo - anterior) / MathHelper.TwoPi * GirosPorVolta;
            this.AnguloAnterior = angulo;
        }
        else
            this.AnguloAnterior = null;

        float alvo = 0f;
        if (Game1.isOneOfTheseKeysDown(teclado, Game1.options.moveLeftButton) || controle.IsButtonDown(Buttons.DPadLeft))
            alvo -= 1f;
        if (Game1.isOneOfTheseKeysDown(teclado, Game1.options.moveRightButton) || controle.IsButtonDown(Buttons.DPadRight))
            alvo += 1f;
        if (Math.Abs(controle.ThumbSticks.Left.X) > 0.2f)
            alvo = controle.ThumbSticks.Left.X;
        this.Vara += (Math.Clamp(alvo, -1f, 1f) - this.Vara) * (1f - MathF.Exp(-12f * dt));
    }

    private void AtualizarEfeitos(bool disparavaAntes)
    {
        if (this.Briga.Disparando && !disparavaAntes)
            Game1.playSound("tinyWhip");

        Tocar(ref BobberBar.reelSound, "fastReel", this.Briga.Carretilha > 0.3f);
        Tocar(ref BobberBar.unReelSound, "slowReel", this.Briga.Disparando || this.Briga.Carretilha < -0.3f);

        if (this.Briga.Tensao >= Briga.TensaoPerigosa)
            Rumble.rumble(0.4f, 100f);
    }

    private static void Tocar(ref ICue som, string nome, bool ligado)
    {
        if (!ligado)
        {
            if (som?.IsPlaying == true)
                som.Stop(AudioStopOptions.Immediate);
        }
        else if (som is null || som.IsStopped || (!som.IsPlaying && !som.IsStopping))
            Game1.playSound(nome, out som);
    }

    /// <summary>Deixa o minigame original no estado de vitória ou derrota. Ele cuida de XP, qualidade, tesouro e animação.</summary>
    private void Concluir(ITranslationHelper textos)
    {
        BobberBar barra = this.Barra;
        barra.bobberSpeed = 0f;
        barra.bobberBarSpeed = 0f;

        if (this.Briga.Resultado == Resultado.Pescado)
        {
            barra.perfect = this.Briga.Perfeita;
            if (!barra.perfect && barra.challengeBaitFishes > 1)
                barra.challengeBaitFishes--;

            barra.bobberPosition = barra.bobberBarPos - 32f + barra.bobberBarHeight / 2f; // dentro da barra
            barra.distanceFromCatching = 1f;
            return;
        }

        barra.bobberBarPos = 0f;
        barra.bobberPosition = 500f; // fora da barra
        barra.distanceFromCatching = 0f;

        string motivo = this.Briga.Resultado switch
        {
            Resultado.LinhaArrebentou => "fim.arrebentou",
            Resultado.PeixeEscapou => "fim.escapou",
            _ => "fim.sem-linha"
        };
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox(textos.Get(motivo)));
    }

    public void Desenhar(SpriteBatch b, ITranslationHelper textos)
    {
        const int largura = 640, altura = 232, margem = 36;
        int x = (Game1.uiViewport.Width - largura) / 2;
        int y = Math.Max(16, Game1.uiViewport.Height / 2 - 420);

        if (this.Briga.Tensao >= Briga.TensaoPerigosa && !this.Barra.fadeOut)
        {
            x += Game1.random.Next(-3, 4);
            y += Game1.random.Next(-3, 4);
        }

        if (!this.Barra.fadeOut)
        {
            IClickableMenu.drawTextureBox(b, x, y, largura, altura, Color.White);
            int util = largura - margem * 2;
            this.DesenharLinha(b, x + margem, y + 60, util);
            this.DesenharTensao(b, x + margem, y + 108, util);
            Retangulo(b, x + margem, y + 144, util, 10, Color.Black * 0.25f);
            Retangulo(b, x + margem, y + 144, (int)(util * this.Briga.Folego), 10, Color.SteelBlue);
            this.DesenharDica(b, textos, x + margem, y + 166);
            if (this.Barra.treasure)
                this.DesenharTesouro(b, x + largura - margem - 40, y + 160);
        }

        (TextoBrilhante.GetValue(this.Barra) as SparklingText)?.draw(b, new Vector2(x + largura / 2 - 80, y + altura + 8));
    }

    /// <summary>A linha do jogador (esquerda) até o peixe, com a distância em escala.</summary>
    private void DesenharLinha(SpriteBatch b, int x, int y, int largura)
    {
        float fracao = Math.Clamp(this.Briga.Distancia / this.Briga.LinhaTotal, 0f, 1f);
        int peixeX = x + (int)((largura - 48) * fracao);

        Retangulo(b, x, y, largura, 2, Color.Black * 0.2f);
        Retangulo(b, x, y - 1, peixeX - x + 8, 4, this.CorDaTensao());

        var dados = ItemRegistry.GetDataOrErrorItem(this.Barra.whichFish);
        Vector2 tremor = this.Briga.Disparando ? new Vector2(Game1.random.Next(-3, 4), Game1.random.Next(-3, 4)) : Vector2.Zero;
        b.Draw(dados.GetTexture(), new Vector2(peixeX, y - 24) + tremor, dados.GetSourceRect(), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 1f);
    }

    private void DesenharTensao(SpriteBatch b, int x, int y, int largura)
    {
        int folga = (int)(largura * Briga.TensaoFrouxa), perigo = (int)(largura * Briga.TensaoPerigosa);
        Retangulo(b, x, y, largura, 26, Color.SeaGreen * 0.45f);
        Retangulo(b, x, y, folga, 26, Color.SlateGray * 0.8f);
        Retangulo(b, x + perigo, y, largura - perigo, 26, Color.Firebrick * 0.6f);
        Retangulo(b, x, y + 5, (int)(largura * Math.Min(1f, this.Briga.Tensao)), 16, this.CorDaTensao());
    }

    private void DesenharDica(SpriteBatch b, ITranslationHelper textos, int x, int y)
    {
        string chave =
            this.Briga.Tensao >= Briga.TensaoPerigosa ? "dica.perigo"
            : this.Briga.SegundosFrouxa > 0.5f ? "dica.frouxa"
            : this.Briga.Disparando ? "dica.disparando"
            : this.Briga.VaiDisparar ? "dica.vai-disparar"
            : "dica.puxe";

        // A seta mostra para que lado inclinar a vara: contra o peixe.
        bool esquerda = this.Briga.Lado > 0;
        bool inclinada = this.Vara * -this.Briga.Lado > 0.5f;
        Rectangle seta = esquerda ? new Rectangle(352, 495, 12, 11) : new Rectangle(365, 495, 12, 11);
        b.Draw(Game1.mouseCursors, new Vector2(x, y + 2), seta, inclinada ? Color.LimeGreen : Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 1f);
        Utility.drawTextWithShadow(b, textos.Get(chave), Game1.smallFont, new Vector2(x + 52, y + 4), Game1.textColor);
    }

    private void DesenharTesouro(SpriteBatch b, int x, int y)
    {
        float progresso = Math.Clamp(this.Briga.SegundosFirme / SegundosParaTesouro, 0f, 1f);
        Rectangle origem = this.Barra.goldenTreasure ? new Rectangle(256, 51, 20, 24) : new Rectangle(638, 1865, 20, 24);
        Texture2D textura = this.Barra.goldenTreasure ? Game1.mouseCursors_1_6 : Game1.mouseCursors;
        b.Draw(textura, new Vector2(x, y), origem, this.Barra.treasureCaught ? Color.White : Color.White * 0.5f, 0f, Vector2.Zero, 1.8f, SpriteEffects.None, 1f);
        if (!this.Barra.treasureCaught)
            Retangulo(b, x, y + 45, (int)(36 * progresso), 5, Color.Goldenrod);
    }

    private Color CorDaTensao()
    {
        if (this.Briga.Tensao >= Briga.TensaoPerigosa)
            return Color.Red;
        return this.Briga.Tensao < Briga.TensaoFrouxa ? Color.SlateGray : Color.Lerp(Color.LimeGreen, Color.Orange, this.Briga.Tensao / Briga.TensaoPerigosa);
    }

    private static void Retangulo(SpriteBatch b, int x, int y, int largura, int altura, Color cor)
    {
        b.Draw(Game1.staminaRect, new Rectangle(x, y, largura, altura), cor);
    }
}
