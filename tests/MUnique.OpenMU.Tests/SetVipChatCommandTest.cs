// <copyright file="SetVipChatCommandTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Tests the granting of the VIP status by <see cref="SetVipChatCommandPlugIn"/>.
/// </summary>
[TestFixture]
public class SetVipChatCommandTest
{
    /// <summary>
    /// Tests that the VIP status is granted for the days, applied at once and extended by another grant.
    /// </summary>
    [Test]
    public async ValueTask GrantAndExtendVipAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        Mock.Get(player.Account!).Setup(a => a.AttributeGrants).Returns(new List<AccountAttributeGrant>());
        var before = DateTime.UtcNow;

        var firstValidUntil = SetVipChatCommandPlugIn.GrantVip(player, 30);
        var secondValidUntil = SetVipChatCommandPlugIn.GrantVip(player, 30);

        Assert.Multiple(() =>
        {
            Assert.That(firstValidUntil, Is.EqualTo(before.AddDays(30)).Within(TimeSpan.FromMinutes(1)));
            Assert.That(secondValidUntil, Is.EqualTo(before.AddDays(60)).Within(TimeSpan.FromMinutes(1)));
            Assert.That(player.Account!.AttributeGrants.Count(g => g.Attribute?.Id == Stats.IsVip.Id), Is.EqualTo(1));
            Assert.That(player.Attributes![Stats.IsVip], Is.EqualTo(1));
        });
    }
}
