namespace LinhaTensa;

public enum Resultado { EmAndamento, Pescado, LinhaArrebentou, PeixeEscapou, AcabouALinha }

/// <summary>Como o peixe briga. Os valores são os mesmos de <c>BobberBar.motionType</c>.</summary>
public enum Temperamento { Misto = 0, Arisco = 1, Calmo = 2, Mergulhador = 3, Flutuante = 4 }

/// <summary>
/// Simulação da briga com o peixe. Não depende do jogo, para poder ser testada fora dele.
/// O peixe alterna entre descansar (hora de puxar) e disparar (hora de dar linha).
/// </summary>
public sealed class Briga
{
    /// <summary>Segundos que a linha aguenta no limite antes de arrebentar.</summary>
    public const float TempoNoLimite = 0.7f;

    /// <summary>Segundos com a linha frouxa até o peixe se soltar.</summary>
    public const float TempoFrouxa = 3f;

    /// <summary>Segundos somados na zona de perigo que uma pescaria perfeita tolera.</summary>
    public const float PerigoToleradoNaPerfeita = 1f;

    public const float TensaoFrouxa = 0.06f;
    public const float TensaoPerigosa = 0.8f;

    /// <summary>Quanto antes da disparada o peixe dá sinal.</summary>
    private const float TempoDeAviso = 0.45f;

    private readonly Random Sorteio;
    private readonly Temperamento Temperamento;
    private float TempoNaFase;

    /// <summary>De cerca de 0,5 (fraco) a 1,5 (lendário com vara fraca).</summary>
    public float Forca { get; }
    public float LinhaTotal { get; }
    public float DistanciaInicial { get; }

    /// <summary>Metros de linha entre o jogador e o peixe. Em 0, o peixe foi pescado.</summary>
    public float Distancia { get; private set; }

    /// <summary>De 0 (frouxa) a 1 (no limite).</summary>
    public float Tensao { get; private set; } = 0.25f;

    /// <summary>Fôlego do peixe, de 0 a 1. Cansado, ele puxa menos.</summary>
    public float Folego { get; private set; } = 1f;

    /// <summary>Velocidade da carretilha em m/s. Positiva recolhe, negativa dá linha.</summary>
    public float Carretilha { get; private set; }

    /// <summary>Para que lado o peixe puxa: -1 esquerda, 1 direita.</summary>
    public int Lado { get; private set; }

    public bool Disparando { get; private set; }
    public bool VaiDisparar => !this.Disparando && this.TempoNaFase <= TempoDeAviso;
    public float SegundosNoLimite { get; private set; }
    public float SegundosFrouxa { get; private set; }

    /// <summary>Tempo mantendo a linha firme, sem folga nem perigo.</summary>
    public float SegundosFirme { get; private set; }

    private float SegundosEmPerigo;

    /// <summary>Se a tensão quase não entrou na zona de perigo nem a linha ficou frouxa por muito tempo.</summary>
    public bool Perfeita { get; private set; } = true;

    public Resultado Resultado { get; private set; }

    /// <param name="dificuldade">Dificuldade do peixe no jogo, de 0 a pouco mais de 100.</param>
    /// <param name="alturaDaBarra">Altura da barra original, que já resume nível de pesca, iscas e acessórios.</param>
    public Briga(float dificuldade, Temperamento temperamento, int alturaDaBarra, float multiplicador, Random sorteio)
    {
        this.Sorteio = sorteio;
        this.Temperamento = temperamento;

        float base01 = Math.Clamp(dificuldade / 110f, 0f, 1.2f);
        float ajuda = Math.Clamp(136f / Math.Max(1, alturaDaBarra), 0.8f, 1.15f);
        this.Forca = (0.6f + 0.6f * base01) * ajuda * multiplicador;
        this.DistanciaInicial = 8f + 7f * base01;
        this.Distancia = this.DistanciaInicial;
        this.LinhaTotal = this.DistanciaInicial + 12f;

        this.Lado = sorteio.Next(2) == 0 ? -1 : 1;
        this.TempoNaFase = 1.2f;
    }

