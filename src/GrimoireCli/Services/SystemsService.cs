using System.Text;
using GrimoireCli.Api;
using GrimoireCli.Commands;
using Microsoft.Kiota.Abstractions;

namespace GrimoireCli.Services;

public class SystemsService
{
    private readonly GrimoireApiClient _client;

    public SystemsService(GrimoireApiClient client) => _client = client;

    public async Task<string> ListAsync(
        string? sort, bool desc, string? genre, string? family,
        string? parentSystem, string? edition, string? license, bool? isExplicit,
        string? parentId, bool includeChildren, string? gameType, int? descriptionChars)
        => await _client.SendAsync(ListRequest(sort, desc, genre, family, parentSystem, edition, license, isExplicit, parentId, includeChildren, gameType, descriptionChars));

    internal RequestInformation ListRequest(
        string? sort, bool desc, string? genre, string? family,
        string? parentSystem, string? edition, string? license, bool? isExplicit,
        string? parentId, bool includeChildren, string? gameType, int? descriptionChars)
        => _client.Api.Api.Systems.ToGetRequestInformation(c =>
        {
            c.QueryParameters.Sort = sort;
            c.QueryParameters.Order = desc ? "desc" : null;
            c.QueryParameters.Genre = genre;
            c.QueryParameters.Family = family;
            c.QueryParameters.ParentSystem = parentSystem;
            c.QueryParameters.Edition = edition;
            c.QueryParameters.License = license;
            c.QueryParameters.Explicit = isExplicit;
            c.QueryParameters.ParentId = parentId;
            // Sent only when true: the server default is false, so an omitted
            // parameter and an explicit false mean the same thing.
            c.QueryParameters.IncludeChildren = includeChildren ? true : null;
            c.QueryParameters.GameType = gameType;
            c.QueryParameters.DescriptionChars = descriptionChars;
        });

    public async Task<string> GetAsync(
        string id, string? bookSort, bool bookDesc, string? genre, string? category, bool? isExplicit, bool? includeBooks)
    {
        var info = _client.Api.Api.Systems[id].ToGetRequestInformation(c =>
        {
            c.QueryParameters.BookSort = bookSort;
            c.QueryParameters.BookOrder = bookDesc ? "desc" : null;
            c.QueryParameters.Genre = genre;
            c.QueryParameters.Category = category;
            c.QueryParameters.Explicit = isExplicit;
            c.QueryParameters.IncludeBooks = includeBooks;
        });
        return await _client.SendAsync(
            info,
            notFoundHint: "No system with that ID. List them with: grimoire-cli systems list");
    }

    /// <summary>GET /api/systems/{id}/factions.</summary>
    public async Task<string> FactionsAsync(string id)
        => await _client.SendAsync(FactionsRequest(id), notFoundHint: "No system with that ID. List them with: grimoire-cli systems list");

    internal RequestInformation FactionsRequest(string id) => _client.Api.Api.Systems[id].Factions.ToGetRequestInformation();

    /// <summary>
    /// PATCH /api/systems/{id}. The generated builder is used for the URL, method and
    /// path parameter only; its request model would transmit unknown keys
    /// (IAdditionalDataHolder), so the validated raw body replaces the content and
    /// reaches the server byte-for-byte. Returns the raw response — {"status":"ok"},
    /// which confirms nothing about what changed.
    /// </summary>
    public async Task<string> UpdateAsync(string id, string rawBody)
    {
        var info = _client.Api.Api.Systems[id].ToPatchRequestInformation(
            new Generated.Models.GameSystemUpdate());
        info.SetStreamContent(new MemoryStream(Encoding.UTF8.GetBytes(rawBody)), "application/json");
        return await _client.SendAsync(
            info,
            permissionHint: "the gm or admin role",
            notFoundHint: "No system with that ID. List them with: grimoire-cli systems list");
    }

    /// <summary>DELETE /api/systems/{id}. Only an empty system; the 409 names what is left.</summary>
    public async Task<string> DeleteAsync(string id)
        => await _client.SendAsync(DeleteRequest(id), permissionHint: "the gm or admin role",
            notFoundHint: "No system with that ID. List them with: grimoire-cli systems list");

    internal RequestInformation DeleteRequest(string id) => _client.Api.Api.Systems[id].ToDeleteRequestInformation();

    /// <summary>
    /// POST /api/systems/bulk. One transaction, skip-and-continue: an unresolved id
    /// or a rejected item goes to errors and the rest still apply. Tag creation is
    /// serialised here, which per-item concurrent PATCHes could not do.
    /// </summary>
    public async Task<string> BatchUpdateAsync(string rawBody)
    {
        var info = _client.Api.Api.Systems.Bulk.ToPostRequestInformation(
            new Generated.Models.GameSystemBulkUpdate());
        info.SetStreamContent(new MemoryStream(Encoding.UTF8.GetBytes(rawBody)), "application/json");
        return await _client.SendAsync(info, permissionHint: "the gm or admin role");
    }

