using GrimoireCli.Api;
using Microsoft.Kiota.Abstractions;

namespace GrimoireCli.Services;

/// <summary>
/// A wiki page's earlier versions (routers/campaigns/wiki_history.py, v1.12.1).
/// Access is checked against the page, not by role, so no permission hint is passed.
/// </summary>
public class CampaignWikiHistoryService
{
    private const string PageNotFound = "No such campaign or page. List pages with: grimoire-cli campaigns wiki list --id <campaign-id>";
    private const string RevisionNotFound = "No such campaign, page or version, or not one you can see. List versions with: grimoire-cli campaigns wiki history list --id <campaign-id> --page-id <page-id>";

    private readonly GrimoireApiClient _client;

    public CampaignWikiHistoryService(GrimoireApiClient client) => _client = client;

    public async Task<string> ListAsync(string campaignId, string pageId)
        => await _client.SendAsync(ListRequest(campaignId, pageId), notFoundHint: PageNotFound);

    public async Task<string> GetAsync(string campaignId, string pageId, string revisionId)
        => await _client.SendAsync(GetRequest(campaignId, pageId, revisionId), notFoundHint: RevisionNotFound);

    public async Task<string> RestoreAsync(string campaignId, string pageId, string revisionId)
        => await _client.SendAsync(RestoreRequest(campaignId, pageId, revisionId), notFoundHint: RevisionNotFound);

    internal RequestInformation ListRequest(string campaignId, string pageId)
        => _client.Api.Api.Campaigns[campaignId].Wiki[pageId].History.ToGetRequestInformation();

    internal RequestInformation GetRequest(string campaignId, string pageId, string revisionId)
        => _client.Api.Api.Campaigns[campaignId].Wiki[pageId].History[revisionId].ToGetRequestInformation();

    internal RequestInformation RestoreRequest(string campaignId, string pageId, string revisionId)
        => _client.Api.Api.Campaigns[campaignId].Wiki[pageId].History[revisionId].Restore.ToPostRequestInformation();
}
