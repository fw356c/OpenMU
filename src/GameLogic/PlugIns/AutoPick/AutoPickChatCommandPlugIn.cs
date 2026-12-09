// <copyright file="AutoPickChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutoPick;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which turns a category of the automatic pick up on or off, e.g. /pick bless; /pick off turns all off,
/// and /pick alone lists the categories.
/// </summary>
[Guid("9B5E3A71-6D28-4C1F-8A94-2E7B5D3C9F16")]
[PlugIn]
[Display(Name = nameof(PlugInResources.AutoPickChatCommandPlugIn_Name), Description = nameof(PlugInResources.AutoPickChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(Arguments), MinimumStatus)]
public class AutoPickChatCommandPlugIn : ChatCommandPlugInBase<AutoPickChatCommandPlugIn.Arguments>, IDisabledByDefault
{
    private const string Command = "/pick";

    private const string Off = "off";

    private const CharacterStatus MinimumStatus = CharacterStatus.Normal;

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => MinimumStatus;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().OfType<AutoPickPlugIn>().FirstOrDefault() is not { } plugIn)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoPickNotAvailable)).ConfigureAwait(false);
            return;
        }

        var categories = (plugIn.Configuration ?? new AutoPickConfiguration()).Categories;
        var active = AutoPickPlugIn.GetActiveCategories(player);
        var name = arguments.Category?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoPickUsage), string.Join(", ", categories.Select(c => c.Name)), active.Count > 0 ? string.Join(", ", active) : "-").ConfigureAwait(false);
            return;
        }

        if (name.Equals(Off, StringComparison.OrdinalIgnoreCase))
        {
            active.Clear();
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoPickAllOff)).ConfigureAwait(false);
            return;
        }

        if (categories.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is not { } category)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoPickUnknownCategory), name, string.Join(", ", categories.Select(c => c.Name))).ConfigureAwait(false);
            return;
        }

        if (active.Remove(category.Name))
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoPickCategoryOff), category.Name).ConfigureAwait(false);
        }
        else
        {
            active.Add(category.Name);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.AutoPickCategoryOn), category.Name).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Arguments for this command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
        /// <summary>
        /// Gets or sets the category, e.g. bless, or "off".
        /// </summary>
        public string? Category { get; set; }
    }
}
