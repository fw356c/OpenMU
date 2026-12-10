// <copyright file="ObjectCollectionFieldBuilder.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.Shared.ComponentBuilders;

using System.Reflection;
using Microsoft.AspNetCore.Components.Rendering;
using MUnique.OpenMU.Web.Shared.Components.Form;
using MUnique.OpenMU.Web.Shared.Services;

/// <summary>
/// A <see cref="IComponentBuilder"/> for collections of objects.
/// </summary>
public class ObjectCollectionFieldBuilder : BaseComponentBuilder, IComponentBuilder
{
    /// <inheritdoc/>
    public int BuildComponent(object model, PropertyInfo propertyInfo, RenderTreeBuilder treeBuilder, int currentIndex, IChangeNotificationService notificationService)
        => this.BuiltItemTableField(model, treeBuilder, propertyInfo, currentIndex, notificationService);

    /// <inheritdoc/>
    /// <remarks>
    /// Besides <see cref="ICollection{T}"/>, lists of objects (<see cref="IList{T}"/>, <see cref="List{T}"/>) are shown
    /// in the same table, e.g. the lists of the custom configurations of plugins.
    /// </remarks>
    public bool CanBuildComponent(PropertyInfo propertyInfo) =>
        propertyInfo.PropertyType.IsGenericType
        && propertyInfo.PropertyType.GetGenericTypeDefinition() is { } definition
        && (definition == typeof(ICollection<>) || definition == typeof(IList<>) || definition == typeof(List<>))
        && !propertyInfo.PropertyType.GenericTypeArguments[0].IsValueType
        && propertyInfo.PropertyType.GenericTypeArguments[0] != typeof(string);

    private int BuiltItemTableField(object model, RenderTreeBuilder treeBuilder, PropertyInfo propertyInfo, int i, IChangeNotificationService notificationService)
    {
        var method = this.GetType().GetMethods(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.FlattenHierarchy)
            .Where(m => m.Name == nameof(this.BuildField))
            .First(m => m.ContainsGenericParameters && m.GetGenericArguments().Length == 2)
            .MakeGenericMethod(
                typeof(ICollection<>).MakeGenericType(propertyInfo.PropertyType.GenericTypeArguments[0]),
                typeof(ItemTable<>).MakeGenericType(propertyInfo.PropertyType.GenericTypeArguments[0]));
        var parameters = new[] { model, propertyInfo, treeBuilder, i, notificationService };
        return (int)method.Invoke(this, parameters)!;
    }
}