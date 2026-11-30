using System;
using System.Linq;
using System.Text.Json;
using Emby.Server.Implementations.Data;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Extensions.Json;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Playlists;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.Item;

/// <summary>
/// Covers which playlists a user with an allowed tags rule can list. Playlists are not normally tagged,
/// so the owner and public access checks are the only way such a user sees them.
/// </summary>
public sealed class BaseItemRepositoryAllowedTagsPlaylistTests : SqliteDbTestFixture
{
    private const string PlaylistType = "MediaBrowser.Controller.Playlists.Playlist";

    private readonly BaseItemRepository _repository;
    private readonly User _user = new("user", "auth-provider", "reset-provider");
    private readonly Guid _otherUserId = Guid.NewGuid();

    private readonly Guid _ownPlaylist = Guid.NewGuid();
    private readonly Guid _publicPlaylist = Guid.NewGuid();
    private readonly Guid _privatePlaylist = Guid.NewGuid();

    public BaseItemRepositoryAllowedTagsPlaylistTests()
    {
        using (var ctx = CreateDbContext())
        {
            AddPlaylist(ctx, _ownPlaylist, _user.Id, false);
            AddPlaylist(ctx, _publicPlaylist, _otherUserId, true);
            AddPlaylist(ctx, _privatePlaylist, _otherUserId, false);
            ctx.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Fact]
    public void IncludeInheritedTags_KeepsOwnAndPublicPlaylists()
    {
        var ids = _repository.GetItemIdsList(new InternalItemsQuery(_user)
        {
            IncludeItemTypes = [BaseItemKind.Playlist],
            IncludeInheritedTags = ["Allowed"]
        });

        Assert.Equal(
            new[] { _ownPlaylist, _publicPlaylist }.Order(),
            ids.Order());
    }

    private static void AddPlaylist(JellyfinDbContext context, Guid id, Guid ownerId, bool openAccess)
    {
        var playlist = new Playlist
        {
            OwnerUserId = ownerId,
            OpenAccess = openAccess
        };

        context.BaseItems.Add(new BaseItemEntity
        {
            Id = id,
            Type = PlaylistType,
            Name = "Playlist",
            IsFolder = true,
            Data = JsonSerializer.Serialize(playlist, JsonDefaults.Options)
        });
    }
}
