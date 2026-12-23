using GrimoireCli.Api;
using Microsoft.Kiota.Abstractions;

namespace GrimoireCli.Services;

/// <summary>
/// A campaign wiki's trash (routers/campaigns/wiki_trash.py, v1.12.1). Access
/// follows the trashed page's own rules, not a role, so no permission hint is passed.
/// </summary>
public class CampaignWikiTrashService
{
    private const string CampaignNotFound = "No campaign with that ID. List them with: grimoire-cli campaigns list";
    private const string TrashedNotFound = "No such campaign or trashed page, or not one you can see. List the trash with: grimoire-cli campaigns wiki trash list --id <campaign-id>";

    private readonly GrimoireApiClient _client;

    public CampaignWikiTrashService(GrimoireApiClient client) => _client = client;

    public async Task<string> ListAsync(string campaignId)
        => await _client.SendAsync(ListRequest(campaignId), notFoundHint: CampaignNotFound);

    public async Task<string> RestoreAsync(string campaignId, string pageId)
        => await _client.SendAsync(RestoreRequest(campaignId, pageId), notFoundHint: TrashedNotFound);

    /// <summary>204.</summary>
    public async Task<string> DeleteAsync(string campaignId, string pageId)
        => await _client.SendAsync(DeleteRequest(campaignId, pageId), notFoundHint: TrashedNotFound);

    internal RequestInformation ListRequest(string campaignId)
        => _client.Api.Api.Campaigns[campaignId].Wiki.Trash.ToGetRequestInformation();

    internal RequestInformation RestoreRequest(string campaignId, string pageId)
        => _client.Api.Api.Campaigns[campaignId].Wiki.Trash[pageId].Restore.ToPostRequestInformation();

    internal RequestInformation DeleteRequest(string campaignId, string pageId)
        => _client.Api.Api.Campaigns[campaignId].Wiki.Trash[pageId].ToDeleteRequestInformation();
}
