// <copyright file="AnnouncementTranslations.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using MUnique.OpenMU.Interfaces;

/// <summary>
/// The Portuguese texts of the announcements and messages which the plugin configurations hold, e.g. of the
/// events. The configurations keep them as <see cref="LocalizedString"/>, so every player gets them in the
/// language of the account.
/// </summary>
public static class AnnouncementTranslations
{
    /// <summary>
    /// Gets the Portuguese texts by their English text.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Portuguese { get; } = new Dictionary<string, string>
    {
        ["Blood Castle entrance is open and closes in {0} minute(s)."] = "A entrada do Blood Castle está aberta e fecha em {0} minuto(s).",
        ["Blood Castle entrance closed."] = "A entrada do Blood Castle fechou.",
        ["Chaos Castle entrance is open and closes in {0} minute(s)."] = "A entrada do Chaos Castle está aberta e fecha em {0} minuto(s).",
        ["Chaos Castle entrance closed."] = "A entrada do Chaos Castle fechou.",
        ["Devil Square entrance is open and closes in {0} minute(s)."] = "A entrada da Devil Square está aberta e fecha em {0} minuto(s).",
        ["Devil Square entrance closed."] = "A entrada da Devil Square fechou.",
        ["Illusion Temple entrance is open and closes in {0} minute(s)."] = "A entrada do Illusion Temple está aberta e fecha em {0} minuto(s).",
        ["Illusion Temple entrance closed."] = "A entrada do Illusion Temple fechou.",
        ["Kanturu Refinery Tower entrance is open and closes in {0} minute(s)."] = "A entrada da Refinery Tower de Kanturu está aberta e fecha em {0} minuto(s).",
        ["Kanturu Refinery Tower entrance closed."] = "A entrada da Refinery Tower de Kanturu fechou.",
        ["Happy Hour event has been started!"] = "O Happy Hour começou!",
        ["Happy Hour event has ended!"] = "O Happy Hour terminou!",
        ["[{mapName}] Golden invasion!"] = "[{mapName}] Invasão de Goldens!",
        ["[{mapName}] Golden invasion has ended."] = "[{mapName}] A invasão de Goldens terminou.",
        ["[{mapName}] Red Dragon invasion!"] = "[{mapName}] Invasão do Red Dragon!",
        ["[{mapName}] Red Dragon invasion has ended."] = "[{mapName}] A invasão do Red Dragon terminou.",
        ["[{mapName}] White Wizard corps invasion!"] = "[{mapName}] Invasão do exército do White Wizard!",
        ["[{mapName}] White Wizard corps invasion has ended."] = "[{mapName}] A invasão do exército do White Wizard terminou.",
        ["Invasion has started!"] = "A invasão começou!",
        ["Invasion has ended!"] = "A invasão terminou!",
        ["[{0}] Defeat {1} - {2}/{3}"] = "[{0}] Derrote {1} - {2}/{3}",
        ["Insufficient VIP level to use this command"] = "Nível de VIP insuficiente para usar este comando",
        ["Confirmation: run again within 10 seconds to confirm inventory clearing"] = "Confirmação: use o comando de novo em até 10 segundos para limpar o inventário",
        ["Not enough money to run command"] = "Zen insuficiente para usar o comando",
        ["Inventory cleared"] = "Inventário limpo",
    };

    /// <summary>
    /// Gets the English text with its Portuguese translation.
    /// </summary>
    /// <param name="english">The English text, a key of <see cref="Portuguese"/>.</param>
    /// <returns>The text with its translation.</returns>
    public static LocalizedString Translated(string english)
        => new($"{english}{LocalizedString.Separator}pt={Portuguese[english]}");
}
