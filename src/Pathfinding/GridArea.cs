// <copyright file="GridArea.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Pathfinding;

/// <summary>
/// A rectangular area of a grid, including its borders.
/// </summary>
/// <param name="X1">The smallest x coordinate.</param>
/// <param name="Y1">The smallest y coordinate.</param>
/// <param name="X2">The largest x coordinate.</param>
/// <param name="Y2">The largest y coordinate.</param>
public readonly record struct GridArea(byte X1, byte Y1, byte X2, byte Y2)
{
    /// <summary>
    /// Creates an area from two corners in any order.
    /// </summary>
    /// <param name="x1">The x coordinate of the first corner.</param>
    /// <param name="y1">The y coordinate of the first corner.</param>
    /// <param name="x2">The x coordinate of the second corner.</param>
    /// <param name="y2">The y coordinate of the second corner.</param>
    /// <returns>The area.</returns>
    public static GridArea FromCorners(byte x1, byte y1, byte x2, byte y2)
        => new(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));

    /// <summary>
    /// Determines whether the area contains the specified point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns><c>true</c>, if the point is inside the area or on its border.</returns>
    public bool Contains(Point point) => point.X >= this.X1 && point.X <= this.X2 && point.Y >= this.Y1 && point.Y <= this.Y2;

    /// <summary>
    /// Gets the point of the area which is the nearest to the specified point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The point itself, if it's inside the area; otherwise, the nearest point on the border of the area.</returns>
    public Point Clamp(Point point) => new(Math.Clamp(point.X, this.X1, this.X2), Math.Clamp(point.Y, this.Y1, this.Y2));
}
