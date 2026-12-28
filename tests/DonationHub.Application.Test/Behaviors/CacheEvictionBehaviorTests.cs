using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Features.Categories.Commands.Create;
using DonationHub.Application.Features.Donations.Commands.MarkSucceeded;
using DonationHub.Application.Shared.Caching;
using DonationHub.Application.Test.Features.Donations;
using DonationHub.Domain.Entities;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DonationHub.Application.Test.Behaviors;

public class CacheEvictionBehaviorTests
{
    private static readonly CreateCategoryCommand CreateCategory = new("الصحة", "Health", "وصف", "Description");

    private readonly List<string> _calls = [];
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICacheService> _cache = new();
    private readonly Mock<IBaseRepository<Category>> _categories = new();
    private readonly Mock<IBaseRepository<Donation>> _donations = new();
    private readonly Mock<ICampaignRepository> _campaigns = new();
    private readonly Mock<IReceiptNumberGenerator> _receipts = new();

    public CacheEvictionBehaviorTests()
    {
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("save")).ReturnsAsync(1);
        _unitOfWork.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _calls.Add("commit")).Returns(Task.CompletedTask);
        _cache.Setup(x => x.InvalidateGroupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string group, CancellationToken _) => _calls.Add($"evict {group}")).Returns(Task.CompletedTask);
        _cache.Setup(x => x.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, CancellationToken _) => _calls.Add($"evict {key}")).Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task Command_WhenSucceeded_EvictsAfterSave()
    {
        var result = await SendAsync(CreateCategory);

        result.Success.Should().BeTrue();
        _calls.Should().Equal("save", $"evict {CacheGroups.Categories}");
    }

    [Fact]
    public async Task Command_WhenSaveFails_DoesNotEvict()
    {
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Save failed"));

        var act = () => SendAsync(CreateCategory);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _calls.Should().BeEmpty();
    }

    [Fact]
    public async Task Transaction_WhenSucceeded_EvictsAfterCommit()
    {
        var now = DateTimeOffset.UtcNow;
        var campaign = DonationTestData.CreateCampaign(now);
        var donation = DonationTestData.CreateDonation(campaign, Guid.NewGuid(), 25m, now);
        _donations.Setup(x => x.GetByIdAsync(donation.Id, It.IsAny<CancellationToken>())).ReturnsAsync(donation);
        _campaigns.Setup(x => x.GetByIdAsync(campaign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(campaign);
        _campaigns.Setup(x => x.IncreaseRaisedAmountAsync(campaign.Id, 25m, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _receipts.Setup(x => x.NextAsync(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("DN-2026-000042");

        var result = await SendAsync(new MarkDonationSucceededCommand(donation.Id));

        result.Success.Should().BeTrue();
        _calls.Take(2).Should().Equal("save", "commit");
        _calls.Skip(2).Should().BeEquivalentTo(
            CacheKeys.CampaignDetailsForAllLanguages(campaign.Id)
                .Append(CacheGroups.CampaignLists)
                .Select(entry => $"evict {entry}"));
    }

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        services.AddApplicationServices();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(_unitOfWork.Object);
        services.AddSingleton(_cache.Object);
        services.AddSingleton(_categories.Object);
        services.AddSingleton(_donations.Object);
        services.AddSingleton(_campaigns.Object);
        services.AddSingleton(_receipts.Object);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }
}
