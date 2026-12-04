using GrimoireCli.Api;
using GrimoireCli.Commands;
using Microsoft.Kiota.Abstractions;

namespace GrimoireCli.Services;

/// <summary>Owner character token (routers/campaigns/owner_token.py). Writes need the owner, get needs view access; no call carries a permission hint.</summary>
public class CampaignOwnerTokenService
{
    private readonly GrimoireApiClient _client;

    public CampaignOwnerTokenService(GrimoireApiClient client) => _client = client;

    internal RequestInformation GetRequest(string id)
        => _client.Api.Api.Campaigns[id].Owner.Token.ToGetRequestInformation();

    // No notFoundHint: the 404 is the campaign or an empty slot,
    // and only the server's detail tells them apart.
    public async Task<Stream> GetAsync(string id)
        => await _client.SendStreamAsync(GetRequest(id));

    internal RequestInformation UploadRequest(string id, Stream file, string filePath)
        => FileUpload.Request(b => _client.Api.Api.Campaigns[id].Owner.Token.ToPostRequestInformation(b), FileUpload.Body(file, filePath, SystemsService.MimeForExtension(filePath)));

    /// <summary>POST /api/campaigns/{id}/owner/token. One multipart part named "file".</summary>
    public async Task<string> UploadAsync(string id, string filePath)
        => await _client.SendUploadAsync(UploadRequest(id, FileUpload.Open(filePath), filePath));

    internal RequestInformation DeleteRequest(string id)
        => _client.Api.Api.Campaigns[id].Owner.Token.ToDeleteRequestInformation();

    public async Task<string> DeleteAsync(string id) => await _client.SendAsync(DeleteRequest(id));
}
