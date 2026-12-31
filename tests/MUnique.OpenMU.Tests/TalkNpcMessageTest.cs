// <copyright file="TalkNpcMessageTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Globalization;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.Views.NPC;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests that an NPC refuses the player in the language of the player.
/// </summary>
[TestFixture]
public class TalkNpcMessageTest
{
    /// <summary>
    /// Tests the message of an NPC which has no quests for the player.
    /// </summary>
    /// <param name="culture">The culture of the player.</param>
    /// <param name="expected">The expected message.</param>
    [TestCase("en", "I have no quests for you.")]
    [TestCase("pt", "Não tenho nenhuma quest para você.")]
    public async ValueTask NoQuestsAsync(string culture, string expected)
    {
        Assert.That(await TalkAsync(NpcWindow.LegacyQuest, culture).ConfigureAwait(false), Is.EqualTo(expected));
    }

    /// <summary>
    /// Tests the message of the guild master for a character whose level is too low.
    /// </summary>
    /// <param name="culture">The culture of the player.</param>
    /// <param name="expected">The expected message.</param>
    [TestCase("en", "Your level should be at least level 100.")]
    [TestCase("pt", "Você precisa ser pelo menos nível 100.")]
    public async ValueTask GuildCreationNeedsLevelAsync(string culture, string expected)
    {
        Assert.That(await TalkAsync(NpcWindow.GuildMaster, culture).ConfigureAwait(false), Is.EqualTo(expected));
    }

    private static async ValueTask<string?> TalkAsync(NpcWindow window, string culture)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync(GameContextTestHelper.CreateGameContext()).ConfigureAwait(false);
        player.Culture = CultureInfo.GetCultureInfo(culture);
        string? shown = null;
        Mock.Get(player.ViewPlugIns.GetPlugIn<IShowMessageOfObjectPlugIn>()!)
            .Setup(view => view.ShowMessageOfObjectAsync(It.IsAny<string>(), It.IsAny<IIdentifiable>()))
            .Callback((string message, IIdentifiable _) => shown = message);
        var npc = new NonPlayerCharacter(null!, new BasicModel.MonsterDefinition { NpcWindow = window }, null!);

        await new TalkNpcAction().TalkToNpcAsync(player, npc).ConfigureAwait(false);

        Assert.That(player.OpenedNpc, Is.Null);
        return shown;
    }
}
