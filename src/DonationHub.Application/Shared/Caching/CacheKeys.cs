using DonationHub.Application.Features.Campaigns.Queries.GetAllActive;
using DonationHub.Application.Features.Campaigns.Queries.GetAllSuccess;
using DonationHub.Application.Features.Campaigns.Queries.GetById;
using DonationHub.Application.Features.Categories.Queries.GetAll;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Enums;

namespace DonationHub.Application.Shared.Caching;

public static class CacheKeys
{
    private const string CampaignsPrefix = "campaigns";
    private const string CategoriesPrefix = "categories";
    private const string EmptyValue = "none";

    public static string CampaignDetails(GetCampaignByIdQuery query) =>
        CampaignDetails(query.Id, query.Language);

    private static string CampaignDetails(Guid campaignId, PreferredLanguage language) =>
        $"{CampaignsPrefix}:details:{language}:{campaignId}";

    public static IReadOnlyList<string> CampaignDetailsForAllLanguages(Guid campaignId) =>
        Enum.GetValues<PreferredLanguage>()
            .Select(language => CampaignDetails(campaignId, language))
            .ToList();

    public static string ActiveCampaignsList(GetAllActiveCampaignsQuery query) =>
        $"{CampaignsPrefix}:list:{query.Language}:" +
        ListParameters(query.Page, query.PageSize, query.Search, query.CategoryId, query.SortBy, query.Descending);

    public static string SuccessCampaignsList(GetAllSuccessCampaignsQuery query) =>
        $"{CampaignsPrefix}:success:{query.Language}:" +
        ListParameters(query.Page, query.PageSize, query.Search, query.CategoryId, query.SortBy, query.Descending);

    public static string ActiveCampaignsListForAdmin(GetAllActiveCampaignsForAdminQuery query) =>
        $"{CampaignsPrefix}:admin:list:" +
        ListParameters(query.Page, query.PageSize, query.Search, query.CategoryId, query.SortBy, query.Descending);

    public static string SuccessCampaignsListForAdmin(GetAllSuccessCampaignForAdminQuery query) =>
        $"{CampaignsPrefix}:admin:success:" +
        ListParameters(query.Page, query.PageSize, query.Search, query.CategoryId, query.SortBy, query.Descending);

    public static string CategoriesList(CategoriesListQuery query) =>
        $"{CategoriesPrefix}:list:{query.Language}";

    public static string CategoriesListForAdmin() => $"{CategoriesPrefix}:admin:list";

    private static string ListParameters(
        int? page, int? pageSize, string? search, Guid? categoryId, string? sortBy, bool descending) =>
        $"page={Page(page)}:size={PageSize(pageSize)}:cat={categoryId?.ToString() ?? EmptyValue}" +
        $":search={Text(search)}:sort={Text(sortBy)}:desc={descending.ToString().ToLowerInvariant()}";

    private static int Page(int? page) =>
        page is null || page < PagedResult<object>.DefaultPageNumber
            ? PagedResult<object>.DefaultPageNumber
            : page.Value;

    private static int PageSize(int? pageSize) =>
        pageSize is null
            ? PagedResult<object>.MinPageSize
            : Math.Clamp(pageSize.Value, PagedResult<object>.MinPageSize, PagedResult<object>.MaxPageSize);

    private static string Text(string? value) =>
        string.IsNullOrWhiteSpace(value) ? EmptyValue : value.Trim().ToLowerInvariant();
}
