using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace PrimeiroMod;

/// <summary>Ponto de entrada do mod.</summary>
public sealed class ModEntry : Mod
{
    private ModConfig Config = new();

    public override void Entry(IModHelper helper)
    {
        this.Config = helper.ReadConfig<ModConfig>();
        helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        // Ignora o menu inicial e momentos em que o jogador não pode agir (menus, cenas).
        if (!Context.IsPlayerFree || !this.Config.TeclaResumo.JustPressed())
            return;

        string mensagem = this.Helper.Translation.Get("resumo", new
        {
            dia = Game1.dayOfMonth,
            hora = Game1.getTimeOfDayString(Game1.timeOfDay),
            sorte = (Game1.player.DailyLuck * 100).ToString("+0.0;-0.0;0.0")
        });
        Game1.addHUDMessage(HUDMessage.ForCornerTextbox(mensagem));
    }
}
