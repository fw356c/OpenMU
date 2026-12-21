// <copyright file="ScaledElement.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.DamageRates;

using MUnique.OpenMU.AttributeSystem;

/// <summary>
/// An element which has a rate of the value of another element: of the value itself, if it's added, or of what it adds
/// to the value, if it's multiplied (a multiplier of 1.5 at 40% is 1.2).
/// </summary>
public sealed class ScaledElement : IElement
{
    private readonly IElement _element;
    private readonly float _rate;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScaledElement"/> class.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="rate">The rate, e.g. 0.4 for 40%.</param>
    public ScaledElement(IElement element, float rate)
    {
        this._element = element;
        this._rate = rate;
    }

    /// <inheritdoc />
    public event EventHandler? ValueChanged
    {
        add => this._element.ValueChanged += value;
        remove => this._element.ValueChanged -= value;
    }

    /// <inheritdoc />
    public float Value => this.AggregateType == AggregateType.Multiplicate
        ? 1 + ((this._element.Value - 1) * this._rate)
        : this._element.Value * this._rate;

    /// <inheritdoc />
    public AggregateType AggregateType => this._element.AggregateType;
}
