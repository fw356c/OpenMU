// <copyright file="AvatarCrop.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;

/// <summary>
/// The square which is cut out of an uploaded picture for an avatar, in the pixels of the picture.
/// </summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Size">The width and height.</param>
public readonly record struct AvatarCrop(int X, int Y, int Size);
