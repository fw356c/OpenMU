// <copyright file="MiniGameLevelBracketTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.GameLogic.PlayerActions.MiniGames;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Tests that a character of the third class enters the bracket of Blood Castle which matches its level, like a
/// character of the second class, when the event of the master level (Blood Castle 8) isn't available, as in Season 2.
/// </summary>
[TestFixture]
public class MiniGameLevelBracketTest
{
    private const byte UndefinedTicketSlot = 0xFF;

    /// <summary>
    /// The brackets of Blood Castle as in the data of Season 2: level, normal range, range of the special classes.
    /// Blood Castle 8 is the event of the master level, which is inactive.
    /// </summary>
    private static readonly (int Level, int Min, int Max, int SpecialMin, int SpecialMax)[] Brackets =
    [
        (1, 15, 80, 10, 60),
        (2, 81, 130, 61, 110),
        (3, 131, 180, 111, 160),
        (4, 181, 230, 161, 210),
        (5, 231, 280, 211, 260),
        (6, 281, 330, 261, 310),
        (7, 331, 400, 311, 400),
        (8, 331, 400, 0, 400),
    ];

    private ItemDefinition _cloak = null!;

    /// <summary>
    /// Creates the ticket definition.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        this._cloak = new ItemDefinition { Group = 13, Number = 18, Width = 2, Height = 2, Durability = 1 };
    }

    /// <summary>
    /// Tests the bracket which a character enters on the request of an older client, which asks for Blood Castle 8
    /// for every character of the third class, and on the request of the bracket of its level.
    /// </summary>
    /// <param name="level">The character level.</param>
    /// <param name="isMasterClass">Whether the character is of the third class.</param>
    /// <param name="isSpecial">Whether the character is of a special class (Magic Gladiator, Dark Lord).</param>
    /// <param name="requestedLevel">The requested level of Blood Castle.</param>
    /// <param name="expectedLevel">The expected level of Blood Castle.</param>
    [TestCase(103, true, false, 8, 2)]
    [TestCase(103, true, false, 2, 2)]
    [TestCase(103, false, false, 2, 2)]
    [TestCase(103, true, true, 8, 2)]
    [TestCase(120, true, true, 8, 3)]
    [TestCase(350, true, false, 8, 7)]
    [TestCase(400, true, false, 8, 7)]
    [TestCase(10, true, false, 8, 8)]
    public async Task EntersBracketOfLevelAsync(int level, bool isMasterClass, bool isSpecial, int requestedLevel, int expectedLevel)
    {
        var player = await this.CreatePlayerAsync(level, isMasterClass, isSpecial).ConfigureAwait(false);

        Assert.That(player.GetLevelMatchedGameLevel(MiniGameType.BloodCastle, requestedLevel), Is.EqualTo(expectedLevel));
    }

    /// <summary>
    /// Tests that a character of the third class of level 103 passes the checks of level and ticket of Blood Castle 2
    /// with the Invisibility Cloak +2. The entrance fee which he can't pay stops him right after these checks.
    /// </summary>
    [Test]
    public async Task ThirdClassEntersBloodCastle2WithCloak2Async()
    {
        var player = await this.CreatePlayerAsync(103, true, false).ConfigureAwait(false);
        await this.AddCloakAsync(player, 2).ConfigureAwait(false);

        await new EnterMiniGameAction().TryEnterMiniGameAsync(player, MiniGameType.BloodCastle, 2, UndefinedTicketSlot).ConfigureAwait(false);

        this.VerifyResult(player, EnterResult.NotEnoughMoney);
    }

    /// <summary>
    /// Tests that a character of the third class of level 103 is refused at Blood Castle 2 with the Invisibility
    /// Cloak +8, because it isn't the ticket of this bracket.
    /// </summary>
    [Test]
    public async Task CloakOfAnotherBracketIsRefusedAsync()
    {
        var player = await this.CreatePlayerAsync(103, true, false).ConfigureAwait(false);
        await this.AddCloakAsync(player, 8).ConfigureAwait(false);

        await new EnterMiniGameAction().TryEnterMiniGameAsync(player, MiniGameType.BloodCastle, 2, UndefinedTicketSlot).ConfigureAwait(false);

        this.VerifyResult(player, EnterResult.Failed);
        var reason = player.GetLocalizedMessage(nameof(GameLogic.Properties.PlayerMessage.MiniGameTicketRequired));
        Mock.Get(player.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!).Verify(
            v => v.ShowMessageAsync(reason, MessageType.BlueNormal),
            Times.Once);
    }

    /// <summary>
    /// Tests that Blood Castle 8 refuses every character, because it's inactive.
    /// </summary>
    [Test]
    public async Task InactiveMasterBracketIsRefusedAsync()
    {
        var player = await this.CreatePlayerAsync(400, true, false).ConfigureAwait(false);
        await this.AddCloakAsync(player, 8).ConfigureAwait(false);

        await new EnterMiniGameAction().TryEnterMiniGameAsync(player, MiniGameType.BloodCastle, 8, UndefinedTicketSlot).ConfigureAwait(false);

        this.VerifyResult(player, EnterResult.Failed);
    }

    private void VerifyResult(Player player, EnterResult expected)
    {
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<IShowMiniGameEnterResultPlugIn>()!);
        view.Verify(v => v.ShowResultAsync(MiniGameType.BloodCastle, expected), Times.Once);
        view.Verify(v => v.ShowResultAsync(It.IsAny<MiniGameType>(), It.Is<EnterResult>(r => r != expected)), Times.Never);
    }

    private async Task AddCloakAsync(Player player, byte itemLevel)
    {
        var item = new Item { Definition = this._cloak, Level = itemLevel, Durability = 1, ItemSlot = 12 };
        await player.Inventory!.AddItemAsync(12, item).ConfigureAwait(false);
    }

    private async Task<Player> CreatePlayerAsync(int level, bool isMasterClass, bool isSpecial)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Attributes![Stats.Level] = level;
        var characterClass = player.SelectedCharacter!.CharacterClass!;
        characterClass.IsMasterClass = isMasterClass;
        characterClass.LevelWarpRequirementReductionPercent = isSpecial ? 33 : 0;

        var map = new Mock<GameMapDefinition>();
        map.SetupAllProperties();
        map.Setup(m => m.MapRequirements).Returns(new List<AttributeRequirement>());
        map.Object.IsActive = true;

        var definitions = Brackets.Select(bracket =>
        {
            var definition = new Mock<MiniGameDefinition>();
            definition.SetupAllProperties();
            definition.Setup(d => d.Entrance).Returns(new ExitGate { Map = map.Object });
            var d = definition.Object;
            d.Type = MiniGameType.BloodCastle;
            d.GameLevel = (byte)bracket.Level;
            d.IsActive = bracket.Level != 8;
            d.RequiresMasterClass = bracket.Level == 8;
            d.MinimumCharacterLevel = bracket.Min;
            d.MaximumCharacterLevel = bracket.Max;
            d.MinimumSpecialCharacterLevel = bracket.SpecialMin;
            d.MaximumSpecialCharacterLevel = bracket.SpecialMax;
            d.TicketItem = this._cloak;
            d.TicketItemLevel = bracket.Level;
            d.EntranceFee = int.MaxValue;
            d.ArePlayerKillersAllowedToEnter = true;
            return d;
        }).ToList();
        Mock.Get(player.GameContext.Configuration).Setup(c => c.MiniGameDefinitions).Returns(definitions);
        return player;
    }
}
