using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Features.Campaigns.Queries.GetAllActive;
using DonationHub.Application.Features.Campaigns.Queries.GetAllSuccess;
using DonationHub.Application.Options;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Infrastructure.Persistence.Cache;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DonationHub.Application.Test.Features.Campaigns.GetAllForAdmin;

// Uses the real CacheService and the real handlers. Only the database is replaced:
// GetPagedResultAsync is the call that runs the SQL, so counting it counts the database reads.
public sealed class AdminCampaignListsCacheTests
{
    private readonly Mock<IBaseRepository<Campaign>> _repository = new();
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly MemoryDistributedCache _distributedCache = new(Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()));
    private readonly CacheService _cache;

    public AdminCampaignListsCacheTests()
    {
        _cache = new CacheService(
            _distributedCache,
            Microsoft.Extensions.Options.Options.Create(new CacheOptions { AbsoluteMinutes = 5, SlidingSeconds = 30 }),
            NullLogger<CacheService>.Instance);

        _repository.Setup(r => r.GetAll()).Returns(() => Array.Empty<Campaign>().AsQueryable());
        _repository
            .Setup(r => r.GetPagedResultAsync(
                It.IsAny<IQueryable<CampaignForStaffDto>>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new PagedResult<CampaignForStaffDto> { Items = [] });
    }


    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AdminList_WhenCalledTwice_ReadsDatabaseOnce(bool active)
    {
        // Act
        var first = await GetListAsync(active);
        var second = await GetListAsync(active);

        // Assert
        second.Should().BeEquivalentTo(first);
        VerifyDatabaseReads(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AdminList_WhenPageDiffers_CachesEachPageSeparately(bool active)
    {
        // Act
        await GetListAsync(active, page: 1);
        await GetListAsync(active, page: 2);

        // Assert
        VerifyDatabaseReads(2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AdminList_AfterCampaignListsInvalidated_ReadsDatabaseAgain(bool active)
    {
        // Arrange
        var stale = await GetListAsync(active);

        // Act
        await _cache.InvalidateGroupAsync(CacheGroups.CampaignLists, CancellationToken.None);
        var fresh = await GetListAsync(active);

        // Assert
        fresh.Should().NotBeSameAs(stale);
        VerifyDatabaseReads(2);
    }

    [Fact]
    public void AdminAndPublicLists_WithSameFilters_UseDifferentKeys()
    {
        // Act
        string[] keys =
        [
            CacheKeys.ActiveCampaignsListForAdmin(new(1, 20, null, null, null, false)),
            CacheKeys.SuccessCampaignsListForAdmin(new(1, 20, null, null, null, false)),
            CacheKeys.ActiveCampaignsList(new(PreferredLanguage.en, 1, 20, null, null, null, false)),
            CacheKeys.SuccessCampaignsList(new(PreferredLanguage.en, 1, 20, null, null, null, false))
        ];

        // Assert
        keys.Should().OnlyHaveUniqueItems();
    }

    private async Task<PagedResult<CampaignForStaffDto>> GetListAsync(bool active, int? page = null)
    {
        // A new handler per call, like a new HTTP request. Only the cache is shared.
        var result = active
            ? await new GetAllActiveCampaignsForAdminQueryHandler(_repository.Object, _timeProvider, _cache)
                .Handle(new GetAllActiveCampaignsForAdminQuery(page, null, null, null, null, false), CancellationToken.None)
            : await new GetAllSuccessCampaignForAdminQueryHandler(_repository.Object, _timeProvider, _cache)
                .Handle(new GetAllSuccessCampaignForAdminQuery(page, null, null, null, null, false), CancellationToken.None);

        result.Success.Should().BeTrue();
        return result.Data!;
    }

    private void VerifyDatabaseReads(int count) =>
        _repository.Verify(
            r => r.GetPagedResultAsync(
                It.IsAny<IQueryable<CampaignForStaffDto>>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Exactly(count));
}
