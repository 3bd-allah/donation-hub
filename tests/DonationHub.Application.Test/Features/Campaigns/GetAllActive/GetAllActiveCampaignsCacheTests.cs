using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Authorization;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Commands.Create;
using DonationHub.Application.Features.Campaigns.Commands.Delete;
using DonationHub.Application.Features.Campaigns.Commands.Update;
using DonationHub.Application.Features.Campaigns.Common;
using DonationHub.Application.Features.Campaigns.Queries.GetAllActive;
using DonationHub.Application.Features.Categories.Queries.IsExist;
using DonationHub.Application.Options;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Shared.Paged;
using DonationHub.Application.Shared.ResultPattern;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Domain.ValueObjects;
using DonationHub.Infrastructure.Persistence.Cache;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace DonationHub.Application.Test.Features.Campaigns.GetAllActive;

// Uses the real CacheService and the real handlers. Only the database is replaced:
// GetPagedResultAsync is the call that runs the SQL, so counting it counts the database reads.
public sealed class GetAllActiveCampaignsCacheTests
{
    private readonly List<Campaign> _database = [];
    private readonly Category _category = Category.Create("الصحة", "Health", null, null);
    private readonly DateTimeOffset _now = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IBaseRepository<Campaign>> _repository = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ICampaignAuthorizationService> _authorization = new();
    private readonly FakeTimeProvider _timeProvider;
    private readonly MemoryDistributedCache _distributedCache = new(Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions()));
    private readonly CacheService _cache;

    public GetAllActiveCampaignsCacheTests()
    {
        _timeProvider = new FakeTimeProvider(_now);
        _cache = new CacheService(
            _distributedCache,
            Microsoft.Extensions.Options.Options.Create(new CacheOptions { AbsoluteMinutes = 5, SlidingSeconds = 30 }),
            NullLogger<CacheService>.Instance);

        _repository.Setup(r => r.GetAll()).Returns(() => _database.AsQueryable());
        _repository
            .Setup(r => r.GetPagedResultAsync(
                It.IsAny<IQueryable<CampaignDto>>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<CampaignDto> query, int? page, int? size, CancellationToken _) =>
            {
                var items = query.ToList();
                return new PagedResult<CampaignDto>
                {
                    Items = items,
                    PageNumber = page,
                    PageSize = size,
                    TotalCount = items.Count
                };
            });
        _repository
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Guid id, CancellationToken _) => ValueTask.FromResult(_database.SingleOrDefault(c => c.Id == id)));
        _repository.Setup(r => r.Add(It.IsAny<Campaign>())).Callback<Campaign>(Store);
        _repository.Setup(r => r.Delete(It.IsAny<Campaign>())).Callback<Campaign>(c => _database.Remove(c));

        _mediator
            .Setup(m => m.Send(
                It.Is<IRequest<RequestResponse>>(r => r.GetType() == typeof(IsCategoryExistQuery)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RequestResponse.Ok());
        _authorization.Setup(a => a.CanManageAsync(It.IsAny<Campaign>())).ReturnsAsync(true);

        Store(Campaign.Create(
            "حملة", "Campaign", "وصف", "Description", new Money(1000m, "USD"),
            _now.AddDays(30), _category.Id, null, Guid.NewGuid(), _now));
    }


    [Fact]
    public async Task GetAllActive_WhenCalledTwice_ReadsDatabaseOnce()
    {
        // Act
        var first = await GetListAsync(PreferredLanguage.en);
        var second = await GetListAsync(PreferredLanguage.en);

        // Assert
        first.Items.Should().ContainSingle();
        second.Should().BeEquivalentTo(first);
        VerifyDatabaseReads(1);
    }

    [Fact]
    public async Task GetAllActive_WhenLanguageDiffers_CachesEachLanguageSeparately()
    {
        // Act
        var arabic = await GetListAsync(PreferredLanguage.ar);
        var english = await GetListAsync(PreferredLanguage.en);
        var arabicAgain = await GetListAsync(PreferredLanguage.ar);
        var englishAgain = await GetListAsync(PreferredLanguage.en);

        // Assert
        arabic.Items.Single().Title.Should().Be("حملة");
        english.Items.Single().Title.Should().Be("Campaign");
        arabicAgain.Items.Single().Title.Should().Be("حملة");
        englishAgain.Items.Single().Title.Should().Be("Campaign");
        VerifyDatabaseReads(2);
    }

    [Fact]
    public async Task GetAllActive_WhenPageDiffers_CachesEachPageSeparately()
    {
        // Act
        await GetListAsync(PreferredLanguage.en, page: 1);
        await GetListAsync(PreferredLanguage.en, page: 2);

        // Assert
        VerifyDatabaseReads(2);
    }

    [Fact]
    public async Task GetAllActive_AfterUpdate_ReturnsNewTitleInBothLanguages()
    {
        // Arrange: both languages are cached
        await GetListAsync(PreferredLanguage.en);
        await GetListAsync(PreferredLanguage.ar);
        var campaign = _database.Single();
        var evictions = new CacheEvictions(_cache);
        var handler = new UpdateCampaignCommandHandler(
            _mediator.Object, _repository.Object, _timeProvider, _authorization.Object, evictions);

        // Act
        var result = await handler.Handle(
            new UpdateCampaignCommand(
                campaign.Id, "حملة معدلة", "Updated campaign", "وصف", "Description", 1000m, "USD",
                _now.AddDays(30), _category.Id, null, campaign.RowVersion),
            CancellationToken.None);
        await evictions.RunAsync();

        // Assert
        result.Success.Should().BeTrue();
        (await GetListAsync(PreferredLanguage.en)).Items.Single().Title.Should().Be("Updated campaign");
        (await GetListAsync(PreferredLanguage.ar)).Items.Single().Title.Should().Be("حملة معدلة");
        VerifyDatabaseReads(4);
    }

    [Fact]
    public async Task GetAllActive_AfterCreate_ReturnsNewCampaign()
    {
        // Arrange
        await GetListAsync(PreferredLanguage.en);
        var evictions = new CacheEvictions(_cache);
        var handler = new CreateCampaignCommandHandler(
            _mediator.Object, _repository.Object, Mock.Of<ICurrentUser>(), _timeProvider, evictions);

        // Act
        var result = await handler.Handle(
            new CreateCampaignCommand(
                "حملة جديدة", "New campaign", "وصف", "Description", 500m, "USD",
                _now.AddDays(10), _category.Id, null),
            CancellationToken.None);
        await evictions.RunAsync();

        // Assert
        result.Success.Should().BeTrue();
        (await GetListAsync(PreferredLanguage.en)).Items.Select(c => c.Title).Should().BeEquivalentTo("Campaign", "New campaign");
    }

    [Fact]
    public async Task GetAllActive_AfterDelete_NoLongerReturnsCampaign()
    {
        // Arrange
        await GetListAsync(PreferredLanguage.en);
        var evictions = new CacheEvictions(_cache);
        var handler = new DeleteCampaignCommandHandler(_repository.Object, _authorization.Object, evictions);

        // Act
        var result = await handler.Handle(new DeleteCampaignCommand(_database.Single().Id), CancellationToken.None);
        await evictions.RunAsync();

        // Assert
        result.Success.Should().BeTrue();
        (await GetListAsync(PreferredLanguage.en)).Items.Should().BeEmpty();
    }

    private void Store(Campaign campaign)
    {
        campaign.Category = _category;
        _database.Add(campaign);
    }

    private async Task<PagedResult<CampaignDto>> GetListAsync(PreferredLanguage language, int? page = null)
    {
        // A new handler per call, like a new HTTP request. Only the cache is shared.
        var handler = new GetAllActiveCampaignsQueryHandler(_repository.Object, _timeProvider, _cache);

        var result = await handler.Handle(
            new GetAllActiveCampaignsQuery(language, page, null, null, null, null, false),
            CancellationToken.None);

        result.Success.Should().BeTrue();
        return result.Data!;
    }

    private void VerifyDatabaseReads(int count) =>
        _repository.Verify(
            r => r.GetPagedResultAsync(
                It.IsAny<IQueryable<CampaignDto>>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Exactly(count));
}
