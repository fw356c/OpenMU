// <copyright file="CastleSiegeData.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Persistent state of the castle siege, stored as a single row across siege cycles.
/// </summary>
[AggregateRoot]
public class CastleSiegeData
{
    /// <summary>
    /// Gets or sets the unique identifier of this record.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the persistent identifier of the guild that currently owns the castle.
    /// <see langword="null"/> when no guild owns the castle.
    /// </summary>
    public Guid? OwnerGuildId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether any guild currently occupies the castle.
    /// </summary>
    public bool IsOccupied { get; set; }

    /// <summary>
    /// Gets or sets the Chaos Machine tax rate applied by the castle owner (0–3).
    /// </summary>
    public byte TaxChaos { get; set; }

    /// <summary>
    /// Gets or sets the personal store tax rate applied by the castle owner (0–3).
    /// </summary>
    public byte TaxStore { get; set; }

    /// <summary>
    /// Gets or sets the entry fee (in Zen) for the castle owner's hunt zone (0–300000).
    /// </summary>
    public int TaxHunt { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the hunt zone (Land of Trials) is currently open to the public.
    /// </summary>
    public bool IsHuntZoneEnabled { get; set; }

    /// <summary>
    /// Gets or sets the accumulated tribute money collected from the hunt zone and taxes.
    /// </summary>
    public long TributeMoney { get; set; }

    /// <summary>
    /// Gets or sets the number of successful Lord's Mixes of the current period.
    /// </summary>
    /// <remarks>
    /// It's limited by <see cref="Configuration.CastleSiegeConfiguration.LordsMixLimit"/>. Per siege cycle, it's reset when a
    /// siege ends; per day, a count of an earlier <see cref="LordsMixCountDate"/> doesn't count.
    /// </remarks>
    public int LordsMixCount { get; set; }

    /// <summary>
    /// Gets or sets the date (server local time) of the last counted Lord's Mix, for a limit per day.
    /// </summary>
    /// <remarks>
    /// It's a calendar date, not a point in time: midnight with <see cref="DateTimeKind.Utc"/>, as the database requires.
    /// </remarks>
    public DateTime? LordsMixCountDate { get; set; }

    /// <summary>
    /// Gets or sets the WCoin (C) which the castle owner asks for as part of the Land of Trials entry fee.
    /// </summary>
    public int HuntFeeWCoinC { get; set; }

    /// <summary>
    /// Gets or sets the WCoin (P) which the castle owner asks for as part of the Land of Trials entry fee.
    /// </summary>
    public int HuntFeeWCoinP { get; set; }

    /// <summary>
    /// Gets or sets the goblin points which the castle owner asks for as part of the Land of Trials entry fee.
    /// </summary>
    public int HuntFeeGoblinPoints { get; set; }

    /// <summary>
    /// Gets or sets the version of the Land of Trials entry fee, which increases with every change of it.
    /// </summary>
    /// <remarks>
    /// A player enters with the version of the fee which his client showed, so that he never pays a fee
    /// which changed in the meantime.
    /// </remarks>
    public int HuntFeeVersion { get; set; }

    /// <summary>
    /// Gets or sets the WCoin (C) which were collected by the Land of Trials entry fee (the coin vault of the castle).
    /// </summary>
    public long ChestWCoinC { get; set; }

    /// <summary>
    /// Gets or sets the WCoin (P) which were collected by the Land of Trials entry fee (the coin vault of the castle).
    /// </summary>
    public long ChestWCoinP { get; set; }

    /// <summary>
    /// Gets or sets the goblin points which were collected by the Land of Trials entry fee (the coin vault of the castle).
    /// </summary>
    public long ChestGoblinPoints { get; set; }

    /// <summary>
    /// Gets or sets the items which the castle owner asks for as part of the Land of Trials entry fee.
    /// </summary>
    [MemberOfAggregate]
    public virtual ICollection<CastleSiegeHuntFeeItem> HuntFeeItems { get; protected set; } = null!;

    /// <summary>
    /// Gets or sets the chest of the castle, which keeps the items collected by the Land of Trials entry fee.
    /// </summary>
    /// <remarks>
    /// The chest and the coin vault belong to the castle, not to a guild: a new owner gets them.
    /// </remarks>
    [MemberOfAggregate]
    public virtual ItemStorage? Chest { get; set; }

    /// <summary>
    /// Gets or sets the persisted states of all castle NPCs.
    /// </summary>
    [MemberOfAggregate]
    public virtual ICollection<CastleSiegeNpcState> NpcStates { get; protected set; } = null!;

    /// <summary>
    /// Gets or sets the guilds which participate in the current Castle Siege cycle.
    /// </summary>
    [MemberOfAggregate]
    public virtual ICollection<CastleSiegeGuild> Guilds { get; protected set; } = null!;

    /// <inheritdoc />
    public override string ToString()
    {
        return this.IsOccupied
            ? $"Castle owned by guild {this.OwnerGuildId}"
            : "Castle unoccupied";
    }
}
