// <copyright file="QuizAnswerChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.AutomaticEvents;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The chat command which answers the running quiz, e.g. /resp Pacifico.
/// </summary>
[Guid("1C8F5B3A-7E29-4D61-B4A7-3F9D2E6C8B15")]
[PlugIn]
[Display(Name = nameof(PlugInResources.QuizAnswerChatCommandPlugIn_Name), Description = nameof(PlugInResources.QuizAnswerChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, CharacterStatus.Normal)]
public class QuizAnswerChatCommandPlugIn : IChatCommandPlugIn, IDisabledByDefault
{
    private const string Command = "/resp";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var answer = command.Length > Command.Length ? command[Command.Length..].Trim() : string.Empty;
        if (player.GameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().OfType<QuizPlugIn>().FirstOrDefault() is not { } quiz)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.QuizNotRunning)).ConfigureAwait(false);
            return;
        }

        if (answer.Length == 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.QuizHowToAnswer)).ConfigureAwait(false);
            return;
        }

        await quiz.AnswerAsync(player, answer).ConfigureAwait(false);
    }
}
