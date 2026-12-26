// <copyright file="CharacterAvatar.razor.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Web.AdminPanel.Components;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MUnique.OpenMU.Web.AdminPanel.Operations.Avatars;
using MUnique.OpenMU.Web.AdminPanel.Properties;
using MUnique.OpenMU.Web.Shared.Components.Toast;

/// <summary>
/// Shows the avatar of a character in its editor, with a button which removes it.
/// </summary>
public partial class CharacterAvatar : ComponentBase
{
    private AvatarFile? _avatar;
    private bool _isLoading = true;
    private bool _isRemoving;

    /// <summary>
    /// Gets or sets the identifier of the character.
    /// </summary>
    [Parameter]
    public Guid CharacterId { get; set; }

    /// <summary>
    /// Gets or sets the name of the character.
    /// </summary>
    [Parameter]
    public string CharacterName { get; set; } = string.Empty;

    [Inject]
    private AvatarOperations Avatars { get; set; } = null!;

    [Inject]
    private IToastService ToastService { get; set; } = null!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    [Inject]
    private ILogger<CharacterAvatar> Logger { get; set; } = null!;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        await this.LoadAsync().ConfigureAwait(true);
        await base.OnParametersSetAsync().ConfigureAwait(true);
    }

    private async Task LoadAsync()
    {
        this._isLoading = true;
        try
        {
            this._avatar = await this.Avatars.ReadForEditorAsync(this.CharacterId, this.CharacterName, default).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "Error loading the avatar of character {CharacterName}.", this.CharacterName);
            this._avatar = null;
        }
        finally
        {
            this._isLoading = false;
        }
    }

    private async Task OnRemoveAsync()
    {
        if (!await this.JsRuntime.InvokeAsync<bool>("confirm", string.Format(Resources.AvatarRemoveConfirmation, this.CharacterName)).ConfigureAwait(true))
        {
            return;
        }

        this._isRemoving = true;
        try
        {
            await this.Avatars.RemoveAsync(this.CharacterId, this.CharacterName, default).ConfigureAwait(true);
            this.ToastService.ShowSuccess(Resources.AvatarRemoved);
            await this.LoadAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "Error removing the avatar of character {CharacterName}.", this.CharacterName);
            this.ToastService.ShowError(string.Format(Resources.UnexpectedErrorOccurred, ex.Message));
        }
        finally
        {
            this._isRemoving = false;
        }
    }
}
