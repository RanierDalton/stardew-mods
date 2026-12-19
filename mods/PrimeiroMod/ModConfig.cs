using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace PrimeiroMod;

/// <summary>Opções do mod. O SMAPI gera o config.json a partir desta classe.</summary>
public sealed class ModConfig
{
    /// <summary>Tecla que mostra o resumo do dia.</summary>
    public KeybindList TeclaResumo { get; set; } = new(SButton.F6);
}
