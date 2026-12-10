// <copyright file="JewelBankActionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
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

    /// <summary>
    /// Tests that withdrawing the maximum withdraws the whole balance, as far as there is space.
    /// </summary>
    [Test]
    public async ValueTask WithdrawsTheMaximumAsync()
    {
        var player = await this.CreatePlayerAsync().ConfigureAwait(false);
        await this.AddItemAsync(player, this._chaosPack, 0).ConfigureAwait(false);
        await this._action.DepositAsync(player, ChaosId, 0).ConfigureAwait(false);

        var withdrawn = await this._action.WithdrawAsync(player, ChaosId, JewelBankAction.MaximumCount, false).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(withdrawn, Is.EqualTo(10));
            Assert.That(GetBalance(player), Is.EqualTo(0));
            Assert.That(player.Inventory!.Items.Count(i => i.Definition == this._chaos), Is.EqualTo(10));
        });
    }

    /// <summary>
    /// Tests that an item which is added to the configuration, e.g. a box of kundun +5, is kept apart
    /// from the same item of another level, and identified by its position in the configuration.
    /// </summary>
    [Test]
    public async ValueTask KeepsAnAddedItemOfALevelAsync()
    {
        var player = await this.CreatePlayerAsync().ConfigureAwait(false);
        var box = new ItemDefinition { Name = "Box of Kundun", Group = 14, Number = 11, Width = 1, Height = 1, Durability = 1, MaximumItemLevel = 12 };
        player.GameContext.Configuration.Items.Add(box);
        var configuration = player.GameContext.FeaturePlugIns.GetPlugIn<JewelBankFeaturePlugIn>()!.Configuration!;
        configuration.Jewels.Add(new JewelBankJewel { ItemGroup = 14, ItemNumber = 11, ItemLevel = 12 });
        var boxId = (byte)(configuration.Jewels.Count - 1);
        await this.AddItemAsync(player, box, 12).ConfigureAwait(false);
        await this.AddItemAsync(player, box, 8).ConfigureAwait(false);

        var deposited = await this._action.DepositAsync(player, boxId, 0).ConfigureAwait(false);
        var withdrawn = await this._action.WithdrawAsync(player, boxId, 1, false).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(deposited, Is.EqualTo(1));
            Assert.That(withdrawn, Is.EqualTo(1));
            Assert.That(player.Inventory!.Items.Where(i => i.Definition == box).Select(i => (int)i.Level).Order(), Is.EqualTo(new[] { 8, 12 }));
            Assert.That(player.Account!.ItemBankBalances.Single(b => b.ItemNumber == 11).ItemLevel, Is.EqualTo(12));
        });
    }

    private static int GetBalance(Player player) =>
        player.Account!.ItemBankBalances.FirstOrDefault(b => b.ItemGroup == 12 && b.ItemNumber == 15)?.Count ?? 0;

    private async ValueTask<Player> CreatePlayerAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await player.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        var configuration = player.GameContext.Configuration;
        this._chaos = new ItemDefinition { Name = "Jewel of Chaos", Group = 12, Number = 15, Width = 1, Height = 1, Durability = 1 };
        this._chaosPack = new ItemDefinition { Name = "Packed Jewel of Chaos", Group = 12, Number = 141, Width = 1, Height = 1, Durability = 1, MaximumItemLevel = 2 };
        configuration.Items.Add(this._chaos);
        configuration.Items.Add(this._chaosPack);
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
