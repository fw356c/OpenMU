// <copyright file="JewelBankActionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.JewelBank;

/// <summary>
/// Tests the <see cref="JewelBankAction"/>.
/// </summary>
[TestFixture]
public class JewelBankActionTest
{
    private const byte ChaosId = 0;

    private readonly JewelBankAction _action = new();

    private ItemDefinition _chaos = null!;

    private ItemDefinition _chaosPack = null!;

    /// <summary>
    /// Tests that single jewels and packs are deposited, a pack counting as its jewels.
    /// </summary>
    [Test]
    public async ValueTask DepositsJewelsAndPacksAsync()
    {
        var player = await this.CreatePlayerAsync().ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaos, 0).ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaos, 0).ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaosPack, 2).ConfigureAwait(false);

        var deposited = await this._action.DepositAsync(player, ChaosId, 0).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(deposited, Is.EqualTo(32));
            Assert.That(GetBalance(player), Is.EqualTo(32));
            Assert.That(player.Inventory!.Items, Is.Empty);
        });
    }

    /// <summary>
    /// Tests that withdrawing as packs creates packs of the highest level and single jewels for the rest.
    /// </summary>
    [Test]
    public async ValueTask WithdrawsAsPacksAndSingleJewelsAsync()
    {
        var player = await this.CreatePlayerAsync().ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaosPack, 2).ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaosPack, 2).ConfigureAwait(false);
        await this._action.DepositAsync(player, ChaosId, 0).ConfigureAwait(false);

        var withdrawn = await this._action.WithdrawAsync(player, ChaosId, 52, true).ConfigureAwait(false);

        var items = player.Inventory!.Items.ToList();
        Assert.Multiple(() =>
        {
            Assert.That(withdrawn, Is.EqualTo(52));
            Assert.That(GetBalance(player), Is.EqualTo(8));
            Assert.That(items.Where(i => i.Definition == this._chaosPack).Select(i => (int)i.Level).Order(), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(items.Count(i => i.Definition == this._chaos), Is.EqualTo(2));
        });
    }

    /// <summary>
    /// Tests that not more jewels than the balance are withdrawn.
    /// </summary>
    [Test]
    public async ValueTask WithdrawsAtMostTheBalanceAsync()
    {
        var player = await this.CreatePlayerAsync().ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaos, 0).ConfigureAwait(false);
        await this._action.DepositAsync(player, ChaosId, 0).ConfigureAwait(false);

        var withdrawn = await this._action.WithdrawAsync(player, ChaosId, 5, false).ConfigureAwait(false);

        Assert.That(withdrawn, Is.EqualTo(1));
        Assert.That(GetBalance(player), Is.EqualTo(0));
    }

    private static float GetBalance(Player player) =>
        player.Account!.Attributes.FirstOrDefault(a => a.Definition == Stats.JewelBankChaos)?.Value ?? 0;

    private async ValueTask<Player> CreatePlayerAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        var configuration = player.GameContext.Configuration;
        this._chaos = new ItemDefinition { Name = "Jewel of Chaos", Group = 12, Number = 15, Width = 1, Height = 1, Durability = 1 };
        this._chaosPack = new ItemDefinition { Name = "Packed Jewel of Chaos", Group = 12, Number = 141, Width = 1, Height = 1, Durability = 1, MaximumItemLevel = 2 };
        configuration.Items.Add(this._chaos);
        configuration.Items.Add(this._chaosPack);
        Mock.Get(configuration).Setup(c => c.Attributes).Returns(new List<AttributeDefinition> { Stats.JewelBankChaos });
        player.GameContext.FeaturePlugIns.AddPlugIn(new JewelBankFeaturePlugIn { Configuration = new JewelBankConfiguration() }, true);
        return player;
    }

    private async ValueTask AddItemAsync(Player player, ItemDefinition definition, byte level)
    {
        var item = player.PersistenceContext.CreateNew<Item>();
        item.Definition = definition;
        item.Level = level;
        item.Durability = 1;
        Assert.That(await player.Inventory!.AddItemAsync(item).ConfigureAwait(false), Is.True);
    }
}
