namespace LinhaTensa;

/// <summary>Opções do mod, salvas no config.json.</summary>
public sealed class ModConfig
{
    /// <summary>Se desligado, usa o minigame original.</summary>
    public bool Ativado { get; set; } = true;

    /// <summary>Multiplica a força dos peixes. 1 é o normal; menos que 1 é mais fácil.</summary>
    public float Dificuldade { get; set; } = 1f;

    /// <summary>Por padrão, girar a roda para baixo (na sua direção) recolhe a linha.</summary>
    public bool InverterScroll { get; set; } = false;
}