    /// <summary>POST /api/systems/bulk/tags. Additive: it never removes a tag.</summary>
    public async Task<string> BatchTagAsync(string rawBody)
    {
        var info = _client.Api.Api.Systems.Bulk.Tags.ToPostRequestInformation(
            new Generated.Models.BulkAddTags());
        info.SetStreamContent(new MemoryStream(Encoding.UTF8.GetBytes(rawBody)), "application/json");
        return await _client.SendAsync(info, permissionHint: "the gm or admin role");
    }

    /// <summary>GET /api/systems/{id}/cover. Bytes: folder art if the library has
    /// any, otherwise the uploaded cover; 404 when it has neither.</summary>
    public async Task<Stream> CoverAsync(string id)
    {
        var info = _client.Api.Api.Systems[id].Cover.ToGetRequestInformation();
        return await _client.SendStreamAsync(info);
    }

    /// <summary>POST /api/systems/{id}/cover. One multipart part named "file".</summary>
    public async Task<string> UploadCoverAsync(string id, string filePath)
        => await _client.SendUploadAsync(UploadCoverRequest(id, FileUpload.Open(filePath), filePath), permissionHint: "the gm or admin role");

    internal Microsoft.Kiota.Abstractions.RequestInformation UploadCoverRequest(string id, Stream file, string filePath)
        => FileUpload.Request(b => _client.Api.Api.Systems[id].Cover.ToPostRequestInformation(b), FileUpload.Body(file, filePath, MimeForExtension(filePath)));

    /// <summary>
    /// The content type the server checks `file.content_type` against. Unknown
    /// extensions send octet-stream and let the server refuse — which types are
    /// acceptable is its policy, not ours. Internal so a test can pin the map.
    /// </summary>
    internal static string MimeForExtension(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => "application/octet-stream",
    };

    /// <summary>DELETE /api/systems/{id}/cover. Removes the upload only; folder
    /// art is library-managed. Raw {"status":"ok"}.</summary>
    public async Task<string> DeleteCoverAsync(string id)
    {
        var info = _client.Api.Api.Systems[id].Cover.ToDeleteRequestInformation();
        return await _client.SendAsync(info, permissionHint: "the gm or admin role");
    }

    /// <summary>
    /// POST /api/systems/{id}/cover/from-source. Copies the chosen bytes in as
    /// an upload does, so a folder cover.* still wins
    /// (routers/systems/covers.py:161-181).
    /// </summary>
    // No notFoundHint: this route has two independent 404 sources — the system
    // lookup, and load_source_image's per-source-type messages ("Book not
    // found", "That book has no cover thumbnail", etc.) — and a hint would
    // replace the server's discriminating body with one that cannot tell them
    // apart.
    public async Task<string> CoverFromSourceAsync(string id, string sourceType, string sourceId)
    {
        var body = new Generated.Models.SystemCoverSourceIn { SourceType = sourceType, SourceId = sourceId };
        var info = _client.Api.Api.Systems[id].Cover.FromSource.ToPostRequestInformation(body);
        return await _client.SendAsync(
            info,
            permissionHint: "the gm or admin role");
    }

    /// <summary>
    /// GET /api/systems/{id}/book-folders. Lists folders that have been tagged;
    /// a folder on disk with no tags has no record and does not appear. Tags come
    /// back in display casing.
    /// </summary>
    public async Task<string> BookFoldersAsync(string id)
    {
        var info = _client.Api.Api.Systems[id].BookFolders.ToGetRequestInformation();
        return await _client.SendAsync(
            info,
            notFoundHint: "No system with that ID. List them with: grimoire-cli systems list");
    }

    /// <summary>
    /// PATCH /api/systems/{id}/book-folders. Replaces the folder's tags, creating
    /// the record if the path has none. The validated raw body reaches the server
    /// byte-for-byte, as the update commands do. Tags echo back as internal keys.
    /// </summary>
    public async Task<string> SetBookFolderAsync(string id, string rawBody)
    {
        var info = _client.Api.Api.Systems[id].BookFolders.ToPatchRequestInformation(
            new Generated.Models.BookFolderUpdate());
        info.SetStreamContent(new MemoryStream(Encoding.UTF8.GetBytes(rawBody)), "application/json");
        return await _client.SendAsync(info, permissionHint: "the gm or admin role");
    }

    /// <summary>
    /// DELETE /api/systems/{id}/book-folders. The path travels as a query
    /// parameter rather than a body. Removes the record; a path with no record is
    /// a 404.
    /// </summary>
    public async Task<string> DeleteBookFolderAsync(string id, string path)
    {
        var info = _client.Api.Api.Systems[id].BookFolders.ToDeleteRequestInformation(
            c => c.QueryParameters.Path = path);
        return await _client.SendAsync(
            info,
            permissionHint: "the gm or admin role",
            notFoundHint: "No book folder at that path. List them with: grimoire-cli systems books folders list --id <id>");
    }
}
