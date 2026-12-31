// <copyright file="ReloadChatCommandPlugInTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.Persistence;

/// <summary>
/// Tests for the words of the <see cref="ReloadChatCommandPlugIn"/>.
/// </summary>
[TestFixture]
public class ReloadChatCommandPlugInTest
{
    /// <summary>
    /// Tests that the words in Portuguese and English select the scopes.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <param name="expected">The expected scopes.</param>
    [TestCase("lojas", new[] { ConfigurationReloadScope.MerchantStores })]
    [TestCase("Shops", new[] { ConfigurationReloadScope.MerchantStores })]
    [TestCase("drops", new[] { ConfigurationReloadScope.Drops })]
    [TestCase("eventos", new[] { ConfigurationReloadScope.PlugIns })]
    [TestCase("tudo", new[] { ConfigurationReloadScope.MerchantStores, ConfigurationReloadScope.Drops, ConfigurationReloadScope.MonsterSpawns, ConfigurationReloadScope.PlugIns })]
    [TestCase("mobs", new[] { ConfigurationReloadScope.MonsterSpawns })]
    [TestCase("Spots", new[] { ConfigurationReloadScope.MonsterSpawns })]
    [TestCase("nada", new ConfigurationReloadScope[0])]
    [TestCase(null, new ConfigurationReloadScope[0])]
    public void SelectsScopes(string? word, ConfigurationReloadScope[] expected)
    {
        Assert.That(ReloadChatCommandPlugIn.GetScopes(word), Is.EqualTo(expected));
    }
}
