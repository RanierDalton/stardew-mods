using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace LinhaTensa;

/// <summary>Ponto de entrada do mod.</summary>
public sealed class ModEntry : Mod
{
    private static ModEntry Instancia = null!;
    private ModConfig Config = new();

    public override void Entry(IModHelper helper)
    {
        Instancia = this;
        this.Config = helper.ReadConfig<ModConfig>();

        var harmony = new Harmony(this.ModManifest.UniqueID);
        harmony.Patch(
            AccessTools.Method(typeof(BobberBar), nameof(BobberBar.update)),
            prefix: new HarmonyMethod(typeof(ModEntry), nameof(AntesDeAtualizar)));
        harmony.Patch(
            AccessTools.Method(typeof(BobberBar), nameof(BobberBar.draw), new[] { typeof(SpriteBatch) }),
            prefix: new HarmonyMethod(typeof(ModEntry), nameof(AntesDeDesenhar)));

        helper.Events.Input.MouseWheelScrolled += this.OnMouseWheelScrolled;
#if DEBUG
        helper.ConsoleCommands.Add("pesca_teste", "Dá uma vara de fibra de vidro e leva você à praia. Uso: pesca_teste [nível de pesca]", this.PescaTeste);
        AutoTeste.IniciarSePedido(helper, this.Monitor);
#endif
    }

    private void OnMouseWheelScrolled(object? sender, MouseWheelScrolledEventArgs e)
    {
        if (!this.Config.Ativado || Game1.activeClickableMenu is not BobberBar barra)
            return;

        float giros = -e.Delta / 120f;
        PescariaNoJogo.Obter(barra, this.Config).Girar(this.Config.InverterScroll ? -giros : giros);
    }

    /// <returns>Se o minigame original deve rodar neste quadro.</returns>
    private static bool AntesDeAtualizar(BobberBar __instance, GameTime time)
    {
        try
        {
            // As animações de abrir e fechar, e a entrega do peixe, continuam com o jogo.
            if (!Instancia.Config.Ativado || __instance.fadeIn || __instance.fadeOut || __instance.handledFishResult)
                return true;

            return PescariaNoJogo.Obter(__instance, Instancia.Config).Atualizar(time, Instancia.Helper.Translation);
        }
        catch (Exception ex)
        {
            Instancia.Desativar(ex);
            return true;
        }
    }

    /// <returns>Se a tela original deve ser desenhada.</returns>
    private static bool AntesDeDesenhar(BobberBar __instance, SpriteBatch b)
    {
        if (!Instancia.Config.Ativado)
            return true;

        try
        {
            PescariaNoJogo.Obter(__instance, Instancia.Config).Desenhar(b, Instancia.Helper.Translation);
            return false;
        }
        catch (Exception ex)
        {
            Instancia.Desativar(ex);
            return true;
        }
    }

    /// <summary>Volta ao minigame original até o jogo ser reiniciado, para o jogador não ficar preso.</summary>
    private void Desativar(Exception ex)
    {
        this.Config.Ativado = false;
        this.Monitor.Log($"Erro na pescaria; voltando ao minigame original.\n{ex}", LogLevel.Error);
    }

#if DEBUG
    private void PescaTeste(string comando, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Carregue um save primeiro.", LogLevel.Info);
            return;
        }

        if (args.Length > 0 && int.TryParse(args[0], out int nivel))
            Game1.player.fishingLevel.Value = Math.Clamp(nivel, 0, 10);
        if (!Game1.player.Items.Any(p => p is StardewValley.Tools.FishingRod))
            Game1.player.addItemToInventory(ItemRegistry.Create("(T)FiberglassRod"));
        Game1.player.Stamina = Game1.player.MaxStamina;
        Game1.warpFarmer("Beach", 38, 20, 2);
        this.Monitor.Log($"Pronto. Nível de pesca: {Game1.player.FishingLevel}.", LogLevel.Info);
    }
#endif
}