    /// <param name="dt">Segundos desde a última atualização.</param>
    /// <param name="giros">Cliques da roda do mouse: positivos recolhem, negativos dão linha.</param>
    /// <param name="vara">Inclinação da vara, de -1 (esquerda) a 1 (direita).</param>
    public void Atualizar(float dt, float giros, float vara)
    {
        if (this.Resultado != Resultado.EmAndamento)
            return;

        this.AtualizarFase(dt);

        this.Carretilha = Math.Clamp(this.Carretilha + giros * 0.6f, -5f, 3.5f);
        this.Carretilha *= MathF.Exp(-3.5f * dt);

        // Inclinar a vara contra o peixe alivia a linha; a favor dele, piora.
        float contra = -this.Lado * Math.Clamp(vara, -1f, 1f);
        float puxao = this.Forca * (0.35f + 0.65f * this.Folego) * this.Intensidade();
        puxao *= 1f - 0.45f * contra;

        float recolhendo = Math.Max(0f, this.Carretilha);
        float dandoLinha = Math.Max(0f, -this.Carretilha);

        float alvo = puxao * 0.75f + recolhendo * (0.06f + 0.34f * puxao) - dandoLinha * 0.22f;
        this.Tensao += (Math.Clamp(alvo, 0f, 1.3f) - this.Tensao) * (1f - MathF.Exp(-5f * dt));

        this.Distancia += (puxao * 2.2f + dandoLinha - recolhendo * (1f - 0.5f * Math.Min(1f, puxao))) * dt;

        // Cansa com a linha firme; com ela frouxa, recupera o fôlego.
        this.Folego += (this.Tensao < TensaoFrouxa ? 0.03f : -(0.02f + 0.08f * Math.Min(1f, this.Tensao))) * dt;
        this.Folego = Math.Clamp(this.Folego, 0f, 1f);

        this.AtualizarResultado(dt);
    }

    private void AtualizarFase(float dt)
    {
        this.TempoNaFase -= dt;
        if (this.TempoNaFase > 0f)
            return;

        this.Disparando = !this.Disparando;
        if (this.Disparando && this.Sorteio.NextDouble() < 0.6)
            this.Lado = -this.Lado;

        (float min, float max) = (this.Temperamento, this.Disparando) switch
        {
            (Temperamento.Arisco, true) => (0.5f, 1.1f),
            (Temperamento.Arisco, false) => (0.7f, 1.4f),
            (Temperamento.Calmo, true) => (2f, 3.2f),
            (Temperamento.Calmo, false) => (2f, 3f),
            (Temperamento.Mergulhador, true) => (1.8f, 2.8f),
            (Temperamento.Mergulhador, false) => (1.2f, 2f),
            (Temperamento.Flutuante, true) => (0.8f, 1.6f),
            (Temperamento.Flutuante, false) => (1.5f, 2.6f),
            (_, true) => (1.2f, 2.4f),
            _ => (1.3f, 2.3f)
        };
        this.TempoNaFase = min + (float)this.Sorteio.NextDouble() * (max - min);
    }

    private float Intensidade()
    {
        if (!this.Disparando)
            return 0.15f;

        return this.Temperamento switch
        {
            Temperamento.Arisco => 1.2f,
            Temperamento.Calmo => 0.85f,
            Temperamento.Flutuante => 0.9f,
            _ => 1f
        };
    }

    private void AtualizarResultado(float dt)
    {
        this.SegundosNoLimite = this.Tensao >= 1f ? this.SegundosNoLimite + dt : Math.Max(0f, this.SegundosNoLimite - dt);
        this.SegundosFrouxa = this.Tensao < TensaoFrouxa ? this.SegundosFrouxa + dt : 0f;
        if (this.Tensao is >= 0.2f and < TensaoPerigosa)
            this.SegundosFirme += dt;
        if (this.Tensao >= TensaoPerigosa)
            this.SegundosEmPerigo += dt;
        if (this.SegundosEmPerigo > PerigoToleradoNaPerfeita || this.SegundosFrouxa > 1.5f)
            this.Perfeita = false;

        if (this.Distancia <= 0f)
            this.Resultado = Resultado.Pescado;
        else if (this.SegundosNoLimite >= TempoNoLimite)
            this.Resultado = Resultado.LinhaArrebentou;
        else if (this.SegundosFrouxa >= TempoFrouxa)
            this.Resultado = Resultado.PeixeEscapou;
        else if (this.Distancia >= this.LinhaTotal)
            this.Resultado = Resultado.AcabouALinha;
    }
}
