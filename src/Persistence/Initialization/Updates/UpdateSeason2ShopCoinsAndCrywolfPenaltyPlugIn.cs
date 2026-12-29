// <copyright file="UpdateSeason2ShopCoinsAndCrywolfPenaltyPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Crywolf;
using MUnique.OpenMU.GameLogic.PlayerShopCurrencies;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Allows WCoin (C) in the personal stores and trades of a Season 2 database, and lowers the success rate of the chaos
/// machine while the Crywolf fortress is occupied, because Balgass survived or the statue fell.
/// </summary>
/// <remarks>
/// The configurations are changed as JSON, because they may reference items, and so that their other values are kept.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("7D3A9E15-6B42-4F08-A5C7-1E94D0B8F263")]
public class UpdateSeason2ShopCoinsAndCrywolfPenaltyPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Update Season 2: WCoin in stores and trades, Crywolf penalty";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "This update activates the player shop currencies with WCoin (C), for personal stores and trades, and the penalty of a lost Crywolf battle: 10 percentage points less success rate at the chaos machine until the fortress is defended again. The jewel drop and the experience stay as they are. All of it can be changed at the admin panel.";

    /// <summary>
    /// The percentage points which the chaos machine loses while the fortress is occupied.
    /// </summary>
    internal const byte ChaosRatePenalty = 10;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeason2.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 19, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Activates WCoin (C) in stores and trades, and the penalty of the Crywolf event.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void ActivateCoinsAndPenalty(IContext context, GameConfiguration gameConfiguration)
    {
        var currencies = GetOrCreate(typeof(PlayerShopCurrenciesFeaturePlugIn));
        currencies.IsActive = true;
        SetValues(
            currencies,
            new PlayerShopCurrenciesConfiguration(),
            (nameof(PlayerShopCurrenciesConfiguration.IsWCoinCAllowed), true));

        // The penalties have one switch, so the one of the jewel drop is neutralized.
        SetValues(
            GetOrCreate(typeof(CrywolfPlugIn)),
            new CrywolfEventDefinition(),
            (nameof(CrywolfEventDefinition.IsPenaltyActive), true),
            (nameof(CrywolfEventDefinition.ChaosRatePenalty), (int)ChaosRatePenalty),
            (nameof(CrywolfEventDefinition.JewelDropPenaltyPercentage), 100),
            (nameof(CrywolfEventDefinition.ExperiencePenaltyPercentage), 100));

        PlugInConfiguration GetOrCreate(Type plugInType)
        {
            if (gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == plugInType.GUID) is { } existing)
            {
                return existing;
            }

            var created = context.CreateNew<PlugInConfiguration>();
            created.TypeId = plugInType.GUID;
            created.IsActive = true;
            gameConfiguration.PlugInConfigurations.Add(created);
            return created;
        }
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        ActivateCoinsAndPenalty(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }

    private static void SetValues<T>(PlugInConfiguration plugInConfiguration, T defaultConfiguration, params (string Name, JsonNode Value)[] values)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(plugInConfiguration.CustomConfiguration))
        {
            plugInConfiguration.SetConfiguration(defaultConfiguration, PlainConfigurationReferenceHandler.Instance);
        }

        var json = JsonNode.Parse(plugInConfiguration.CustomConfiguration!)!.AsObject();
        foreach (var (name, value) in values)
        {
            json[name] = value;
        }

        plugInConfiguration.CustomConfiguration = json.ToJsonString();
    }
}
