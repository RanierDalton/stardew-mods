using StardewModdingAPI.Utilities;

namespace Fazenda40;

/// <summary>Opções do mod, salvas no config.json.</summary>
public sealed class ModConfig
{
    /// <summary>Mostra ou esconde os fios enterrados.</summary>
    public KeybindList MostrarFios { get; set; } = KeybindList.Parse("F7");
}
