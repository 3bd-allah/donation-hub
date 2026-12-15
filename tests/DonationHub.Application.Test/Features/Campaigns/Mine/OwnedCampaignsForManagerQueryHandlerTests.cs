using DonationHub.Application.Abstractions.Authentication;
using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Campaigns.Queries.GetOwnedCampaignsManager;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Entities;
using DonationHub.Domain.ValueObjects;
using FluentAssertions;
using Moq;

namespace DonationHub.Application.Test.Features.Campaigns.Mine;

public class OwnedCampaignsForManagerQueryHandlerTests
{
    private readonly Mock<IBaseRepository<Campaign>> _repositoryMock = new();
    private readonly Mock<ICurrentUser> _currentUserMock = new();
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    private readonly DateTimeOffset _now =
        new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private OwnedCampaignsForManagerQueryHandler CreateHandler()
    {
        _timeProviderMock
            .Setup(x => x.GetUtcNow())
            .Returns(_now);

        return new OwnedCampaignsForManagerQueryHandler(
            _repositoryMock.Object,
            _currentUserMock.Object,
            _timeProviderMock.Object);
    }

    private void SetupRepository(IEnumerable<Campaign> campaigns)
    {
        _repositoryMock
            .Setup(x => x.GetAll())
            .Returns(campaigns.AsQueryable());

        // Execute the actual projection and filtering query passed by the handler.
        _repositoryMock
            .Setup(x => x.GetPagedResultAsync(
                It.IsAny<IQueryable<OwnedCampaignInfoDto>>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .Returns((
                IQueryable<OwnedCampaignInfoDto> query,
                int pageNumber,
                int pageSize,
                CancellationToken cancellationToken) =>
            {
                var items = query.ToList();

                return Task.FromResult(new PagedResult<OwnedCampaignInfoDto>
                {
                    Items = items,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalCount = items.Count
                });
            });
    }

    private Campaign CreateCampaign(
        Guid ownerId,
        Category category,
        string titleEn = "Test Campaign")
    {
        var campaign = Campaign.Create(
            titleAr: "حملة اختبار",
            titleEn: titleEn,
            descriptionAr: "وصف الحملة",
            descriptionEn: "Campaign description",
            goalAmount: new Money(1000, "EGP"),
            endDate: _now.AddDays(10),
            categoryId: category.Id,
            bannerFileName: "banner.jpg",
            createdByUserId: ownerId,
            utcNow: _now);

        // The handler reads the Category navigation property.
        campaign.Category = category;
        campaign.CreatedAt = _now.AddDays(-1);

        return campaign;
    }

    private static Category CreateCategory() =>
        Category.Create(
            nameAr: "التعليم",
            nameEn: "Education",
            descriptionAr: "وصف",
            descriptionEn: "Description");

    private static OwnedCampaignsForManagerQuery CreateQuery() =>
        new(
            Language: "en",
            Page: 1,
            PageSize: 20,
            Search: null,
            CategoryId: null,
            Status: null,
            SortBy: null,
            Descending: false);

    [Fact]
    public async Task Handle_ShouldReturnOnlyCampaignsOwnedByCurrentManager()
    {
        // Arrange
        var managerId = Guid.NewGuid();
        var anotherManagerId = Guid.NewGuid();
        var category = CreateCategory();

        var ownedCampaign1 = CreateCampaign(managerId, category, "Campaign 1");
        var ownedCampaign2 = CreateCampaign(managerId, category, "Campaign 2");
        var otherCampaign = CreateCampaign(anotherManagerId, category, "Other Campaign");

        SetupRepository(
        [
            ownedCampaign1,
            ownedCampaign2,
            otherCampaign
        ]);

        _currentUserMock
            .SetupGet(x => x.UserId)
            .Returns(managerId);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(CreateQuery(), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();

        result.Data.Items.Should().HaveCount(2);

        result.Data.Items
            .Select(x => x.Id)
            .Should()
            .BeEquivalentTo(
            [
                ownedCampaign1.Id,
                ownedCampaign2.Id
            ]);

        result.Data.Items
            .Should()
            .NotContain(x => x.Id == otherCampaign.Id);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyItems_WhenManagerOwnsNoCampaigns()
    {
        // Arrange
        var managerId = Guid.NewGuid();
        var anotherManagerId = Guid.NewGuid();
        var category = CreateCategory();

        var otherCampaign = CreateCampaign(anotherManagerId, category);

        SetupRepository([otherCampaign]);

        _currentUserMock
            .SetupGet(x => x.UserId)
            .Returns(managerId);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(CreateQuery(), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Items.Should().BeEmpty();
        result.Data.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldMapCampaignAndCategoryPropertiesCorrectly()
    {
        // Arrange
        var managerId = Guid.NewGuid();
        var category = CreateCategory();

        var campaign = CreateCampaign(
            managerId,
            category,
            titleEn: "Education Campaign");

        SetupRepository([campaign]);

        _currentUserMock
            .SetupGet(x => x.UserId)
            .Returns(managerId);

        var handler = CreateHandler();

        // Act
        var result = await handler.Handle(CreateQuery(), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();

        var item = result.Data.Items.Should().ContainSingle().Subject;

        item.Id.Should().Be(campaign.Id);
        item.TitleEn.Should().Be(campaign.TitleEn);
        item.TitleAr.Should().Be(campaign.TitleAr);
        item.DescriptionEn.Should().Be(campaign.DescriptionEn);
        item.DescriptionAr.Should().Be(campaign.DescriptionAr);

        item.CategoryNameEn.Should().Be(category.NameEn);
        item.CategoryNameAr.Should().Be(category.NameAr);

        item.GoalAmount.Should().Be(campaign.GoalAmount);
        item.RaisedAmount.Should().Be(campaign.RaisedAmount);
        item.Currency.Should().Be(campaign.RaisedAmount.Currency.ToString());

        item.Status.Should().Be(campaign.Status);
        item.CreatedAt.Should().Be(campaign.CreatedAt);
        item.EndDate.Should().Be(campaign.EndDate);

        item.ProgressPercent.Should().Be(campaign.ProgressPercent);
        item.DaysLeft.Should().Be(10);
    }

    [Fact]
    public async Task Handle_ShouldPassRequestedPaginationToRepository()
    {
        // Arrange
        var managerId = Guid.NewGuid();

        SetupRepository([]);

        _currentUserMock
            .SetupGet(x => x.UserId)
            .Returns(managerId);

        var handler = CreateHandler();

        var query = CreateQuery() with
        {
            Page = 2,
            PageSize = 30
        };

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(x => x.GetPagedResultAsync(
                It.IsAny<IQueryable<OwnedCampaignInfoDto>>(),
                2,
                30,
                CancellationToken.None),
            Times.Once);
    }
}
