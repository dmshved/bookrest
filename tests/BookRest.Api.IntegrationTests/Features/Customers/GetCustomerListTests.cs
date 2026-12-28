using System.Buffers.Text;
using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Api.IntegrationTests.Infrastructure.Helpers;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;
using Microsoft.AspNetCore.Mvc;
using NodaTime;

namespace BookRest.Api.IntegrationTests.Features.Customers;

[Collection(IntegrationTestCollection.Name)]
public class GetCustomerListTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public GetCustomerListTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public static TheoryData<string> InvalidCursors => new()
    {
        "invalid",
        "!!!",
        Base64Url.EncodeToString("not-a-json"u8),
        CreatedAtCursor.Encode(new CreatedAtCursor(DateTimeOffset.UtcNow, Guid.NewGuid()))
    };

    /// <summary>
    /// Reads the response message and returns the customer list cursor page.
    /// </summary>
    /// <param name="responseMessage">The HTTP response message to read.</param>
    /// <returns>The customer page and its pagination metadata.</returns>
    private static async Task<CursorPage<CustomerListItemResponseDto>> ReadPageAsync(HttpResponseMessage responseMessage)
    {
        // In case request was failed, terminate the test and provide the status code and response body
        Assert.True(
            responseMessage.IsSuccessStatusCode,
            $"Response was unsuccessful: '{(int)responseMessage.StatusCode}' - {await responseMessage.Content.ReadAsStringAsync()}");

        return (await responseMessage.Content.ReadFromJsonAsync<CursorPage<CustomerListItemResponseDto>>())!;
    }

    private static async Task<(List<CustomerListItemResponseDto> Data, int PagesCount)> WalkAsync(
        HttpClient httpClient,
        string search,
        int pageSize,
        string? sortDirection = null)
    {
        var data = new List<CustomerListItemResponseDto>();
        string? cursor = null;
        var pagesCount = 0;

        do
        {
            var httpResponse = await httpClient.GetCustomerListAsync(
                search: search,
                pageSize: pageSize,
                sortDirection: sortDirection,
                sortBy: null,
                cursor: cursor);

            var page = await ReadPageAsync(httpResponse);

            data.AddRange(page.Data);
            cursor = page.NextCursor;
            pagesCount++;

            // A safeguard against an infinite loop: if the number of pages exceeds 50, the test will fail
            Assert.True(pagesCount < 50, "Pagination is looping.");
        } while (cursor != null);

        return (data, pagesCount);
    }

    // Ordering and data

    [Fact]
    public async Task GetCustomerList_WhenRequestingListByDefault_ShouldReturnNewestRecordsFirst()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var customers = await _factory.RegisterCustomersAsync(tag: tag, count: 3);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: tag);
        var page = await ReadPageAsync(listResponse);

        var customerIds = customers.Select(c => c.UserId).Reverse();
        var pageIds = page.Data.Select(ci => ci.UserId);
        // Check the tagged customers are in the pagination data
        Assert.Equal(customerIds, pageIds);
        Assert.False(page.HasMore);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task GetCustomerList_WhenRequestingList_ShouldReturnCustomerInfo()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        // Single() is a safety net, in case there is multiple customers - the exception will be thrown
        var customer = (await _factory.RegisterCustomersAsync(tag: tag, count: 1)).Single();

        var listResponse = await viewer.Client.GetCustomerListAsync(search: tag);
        var page = await ReadPageAsync(listResponse);
        var item = Assert.Single(page.Data);

        Assert.Equal(customer.UserId, item.UserId);
        Assert.Equal(customer.UserName, item.UserName);
        Assert.Equal(customer.Email, item.Email);
        Assert.True(item.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
    }

    [Fact]
    public async Task GetCustomerList_WhenRequestingList_ShouldReturnEmailsInLowerCase()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var registerResponse = await _factory.CreateClient().PostRegisterCustomerAsync(
            userName: $"user-{tag}",
            email: $"{tag}.User@gmail.com");
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: tag);
        var page = await ReadPageAsync(listResponse);
        var item = Assert.Single(page.Data);

        Assert.Equal($"{tag}.user@gmail.com", item.Email);
    }

    // Pagination

    [Theory]
    [InlineData("asc")]
    [InlineData("desc")]
    public async Task GetCustomerList_WhenIteratingAllPages_ShouldReturnEveryCustomerOnce(string sortDirection)
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var customers = await _factory.RegisterCustomersAsync(tag: tag, count: 7);
        var customerIds = customers.Select(c => c.UserId).ToList();

        var (data, pagesCount) = await WalkAsync(
            httpClient: viewer.Client,
            search: tag,
            pageSize: 3,
            sortDirection: sortDirection);

        // 7 customers, 3 pages
        Assert.Equal(3, pagesCount);
        // Check each customer occur exactly one time
        Assert.Equal(sortDirection == "asc" ? customerIds : Enumerable.Reverse(customerIds), data.Select(i => i.UserId));
    }

    [Fact]
    public async Task GetCustomerList_WhenLastPageIsFull_ShouldNotReturnNextCursor()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        await _factory.RegisterCustomersAsync(tag: tag, count: 4);

        var (data, pagesCount) = await WalkAsync(viewer.Client, search: tag, pageSize: 2);

        Assert.Equal(4, data.Count);
        Assert.Equal(2, pagesCount);
    }

    [Fact]
    public async Task GetCustomerList_WhenNothingMatchesTheTag_ShouldReturnEmptyPage()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();

        var listResponse = await viewer.Client.GetCustomerListAsync(search: TestDataGenerator.GenerateTag());
        var page = await ReadPageAsync(listResponse);

        Assert.Empty(page.Data);
        Assert.Null(page.NextCursor);
        Assert.False(page.HasMore);
    }

    [Fact]
    public async Task GetCustomerList_WhenCustomerWasAddedBetweenPages_ShouldNotShiftOrDuplicate()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var originalCustomers = await _factory.RegisterCustomersAsync(tag: tag, count: 4);

        var firstListResponse = await viewer.Client.GetCustomerListAsync(search: tag, pageSize: 2);
        var firstPage = await ReadPageAsync(firstListResponse);
        var addedCustomer = (await _factory.RegisterCustomersAsync(tag: tag, count: 1, startIndex: 5)).Single();
        var secondListResponse = await viewer.Client.GetCustomerListAsync(search: tag, pageSize: 2, cursor: firstPage.NextCursor);
        var secondPage = await ReadPageAsync(secondListResponse);

        // Combine data from 2 pages
        var seenCustomers = firstPage.Data.Concat(secondPage.Data).Select(item => item.UserId).ToList();
        Assert.Equal(seenCustomers.Count, seenCustomers.Distinct().Count());
        Assert.Equal(originalCustomers.Select(c => c.UserId).Order(), seenCustomers.Order());
        Assert.DoesNotContain(addedCustomer.UserId, seenCustomers);

        var freshListResponse = await viewer.Client.GetCustomerListAsync(search: tag, pageSize: 2);
        var freshPage = await ReadPageAsync(freshListResponse);
        Assert.Equal(addedCustomer.UserId, freshPage.Data[0].UserId);
    }

    [Fact]
    public async Task GetCustomerList_WhenCustomersCreatedAtTheSameMoment_ShoulReturnPaginationDataWithoutProblems()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var customers = await _factory.RegisterCustomersAsync(tag: tag, count: 5);
        var customerIds = customers.Select(c => c.UserId).ToList();
        await _factory.SetCustomersCreatedAtAsync(customerIds, Instant.FromUtc(2026, 1, 1, 12, 0));

        var descending = await WalkAsync(httpClient: viewer.Client, search: tag, pageSize: 2, sortDirection: "desc");
        var ascending = await WalkAsync(httpClient: viewer.Client, search: tag, pageSize: 2, sortDirection: "asc");

        var descendingIds = descending.Data.Select(i => i.UserId).ToList();
        var ascendingIds = ascending.Data.Select(i => i.UserId).ToList();
        // Each customer occures exactly once
        Assert.Equal(customerIds.Order(), descendingIds.Order());
        // A single total order
        Assert.Equal(descendingIds, Enumerable.Reverse(ascendingIds));
    }

    // Search

    [Fact]
    public async Task GetCustomerList_WhenSearchingByUserName_ShouldMatchIgnoringCase()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var customers = await _factory.RegisterCustomersAsync(tag: tag, count: 2);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: tag.ToUpperInvariant());
        var page = await ReadPageAsync(listResponse);

        Assert.Equal(customers.Count, page.Data.Count);
    }

    [Fact]
    public async Task GetCustomerList_WhenSearchingByEmail_ShouldMatch()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var registerResponse = await _factory.CreateClient().PostRegisterCustomerAsync(email: $"{tag}-mail@gmail.com");
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: tag);
        var page = await ReadPageAsync(listResponse);

        var item = Assert.Single(page.Data);
        Assert.Equal($"{tag}-mail@gmail.com", item.Email);
    }

    [Fact]
    public async Task GetCustomerList_WhenSearchTermContainsWildCard_ShoulTreatAsRegularText()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        await _factory.RegisterCustomersAsync(tag: tag, count: 2);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: $"{tag}%");
        var page = await ReadPageAsync(listResponse);

        Assert.Empty(page.Data);
    }

    [Fact]
    public async Task GetCustomerList_WhenSearching_ShoulPaginateOnlyMatchedRecords()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var customers = await _factory.RegisterCustomersAsync(tag: tag, count: 5);
        var customerIds = customers.Select(c => c.UserId).ToList();

        var (data, _) = await WalkAsync(viewer.Client, search: tag, pageSize: 2, sortDirection: "asc");

        Assert.Equal(customerIds, data.Select(i => i.UserId));
    }

    [Fact]
    public async Task GetCustomerList_WhenPaginating_ShoulNotInludeOwners()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var ownerResponse = await _factory.CreateClient().PostRegisterOwnerAsync(userName: $"{tag}-owner");
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: tag);
        var page = await ReadPageAsync(listResponse);

        Assert.Empty(page.Data);
    }

    [Fact]
    public async Task GetCustomerList_WhenCustomerProfileUpdated_ShoulShowUpdatedProfileOnPage()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var newName = $"{tag}-renamed";
        var updateResponse = await customer.Client.PutUpdateCustomerProfileAsync(userName: newName);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: newName);
        var page = await ReadPageAsync(listResponse);

        var authResponse = customer.AuthResponse;
        var item = Assert.Single(page.Data);
        Assert.Equal(authResponse.UserId, item.UserId);
    }

    // Validation

    [Theory]
    [InlineData("sortBy=userName")]
    [InlineData("sortDirection=diagonal")]
    [InlineData("sortDirection=5")]
    public async Task GetCustomerList_WhenInvalidQuery_ShouldReturn400BadRequest(string queryString)
    {
        var viewer = await _factory.CreateCustomerViewerAsync();

        var pagingResponse = await viewer.Client.GetAsync($"{CustomersHttpClientExtensions.BaseUrl}?{queryString}");

        Assert.Equal(HttpStatusCode.BadRequest, pagingResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerList_WhenSearchTermIsTooLong_ShouldReturn400BadRequest()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var longSearchTerm = new string('x', PaginationLimits.MaxSearchLength + 1);

        var pagingResponse = await viewer.Client.GetCustomerListAsync(search: longSearchTerm);

        Assert.Equal(HttpStatusCode.BadRequest, pagingResponse.StatusCode);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("!!!")]
    public async Task GetCustomerList_WhenInvalidCursor_ShouldReturn400BadRequestAndInvalidCursorError(string invalidCursor)
    {
        var viewer = await _factory.CreateCustomerViewerAsync();

        var pagingResponse = await viewer.Client.GetCustomerListAsync(cursor: invalidCursor);

        Assert.Equal(HttpStatusCode.BadRequest, pagingResponse.StatusCode);
        var problemDetails = await pagingResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Pagination.InvalidCursor", problemDetails!.Errors.Keys);
    }

    [Fact]
    public async Task GetCustomerList_WhenPageSizeIsMaximum_ShouldPaginateWithoutErros()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var tag = TestDataGenerator.GenerateTag();

        var pagingResponse = await viewer.Client.GetCustomerListAsync(search: tag, pageSize: PaginationLimits.MaxPageSize);

        Assert.Equal(HttpStatusCode.OK, pagingResponse.StatusCode);
    }

    // Authorization

    [Fact]
    public async Task GetCustomerList_WhenAccessTokenIsNotProvided_ShouldReturn401Unauthorized()
    {
        var pagingResponse = await _factory.CreateClient().GetCustomerListAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, pagingResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerList_WhenCallerIsCustomer_ShouldReturn403Forbidden()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var pagingResponse = await customer.Client.GetCustomerListAsync();

        Assert.Equal(HttpStatusCode.Forbidden, pagingResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerList_WhenCallerIsOwner_ShouldReturn403Forbidden()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var pagingResponse = await owner.Client.GetCustomerListAsync();

        Assert.Equal(HttpStatusCode.Forbidden, pagingResponse.StatusCode);
    }
}
