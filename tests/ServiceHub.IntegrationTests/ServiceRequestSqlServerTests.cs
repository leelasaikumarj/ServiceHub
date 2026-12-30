using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Application.Quotations;
using ServiceHub.Domain.Catalogue;
using ServiceHub.Domain.Profiles;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Infrastructure.Identity;
using ServiceHub.Infrastructure.Persistence;
using DomainServiceRequest = ServiceHub.Domain.ServiceRequests.ServiceRequest;
using DomainQuotation = ServiceHub.Domain.Quotations.Quotation;
using ServiceHub.Domain.Quotations;

namespace ServiceHub.IntegrationTests;

public sealed partial class ServiceRequestSqlServerTests : IClassFixture<ServiceRequestSqlServerTests.TestApplication>, IDisposable
{
    private readonly TestApplication application;
    private readonly HttpClient client;

    public ServiceRequestSqlServerTests(TestApplication application)
    {
        this.application = application;
        client = application.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task CustomerCanCreateListAndReadOnlyOwnedRequests()
    {
        var owner = await application.CreateCustomerAsync();
        var other = await application.CreateCustomerAsync();
        try
        {
            var first = await CreateRequestAsync(owner, owner.ServiceId);
            var second = await CreateRequestAsync(owner, owner.ServiceId);
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Created, second.StatusCode);

            var firstRequest = await first.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            var secondRequest = await second.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(firstRequest);
            Assert.NotNull(secondRequest);
            Assert.NotEqual(firstRequest.Id, secondRequest.Id);
            Assert.Equal(firstRequest.CreatedAt.AddDays(7), firstRequest.ExpiresAt);
            Assert.Equal("Synthetic city", firstRequest.City);
            Assert.Equal("Synthetic locality", firstRequest.Locality);
            Assert.Equal("Synthetic state", firstRequest.State);
            Assert.Equal("500081", firstRequest.PostalCode);
            Assert.Equal("Synthetic landmark", firstRequest.Landmark);
            var stored = await application.ReadRequestAsync(firstRequest.Id);
            Assert.NotNull(stored);
            Assert.Equal(firstRequest.AddressLine, stored.AddressLine);
            Assert.Equal(firstRequest.City, stored.City);
            Assert.Equal(firstRequest.Locality, stored.Locality);
            Assert.Equal(firstRequest.State, stored.State);
            Assert.Equal(firstRequest.PostalCode, stored.PostalCode);
            Assert.Equal(firstRequest.Landmark, stored.Landmark);
            Assert.Equal(firstRequest.Latitude, stored.Latitude);
            Assert.Equal(firstRequest.Longitude, stored.Longitude);

            using var ownerRequest = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/service-requests", owner);
            var ownerResponse = await client.SendAsync(ownerRequest);
            Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
            var page = await ownerResponse.Content.ReadFromJsonAsync<Page<ServiceRequestInfo>>();
            Assert.Equal(2, page!.TotalRecords);
            Assert.All(page.Items, item => Assert.Equal("Open", item.Status));
            Assert.All(page.Items, item => Assert.Equal("Synthetic city", item.City));

            using var otherRequest = AuthorizedRequest(
                HttpMethod.Get, $"/api/v1/customer/service-requests/{firstRequest.Id}", other);
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(otherRequest)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
            await application.DeleteCustomerAsync(other);
        }
    }

    [Fact]
    public async Task CustomerCanCancelAnOpenRequestAndCannotCancelItTwice()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            var create = await CreateRequestAsync(owner, owner.ServiceId);
            var created = await create.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(created);

            using var cancel = AuthorizedRequest(
                HttpMethod.Patch, $"/api/v1/customer/service-requests/{created.Id}/cancel", owner);
            var response = await client.SendAsync(cancel);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var cancelled = await response.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.Equal("Cancelled", cancelled!.Status);
            Assert.NotNull(cancelled.CancelledAt);

            using var repeat = AuthorizedRequest(
                HttpMethod.Patch, $"/api/v1/customer/service-requests/{created.Id}/cancel", owner);
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(repeat)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task LegacyRequestWithoutAdditionalAddressFieldsRemainsReadable()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            var requestId = await application.InsertLegacyRequestAsync(owner);
            using var request = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/service-requests/{requestId}", owner);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(result);
            Assert.Equal("Synthetic legacy address", result.AddressLine);
            Assert.Null(result.City);
            Assert.Null(result.State);
            Assert.Null(result.PostalCode);
            Assert.Null(result.Landmark);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task RequestCreationRejectsInactiveServicesAndInvalidCoordinates()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            await application.SetServiceActiveAsync(owner.ServiceId, false);
            var inactive = await CreateRequestAsync(owner, owner.ServiceId);
            Assert.Equal(HttpStatusCode.BadRequest, inactive.StatusCode);

            await application.SetServiceActiveAsync(owner.ServiceId, true);
            using var invalid = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalid.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, latitude: 91m));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalid)).StatusCode);

            using var invalidLongitude = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalidLongitude.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, longitude: -181m));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidLongitude)).StatusCode);

            using var invalidPin = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalidPin.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, postalCode: "12345"));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidPin)).StatusCode);

            using var optionalPin = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            optionalPin.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, postalCode: null));
            Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(optionalPin)).StatusCode);

            using var missingCity = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            missingCity.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, city: " "));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(missingCity)).StatusCode);

            var missingService = await CreateRequestAsync(owner, Guid.NewGuid());
            Assert.Equal(HttpStatusCode.BadRequest, missingService.StatusCode);

            using var invalidType = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", owner);
            invalidType.Content = JsonContent.Create(application.ValidRequest(owner.ServiceId, requestType: "Other"));
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidType)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task CustomerEndpointRequiresCustomerRoleAndAuthentication()
    {
        using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/api/v1/customer/service-requests");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(anonymous)).StatusCode);

        var professional = await application.CreateCustomerAsync(AccountRoles.Professional);
        try
        {
            using var request = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/service-requests", professional);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(request)).StatusCode);
        }
        finally
        {
            await application.DeleteCustomerAsync(professional);
        }
    }

    [Fact]
    public async Task ExpiryProcessorClosesDueOpenRequestsOnlyOnce()
    {
        var owner = await application.CreateCustomerAsync();
        try
        {
            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), owner.ProfileId, owner.ServiceId, "A synthetic expired request",
                ServiceRequestType.KnownProblem, false, "Test address", "Test city", null, null, null, 17.4m, 78.4m,
                DateTimeOffset.UtcNow.AddDays(-8));
            Assert.False(request.TryCancel(DateTimeOffset.UtcNow));
            await application.InsertRequestAsync(request);

            var cancelled = DomainServiceRequest.Create(
                Guid.NewGuid(), owner.ProfileId, owner.ServiceId, "A synthetic cancelled request",
                ServiceRequestType.KnownProblem, false, "Test address", "Test city", null, null, null, 17.4m, 78.4m,
                DateTimeOffset.UtcNow.AddDays(-8));
            Assert.True(cancelled.TryCancel(cancelled.CreatedAt));
            await application.InsertRequestAsync(cancelled);

            var processor = application.Services.GetRequiredService<IServiceRequestExpiryProcessor>();
            Assert.Equal(1, await processor.CloseExpiredAsync(DateTimeOffset.UtcNow, CancellationToken.None));
            Assert.Equal(0, await processor.CloseExpiredAsync(DateTimeOffset.UtcNow, CancellationToken.None));
            var stored = await application.ReadRequestAsync(request.Id);
            Assert.Equal(ServiceRequestStatus.Closed, stored!.Status);
            Assert.NotNull(stored.ClosedAt);
            Assert.Equal(ServiceRequestStatus.Cancelled, (await application.ReadRequestAsync(cancelled.Id))!.Status);
        }
        finally
        {
            await application.DeleteCustomerAsync(owner);
        }
    }

    [Fact]
    public async Task CustomerQuotationsAreOwnerScopedAndProfessionalLocationsExcludePrivateAddress()
    {
        var owner = await application.CreateCustomerAsync();
        var other = await application.CreateCustomerAsync();
        var professionalA = await application.CreateProfessionalAsync(owner.ServiceId);
        var professionalB = await application.CreateProfessionalAsync(owner.ServiceId);
        try
        {
            var created = await CreateRequestAsync(owner, owner.ServiceId);
            var request = await created.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(request);

            using var available = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/requests", professionalA);
            var availableResponse = await client.SendAsync(available);
            Assert.Equal(HttpStatusCode.OK, availableResponse.StatusCode);
            using var availableJson = JsonDocument.Parse(await availableResponse.Content.ReadAsStringAsync());
            var availableItem = availableJson.RootElement.GetProperty("items").EnumerateArray()
                .Single(item => item.GetProperty("id").GetGuid() == request.Id);
            AssertSafeAddressField(availableItem, "addressLine");
            AssertSafeAddressField(availableItem, "landmark");
            Assert.False(availableItem.TryGetProperty("phoneNumber", out _));
            Assert.Equal("Synthetic locality", availableItem.GetProperty("locality").GetString());
            Assert.Equal(request.Latitude, availableItem.GetProperty("latitude").GetDecimal());

            using var detail = AuthorizedProfessionalRequest(HttpMethod.Get, $"/api/v1/professional/requests/{request.Id}", professionalA);
            var detailResponse = await client.SendAsync(detail);
            Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
            using var detailJson = JsonDocument.Parse(await detailResponse.Content.ReadAsStringAsync());
            AssertSafeAddressField(detailJson.RootElement, "addressLine");
            AssertSafeAddressField(detailJson.RootElement, "landmark");
            Assert.Equal("Synthetic Test User", detailJson.RootElement.GetProperty("customerDisplayName").GetString());
            Assert.Equal(owner.ProfileId, detailJson.RootElement.GetProperty("customerProfileId").GetGuid());
            Assert.Equal("NotApplicable", detailJson.RootElement.GetProperty("inspectionAssignmentStatus").GetString());

            var quotationIds = new List<Guid>();
            foreach (var professional in new[] { professionalA, professionalB })
            {
                using var submit = AuthorizedProfessionalJsonRequest(HttpMethod.Post, "/api/v1/professional/quotations",
                    professional, new { serviceRequestId = request.Id, amount = 1200m, description = "Synthetic offer" });
                var response = await client.SendAsync(submit);
                Assert.Equal(HttpStatusCode.Created, response.StatusCode);
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                AssertSafeAddressField(json.RootElement, "addressLine");
                AssertSafeAddressField(json.RootElement, "landmark");
                quotationIds.Add(json.RootElement.GetProperty("id").GetGuid());
            }

            using var list = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/quotations", owner);
            var listResponse = await client.SendAsync(list);
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            var quotations = await listResponse.Content.ReadFromJsonAsync<Page<CustomerQuotationInfo>>();
            Assert.Equal(2, quotations!.TotalRecords);
            Assert.All(quotations.Items, item => Assert.Equal(request.Id, item.ServiceRequestId));
            Assert.All(quotations.Items, item => Assert.False(string.IsNullOrWhiteSpace(item.ProfessionalName)));
            Assert.All(quotations.Items, item => Assert.False(item.RequiresInspection));
            Assert.All(quotations.Items, item => Assert.Equal(5, item.ProfessionalExperienceYears));

            using var otherList = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/quotations", other);
            var otherPage = await (await client.SendAsync(otherList)).Content.ReadFromJsonAsync<Page<CustomerQuotationInfo>>();
            Assert.Empty(otherPage!.Items);
            using var ownQuote = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/quotations/{quotationIds[0]}", owner);
            var ownQuoteResponse = await client.SendAsync(ownQuote);
            Assert.Equal(HttpStatusCode.OK, ownQuoteResponse.StatusCode);
            using var customerJson = JsonDocument.Parse(await ownQuoteResponse.Content.ReadAsStringAsync());
            Assert.True(customerJson.RootElement.TryGetProperty("professionalProfileId", out _));
            Assert.False(customerJson.RootElement.TryGetProperty("phoneNumber", out _));
            Assert.False(customerJson.RootElement.GetProperty("requiresInspection").GetBoolean());
            Assert.Equal(5, customerJson.RootElement.GetProperty("professionalExperienceYears").GetInt32());
            using var otherQuote = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/quotations/{quotationIds[0]}", other);
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(otherQuote)).StatusCode);
            using var update = AuthorizedRequest(HttpMethod.Patch, $"/api/v1/customer/quotations/{quotationIds[0]}", owner);
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.SendAsync(update)).StatusCode);

            using var summary = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/quotations/summary", owner);
            var dashboard = await (await client.SendAsync(summary)).Content.ReadFromJsonAsync<CustomerQuotationDashboard>();
            Assert.Equal(new CustomerQuotationDashboard(1, 1, 1, 2), dashboard);
            Assert.Equal(ServiceRequestStatus.Open, (await application.ReadRequestAsync(request.Id))!.Status);

            using var anonymous = new HttpRequestMessage(HttpMethod.Get, "/api/v1/customer/quotations");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(anonymous)).StatusCode);
            using var anonymousDetail = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/customer/quotations/{quotationIds[0]}");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(anonymousDetail)).StatusCode);
            using var wrongRole = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/customer/quotations", professionalA);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(wrongRole)).StatusCode);
            using var wrongRoleDetail = AuthorizedProfessionalRequest(HttpMethod.Get, $"/api/v1/customer/quotations/{quotationIds[0]}", professionalA);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(wrongRoleDetail)).StatusCode);
            using var invalidPage = AuthorizedRequest(HttpMethod.Get, "/api/v1/customer/quotations?pageSize=101", owner);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidPage)).StatusCode);
            using var wrongProfessional = AuthorizedProfessionalRequest(HttpMethod.Get, $"/api/v1/professional/quotations/{quotationIds[0]}", professionalB);
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(wrongProfessional)).StatusCode);
            using var professionalQuote = AuthorizedProfessionalRequest(HttpMethod.Get, $"/api/v1/professional/quotations/{quotationIds[0]}", professionalA);
            var professionalQuoteResponse = await client.SendAsync(professionalQuote);
            Assert.Equal(HttpStatusCode.OK, professionalQuoteResponse.StatusCode);
            using var professionalQuoteJson = JsonDocument.Parse(await professionalQuoteResponse.Content.ReadAsStringAsync());
            AssertSafeAddressField(professionalQuoteJson.RootElement, "addressLine");
            AssertSafeAddressField(professionalQuoteJson.RootElement, "landmark");
            Assert.Equal(request.Description, professionalQuoteJson.RootElement.GetProperty("requestDescription").GetString());
            Assert.Equal("Synthetic Test User", professionalQuoteJson.RootElement.GetProperty("customerDisplayName").GetString());
            Assert.Equal(owner.ProfileId, professionalQuoteJson.RootElement.GetProperty("customerProfileId").GetGuid());
            Assert.Equal("KnownProblem", professionalQuoteJson.RootElement.GetProperty("requestType").GetString());
            using var professionalList = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/quotations", professionalA);
            var professionalListResponse = await client.SendAsync(professionalList);
            Assert.Equal(HttpStatusCode.OK, professionalListResponse.StatusCode);
            using var professionalListJson = JsonDocument.Parse(await professionalListResponse.Content.ReadAsStringAsync());
            var professionalListItem = professionalListJson.RootElement.GetProperty("items").EnumerateArray().Single();
            AssertSafeAddressField(professionalListItem, "addressLine");
            AssertSafeAddressField(professionalListItem, "landmark");
        }
        finally
        {
            await application.DeleteProfessionalAsync(professionalA);
            await application.DeleteProfessionalAsync(professionalB);
            await application.DeleteCustomerAsync(owner);
            await application.DeleteCustomerAsync(other);
        }
    }

    [Fact]
    public async Task NewQuotationExpiresSevenDaysAfterSubmissionNotRequestExpiry()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Synthetic request",
                ServiceRequestType.KnownProblem, false, "Synthetic address", "Synthetic city",
                null, null, null, 17.4m, 78.4m, DateTimeOffset.UtcNow.AddDays(-6));
            await application.InsertRequestAsync(request);
            using var invalidPaid = AuthorizedProfessionalJsonRequest(
                HttpMethod.Post, "/api/v1/professional/quotations", professional,
                new { serviceRequestId = request.Id, amount = 1200m, inspectionIsPaid = true });
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalidPaid)).StatusCode);
            using var submit = AuthorizedProfessionalJsonRequest(
                HttpMethod.Post, "/api/v1/professional/quotations", professional,
                new { serviceRequestId = request.Id, amount = 1200m, description = "Synthetic offer" });
            var response = await client.SendAsync(submit);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var quotation = await response.Content.ReadFromJsonAsync<QuotationInfo>();
            Assert.NotNull(quotation);
            Assert.Equal(quotation.SubmittedAt.AddDays(7), quotation.ExpiresAt);
            Assert.True(quotation.ExpiresAt > request.ExpiresAt);
            Assert.Null(quotation.InspectionIsPaid);
            Assert.Null(quotation.InspectionFeeSnapshot);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
    public async Task CustomerQuotationShowsInspectionAndAllowsMissingServiceExperience()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Synthetic inspection request",
                ServiceRequestType.NeedsInspection, true, "Synthetic address", "Synthetic city",
                null, null, null, 17.4m, 78.4m, DateTimeOffset.UtcNow);
            await application.InsertRequestAsync(request);
            await AcceptAndCompleteInspectionAsync(professional, request.Id);
            using var submit = AuthorizedProfessionalJsonRequest(
                HttpMethod.Post, "/api/v1/professional/quotations", professional,
                new { serviceRequestId = request.Id, amount = 1200m, description = "Synthetic offer", inspectionIsPaid = false });
            var response = await client.SendAsync(submit);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var quotation = await response.Content.ReadFromJsonAsync<QuotationInfo>();
            Assert.NotNull(quotation);

            await application.RemoveProfessionalServiceAsync(professional.ProfileId, customer.ServiceId);
            using var detail = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/quotations/{quotation.Id}", customer);
            var result = await client.SendAsync(detail);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var received = await result.Content.ReadFromJsonAsync<CustomerQuotationInfo>();
            Assert.NotNull(received);
            Assert.True(received.RequiresInspection);
            Assert.Null(received.ProfessionalExperienceYears);
            Assert.False(received.InspectionIsPaid);
            Assert.Equal(0m, received.InspectionFeeSnapshot);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
    public async Task PaidInspectionRequiresOwnedConfiguredFeeAndSnapshotsIt()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        var other = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            using var services = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/services", professional);
            var servicePage = await (await client.SendAsync(services)).Content.ReadFromJsonAsync<Page<ProfessionalServiceInfo>>();
            var service = Assert.Single(servicePage!.Items);
            Assert.Null(service.InspectionFee);

            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Synthetic inspection",
                ServiceRequestType.NeedsInspection, true, "Synthetic address", "Synthetic city",
                null, null, null, 17.4m, 78.4m, DateTimeOffset.UtcNow);
            await application.InsertRequestAsync(request);
            await AcceptAndCompleteInspectionAsync(professional, request.Id);

            using var noOption = AuthorizedProfessionalJsonRequest(HttpMethod.Post, "/api/v1/professional/quotations",
                professional, new { serviceRequestId = request.Id, amount = 1000m });
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(noOption)).StatusCode);
            using var unconfigured = AuthorizedProfessionalJsonRequest(HttpMethod.Post, "/api/v1/professional/quotations",
                professional, new { serviceRequestId = request.Id, amount = 1000m, inspectionIsPaid = true });
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(unconfigured)).StatusCode);

            var feeUrl = $"/api/v1/professional/services/{service.Id}/inspection-fee";
            using var unauthorized = AuthorizedProfessionalJsonRequest(HttpMethod.Put, feeUrl, other, new { inspectionFee = 100m });
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(unauthorized)).StatusCode);
            using var invalid = AuthorizedProfessionalJsonRequest(HttpMethod.Put, feeUrl, professional, new { inspectionFee = 12.345m });
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(invalid)).StatusCode);
            using var negative = AuthorizedProfessionalJsonRequest(HttpMethod.Put, feeUrl, professional, new { inspectionFee = -1m });
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(negative)).StatusCode);
            using var setFee = AuthorizedProfessionalJsonRequest(HttpMethod.Put, feeUrl, professional, new { inspectionFee = 250.50m });
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(setFee)).StatusCode);
            using var submit = AuthorizedProfessionalJsonRequest(HttpMethod.Post, "/api/v1/professional/quotations",
                professional, new { serviceRequestId = request.Id, amount = 1000m, inspectionIsPaid = true });
            var submitted = await client.SendAsync(submit);
            Assert.Equal(HttpStatusCode.Created, submitted.StatusCode);
            var quotation = await submitted.Content.ReadFromJsonAsync<QuotationInfo>();
            Assert.NotNull(quotation);
            Assert.True(quotation.InspectionIsPaid);
            Assert.Equal(250.50m, quotation.InspectionFeeSnapshot);

            using var changeFee = AuthorizedProfessionalJsonRequest(HttpMethod.Put, feeUrl, professional, new { inspectionFee = 400m });
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(changeFee)).StatusCode);
            using var detail = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/quotations/{quotation.Id}", customer);
            var response = await client.SendAsync(detail);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var received = await response.Content.ReadFromJsonAsync<CustomerQuotationInfo>();
            Assert.True(received!.InspectionIsPaid);
            Assert.Equal(250.50m, received.InspectionFeeSnapshot);
            Assert.Equal(250.50m, (await application.ReadQuotationAsync(quotation.Id))!.InspectionFeeSnapshot);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteProfessionalAsync(other);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
    public async Task InspectionAssignmentIsExclusiveProtectsAddressAndAllowsReassignmentAfterPersistedRejection()
    {
        var customer = await application.CreateCustomerAsync();
        var professionalA = await application.CreateProfessionalAsync(customer.ServiceId);
        var professionalB = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            using var create = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", customer);
            create.Content = JsonContent.Create(application.ValidRequest(
                customer.ServiceId, requestType: "NeedsInspection"));
            var created = await client.SendAsync(create);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var serviceRequest = await created.Content.ReadFromJsonAsync<ServiceRequestInfo>();
            Assert.NotNull(serviceRequest);

            using var availableA = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/requests", professionalA);
            var listA = await (await client.SendAsync(availableA)).Content.ReadFromJsonAsync<Page<ProfessionalRequestInfo>>();
            Assert.Contains(listA!.Items, item => item.Id == serviceRequest.Id
                && item.RequestType == "NeedsInspection"
                && item.InspectionAssignmentStatus == "Available"
                && item.AddressLine is null);

            using var claimA = AuthorizedProfessionalRequest(
                HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequest.Id}/inspection-assignment", professionalA);
            using var claimB = AuthorizedProfessionalRequest(
                HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequest.Id}/inspection-assignment", professionalB);
            var competing = await Task.WhenAll(client.SendAsync(claimA), client.SendAsync(claimB));
            try
            {
                var unexpected = new List<string>();
                foreach (var response in competing.Where(response =>
                             response.StatusCode != HttpStatusCode.OK
                             && response.StatusCode != HttpStatusCode.Conflict))
                    unexpected.Add($"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
                Assert.Empty(unexpected);
                var accepted = Assert.Single(competing, response => response.StatusCode == HttpStatusCode.OK);
                var rejected = Assert.Single(competing, response => response.StatusCode == HttpStatusCode.Conflict);
                var assigned = await accepted.Content.ReadFromJsonAsync<ProfessionalRequestInfo>();
                Assert.NotNull(assigned);
                var winner = competing[0].StatusCode == HttpStatusCode.OK ? professionalA : professionalB;
                var other = winner == professionalA ? professionalB : professionalA;
                Assert.Equal("Assigned", assigned.InspectionAssignmentStatus);
                Assert.Equal("Synthetic test address", assigned.AddressLine);
                Assert.Equal("Synthetic landmark", assigned.Landmark);
                Assert.DoesNotContain("1234567890", await accepted.Content.ReadAsStringAsync(), StringComparison.Ordinal);
                Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);

                using var otherRequest = AuthorizedProfessionalRequest(
                    HttpMethod.Get, $"/api/v1/professional/requests/{serviceRequest.Id}", other);
                Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(otherRequest)).StatusCode);
                using var otherList = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/requests", other);
                var otherAvailable = await (await client.SendAsync(otherList)).Content.ReadFromJsonAsync<Page<ProfessionalRequestInfo>>();
                Assert.DoesNotContain(otherAvailable!.Items, item => item.Id == serviceRequest.Id);
                using var winnerList = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/requests", winner);
                var winnerPage = await (await client.SendAsync(winnerList)).Content.ReadFromJsonAsync<Page<ProfessionalRequestInfo>>();
                Assert.Contains(winnerPage!.Items, item => item.Id == serviceRequest.Id
                    && item.InspectionAssignmentStatus == "Assigned"
                    && item.AddressLine is null);

                using var unauthorizedCompletion = AuthorizedProfessionalRequest(
                    HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequest.Id}/inspection-assignment/complete", other);
                Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(unauthorizedCompletion)).StatusCode);

                using var prematureQuote = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations", winner,
                    new { serviceRequestId = serviceRequest.Id, amount = 1000m, inspectionIsPaid = false });
                Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(prematureQuote)).StatusCode);

                using var complete = AuthorizedProfessionalRequest(
                    HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequest.Id}/inspection-assignment/complete", winner);
                var completion = await client.SendAsync(complete);
                Assert.Equal(HttpStatusCode.OK, completion.StatusCode);
                var completed = await completion.Content.ReadFromJsonAsync<ProfessionalRequestInfo>();
                Assert.Equal("Completed", completed!.InspectionAssignmentStatus);
                var inspectionRecord = await application.ReadInspectionRecordAsync(serviceRequest.Id);
                Assert.NotNull(inspectionRecord);
                Assert.Equal(winner.UserId, inspectionRecord.Value.CompletedByUserId);

                using var submit = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations", winner,
                    new { serviceRequestId = serviceRequest.Id, amount = 1000m, inspectionIsPaid = false });
                var submitted = await client.SendAsync(submit);
                Assert.Equal(HttpStatusCode.Created, submitted.StatusCode);
                var quotation = await submitted.Content.ReadFromJsonAsync<QuotationInfo>();
                Assert.NotNull(quotation);
                Assert.Equal("NeedsInspection", quotation.RequestType);
                Assert.Equal(customer.ProfileId, quotation.CustomerProfileId);
                Assert.Equal("Synthetic Test User", quotation.CustomerDisplayName);
                Assert.Equal("Completed", quotation.InspectionAssignmentStatus);
                Assert.Equal("Synthetic test address", quotation.AddressLine);
                Assert.Equal(quotation.SubmittedAt.AddDays(7), quotation.ExpiresAt);

                await application.SetQuotationStatusAsync(quotation.Id, QuotationStatus.Rejected);
                using var nowAvailable = AuthorizedProfessionalRequest(
                    HttpMethod.Get, "/api/v1/professional/requests", other);
                var releasedPage = await (await client.SendAsync(nowAvailable)).Content.ReadFromJsonAsync<Page<ProfessionalRequestInfo>>();
                Assert.Contains(releasedPage!.Items, item => item.Id == serviceRequest.Id
                    && item.InspectionAssignmentStatus == "Available"
                    && item.AddressLine is null);

                using var reclaim = AuthorizedProfessionalRequest(
                    HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequest.Id}/inspection-assignment", other);
                Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(reclaim)).StatusCode);
                var assignments = await application.ReadInspectionAssignmentsAsync(serviceRequest.Id);
                Assert.Contains(assignments, item => item.ProfessionalProfileId == winner.ProfileId
                    && item.Status == InspectionAssignmentStatus.Released);
                Assert.Contains(assignments, item => item.ProfessionalProfileId == other.ProfileId
                    && item.Status == InspectionAssignmentStatus.Assigned);
            }
            finally
            {
                foreach (var response in competing)
                    response.Dispose();
            }
        }
        finally
        {
            await application.DeleteProfessionalAsync(professionalA);
            await application.DeleteProfessionalAsync(professionalB);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
        public async Task MatchingProfessionalsCanIndependentlyQuoteAndCannotDuplicate()
        {
            var customer = await application.CreateCustomerAsync();
            var professionalA = await application.CreateProfessionalAsync(customer.ServiceId);
            var professionalB = await application.CreateProfessionalAsync(customer.ServiceId);
            try
            {
                var create = await CreateRequestAsync(customer, customer.ServiceId);
                var request = await create.Content.ReadFromJsonAsync<ServiceRequestInfo>();
                Assert.NotNull(request);

                using var discoveryA = AuthorizedProfessionalRequest(
                    HttpMethod.Get, "/api/v1/professional/requests", professionalA);
                var discoveryResponseA = await client.SendAsync(discoveryA);
                Assert.True(discoveryResponseA.StatusCode == HttpStatusCode.OK,
                    await discoveryResponseA.Content.ReadAsStringAsync());
                var availableA = await discoveryResponseA.Content.ReadFromJsonAsync<Page<ProfessionalRequestInfo>>();
                Assert.Contains(availableA!.Items, item => item.Id == request.Id);

                using var firstSubmit = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    professionalA, new { serviceRequestId = request.Id, amount = 1500m, description = "Repair work A" });
                Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(firstSubmit)).StatusCode);

                using var secondSubmit = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    professionalB, new { serviceRequestId = request.Id, amount = 1800m, description = "Repair work B" });
                Assert.Equal(HttpStatusCode.Created, (await client.SendAsync(secondSubmit)).StatusCode);

                using var duplicate = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    professionalA, new { serviceRequestId = request.Id, amount = 1700m, description = "Duplicate" });
                Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(duplicate)).StatusCode);

                using var myQuotations = AuthorizedProfessionalRequest(
                    HttpMethod.Get, "/api/v1/professional/quotations", professionalA);
                var myResponse = await client.SendAsync(myQuotations);
                Assert.Equal(HttpStatusCode.OK, myResponse.StatusCode);
                var mine = await myResponse.Content.ReadFromJsonAsync<Page<QuotationInfo>>();
                Assert.Single(mine!.Items);
            }
            finally
            {
                await application.DeleteProfessionalAsync(professionalA);
                await application.DeleteProfessionalAsync(professionalB);
                await application.DeleteCustomerAsync(customer);
            }
        }

        [Fact]
        public async Task ProfessionalsCannotQuoteUnrelatedServicesCancelledOrExpiredRequests()
        {
            var customer = await application.CreateCustomerAsync();
            var unrelatedProfessional = await application.CreateProfessionalAsync(Guid.NewGuid());
            try
            {
                var create = await CreateRequestAsync(customer, customer.ServiceId);
                var request = await create.Content.ReadFromJsonAsync<ServiceRequestInfo>();
                Assert.NotNull(request);

                using var unrelated = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    unrelatedProfessional,
                    new { serviceRequestId = request.Id, amount = 1000m, description = "Unrelated" });
                Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(unrelated)).StatusCode);

                using var cancelledRequest = AuthorizedRequest(
                    HttpMethod.Patch, $"/api/v1/customer/service-requests/{request.Id}/cancel", customer);
                Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(cancelledRequest)).StatusCode);

                var matchingProfessional = await application.CreateProfessionalAsync(customer.ServiceId);
                try
                {
                    using var cancelled = AuthorizedProfessionalJsonRequest(
                        HttpMethod.Post, "/api/v1/professional/quotations",
                        matchingProfessional,
                        new { serviceRequestId = request.Id, amount = 1000m, description = "Cancelled" });
                    Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(cancelled)).StatusCode);
                }
                finally
                {
                    await application.DeleteProfessionalAsync(matchingProfessional);
                }

                var expired = DomainServiceRequest.Create(
                    Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Expired synthetic request",
                    ServiceRequestType.KnownProblem, false, "Synthetic address", "Synthetic city",
                    null, null, null, 17.4m, 78.4m, DateTimeOffset.UtcNow.AddDays(-8));
                await application.InsertRequestAsync(expired);
                var expiredProfessional = await application.CreateProfessionalAsync(customer.ServiceId);
                using var expiredSubmit = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    expiredProfessional,
                    new { serviceRequestId = expired.Id, amount = 1000m, description = "Expired" });
                Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(expiredSubmit)).StatusCode);
                await application.DeleteProfessionalAsync(expiredProfessional);
            }
            finally
            {
                await application.DeleteProfessionalAsync(unrelatedProfessional);
                await application.DeleteCustomerAsync(customer);
            }
        }

        [Fact]
        public async Task CustomerAndOwnCustomerAccountCannotDiscoverOrSubmitProfessionally()
        {
            var customer = await application.CreateCustomerAsync();
            try
            {
                using var anonymousDiscovery = new HttpRequestMessage(HttpMethod.Get, "/api/v1/professional/requests");
                Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(anonymousDiscovery)).StatusCode);

                using var customerDiscovery = AuthorizedRequest(HttpMethod.Get, "/api/v1/professional/requests", customer);
                Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(customerDiscovery)).StatusCode);
            }
            finally
            {
                await application.DeleteCustomerAsync(customer);
            }
        }

        [Fact]
        public async Task UserWithBothProfilesCannotQuoteAgainstOwnCustomerRequest()
        {
            var customer = await application.CreateCustomerAsync();
            var dual = await application.CreateDualProfileAsync(customer.ServiceId);
            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), dual.CustomerProfileId!.Value, customer.ServiceId,
                "Own synthetic request", ServiceRequestType.KnownProblem, false,
                "Synthetic address", "Synthetic city", null, null, null, 17.4m, 78.4m,
                DateTimeOffset.UtcNow);
            await application.InsertRequestAsync(request);
            try
            {
                using var discovery = AuthorizedProfessionalRequest(
                    HttpMethod.Get, "/api/v1/professional/requests", dual);
                var response = await client.SendAsync(discovery);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var page = await response.Content.ReadFromJsonAsync<Page<ProfessionalRequestInfo>>();
                Assert.DoesNotContain(page!.Items, item => item.Id == request.Id);

                using var submit = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    dual, new { serviceRequestId = request.Id, amount = 1000m, description = "Own request" });
                Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(submit)).StatusCode);
            }
            finally
            {
                await application.DeleteProfessionalAsync(dual);
                await application.DeleteCustomerAsync(customer);
            }
        }

        [Fact]
        public async Task ProfessionalCannotReadAnotherProfessionalsQuotation()
        {
            var customer = await application.CreateCustomerAsync();
            var professionalA = await application.CreateProfessionalAsync(customer.ServiceId);
            var professionalB = await application.CreateProfessionalAsync(customer.ServiceId);
            try
            {
                var created = await CreateRequestAsync(customer, customer.ServiceId);
                var request = await created.Content.ReadFromJsonAsync<ServiceRequestInfo>();
                Assert.NotNull(request);
                using var submit = AuthorizedProfessionalJsonRequest(
                    HttpMethod.Post, "/api/v1/professional/quotations",
                    professionalA, new { serviceRequestId = request.Id, amount = 1200m, description = "Private" });
                var submitted = await client.SendAsync(submit);
                Assert.Equal(HttpStatusCode.Created, submitted.StatusCode);
                var quote = await submitted.Content.ReadFromJsonAsync<QuotationInfo>();
                Assert.NotNull(quote);

                using var read = AuthorizedProfessionalRequest(
                    HttpMethod.Get, $"/api/v1/professional/quotations/{quote.Id}", professionalB);
                Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(read)).StatusCode);
            }
            finally
            {
                await application.DeleteProfessionalAsync(professionalA);
                await application.DeleteProfessionalAsync(professionalB);
                await application.DeleteCustomerAsync(customer);
            }
        }

        [Fact]
        public async Task QuotationAndRequestExpiryProcessorsRespectActiveQuotation()
        {
            var customer = await application.CreateCustomerAsync();
            var professional = await application.CreateProfessionalAsync(customer.ServiceId);
            try
            {
                var request = DomainServiceRequest.Create(
                    Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Expiry synthetic request",
                    ServiceRequestType.KnownProblem, false, "Synthetic address", "Synthetic city",
                    null, null, null, 17.4m, 78.4m, DateTimeOffset.UtcNow.AddDays(-8));
                await application.InsertRequestAsync(request);

                var now = DateTimeOffset.UtcNow;
                var quote = DomainQuotation.Create(
                    Guid.NewGuid(), request.Id, professional.ProfileId, 1250m, "Expiry test",
                    now.AddMinutes(1), now);
                await application.InsertQuotationAsync(quote);

                var requestProcessor = application.Services.GetRequiredService<IServiceRequestExpiryProcessor>();
                Assert.Equal(0, await requestProcessor.CloseExpiredAsync(now, CancellationToken.None));
                Assert.Equal(ServiceRequestStatus.Open,
                    (await application.ReadRequestAsync(request.Id))!.Status);

                var afterExpiry = now.AddMinutes(2);
                Assert.Equal(1, await requestProcessor.CloseExpiredAsync(afterExpiry, CancellationToken.None));
                Assert.Equal(0, await requestProcessor.CloseExpiredAsync(afterExpiry, CancellationToken.None));
                Assert.Equal(ServiceRequestStatus.Closed,
                    (await application.ReadRequestAsync(request.Id))!.Status);

                var quotationProcessor = application.Services.GetRequiredService<IQuotationExpiryProcessor>();
                Assert.Equal(1, await quotationProcessor.ExpireDueAsync(afterExpiry, CancellationToken.None));
                Assert.Equal(QuotationStatus.Expired,
                    (await application.ReadQuotationAsync(quote.Id))!.Status);
            }
            finally
            {
                await application.DeleteProfessionalAsync(professional);
                await application.DeleteCustomerAsync(customer);
            }
        }

    private async Task<HttpResponseMessage> CreateRequestAsync(TestApplication.TestCustomer customer, Guid serviceId)
    {
        using var request = AuthorizedRequest(HttpMethod.Post, "/api/v1/customer/service-requests", customer);
        request.Content = JsonContent.Create(application.ValidRequest(serviceId));
        return await client.SendAsync(request);
    }

    private async Task AcceptAndCompleteInspectionAsync(
        TestApplication.TestProfessional professional,
        Guid serviceRequestId)
    {
        using var accept = AuthorizedProfessionalRequest(
            HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequestId}/inspection-assignment", professional);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(accept)).StatusCode);
        using var complete = AuthorizedProfessionalRequest(
            HttpMethod.Post, $"/api/v1/professional/requests/{serviceRequestId}/inspection-assignment/complete", professional);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(complete)).StatusCode);
    }

    private static void AssertSafeAddressField(JsonElement json, string field)
    {
        Assert.True(!json.TryGetProperty(field, out var value) || value.ValueKind == JsonValueKind.Null);
    }

    private static HttpRequestMessage AuthorizedRequest(
        HttpMethod method,
        string path,
        TestApplication.TestCustomer customer)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customer.AccessToken);
        return request;
    }

    private static HttpRequestMessage AuthorizedProfessionalRequest(
        HttpMethod method,
        string path,
        TestApplication.TestProfessional professional)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", professional.AccessToken);
        return request;
    }

    private static HttpRequestMessage AuthorizedProfessionalJsonRequest(
        HttpMethod method,
        string path,
        TestApplication.TestProfessional professional,
        object body)
    {
        var request = AuthorizedProfessionalRequest(method, path, professional);
        request.Content = JsonContent.Create(body);
        return request;
    }

    public void Dispose() => client.Dispose();

    public sealed class TestApplication : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly string connectionString =
            Environment.GetEnvironmentVariable("SERVICEHUB_TEST_CONNECTION")
            ?? throw new InvalidOperationException("Set SERVICEHUB_TEST_CONNECTION to an isolated SQL Server test database.");

        private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

        public async Task InitializeAsync()
        {
            await using var db = new ServiceHubDbContext(
                new DbContextOptionsBuilder<ServiceHubDbContext>().UseSqlServer(connectionString).Options);
            await db.Database.MigrateAsync();
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await base.DisposeAsync();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Jwt:SigningKey", signingKey);
            builder.UseSetting("Jwt:Issuer", "service-request-test-issuer");
            builder.UseSetting("Jwt:Audience", "service-request-test-audience");
            builder.UseSetting("Jwt:ExpiryMinutes", "15");
            builder.UseSetting("ConnectionStrings:ServiceHub", connectionString);
            builder.ConfigureServices(services => services.AddTransient<IStartupFilter, ClientAddressPerUser>());
        }

        // TestServer has no client address, so without this every test shares one rate-limit window.
        private sealed class ClientAddressPerUser : IStartupFilter
        {
            public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
            {
                app.Use((context, proceed) =>
                {
                    var authorization = context.Request.Headers.Authorization.ToString();
                    context.Connection.RemoteIpAddress =
                        new IPAddress(SHA256.HashData(Encoding.UTF8.GetBytes(authorization)).AsSpan(0, 16));
                    return proceed(context);
                });
                next(app);
            };
        }

        public CreateServiceRequestRequest ValidRequest(
            Guid serviceId,
            decimal latitude = 17.4m,
            decimal longitude = 78.4m,
            string city = "Synthetic city",
            string? postalCode = "500081",
            string requestType = "KnownProblem") => new()
        {
            ServiceId = serviceId,
            Description = "A synthetic customer request for a repair.",
            RequestType = requestType,
            RequiresInspection = requestType == "NeedsInspection",
            AddressLine = "Synthetic test address",
            City = city,
            Locality = "Synthetic locality",
            State = "Synthetic state",
            PostalCode = postalCode,
            Landmark = "Synthetic landmark",
            Latitude = latitude,
            Longitude = longitude
        };

        public async Task<TestCustomer> CreateCustomerAsync(string role = AccountRoles.Customer)
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTimeOffset.UtcNow;
            var user = new ApplicationUser
            {
                Id = id,
                UserName = $"{id}@example.invalid",
                NormalizedUserName = $"{id}@EXAMPLE.INVALID",
                Email = $"{id}@example.invalid",
                NormalizedEmail = $"{id}@EXAMPLE.INVALID",
                PhoneNumber = "1234567890",
                NormalizedPhoneNumber = id,
                FullName = "Synthetic Test User",
                EmailConfirmed = true
            };
            var profile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                CreatedAt = now,
                UpdatedAt = now
            };
            var category = new ServiceCategory
            {
                Id = Guid.NewGuid(),
                Name = $"Synthetic {id}",
                Description = null,
                ImageUrl = null,
                IsActive = true,
                DisplayOrder = 0,
                CreatedAt = now,
                UpdatedAt = now
            };
            var service = new Service
            {
                Id = Guid.NewGuid(),
                CategoryId = category.Id,
                Name = "Synthetic test service",
                Description = null,
                ImageUrl = null,
                IsActive = true,
                DisplayOrder = 0,
                CreatedAt = now,
                UpdatedAt = now
            };

            await using var db = CreateDbContext();
            db.Users.Add(user);
            db.CustomerProfiles.Add(profile);
            db.ServiceCategories.Add(category);
            db.Services.Add(service);
            await db.SaveChangesAsync();

            var account = new AccountInfo(user.Id, user.FullName, user.Email!, user.PhoneNumber!, [role], null, null);
            var token = Services.GetRequiredService<TokenService>().Create(account).AccessToken;
            return new TestCustomer(user.Id, profile.Id, category.Id, service.Id, token);
        }

        public async Task<TestProfessional> CreateProfessionalAsync(Guid serviceId)
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTimeOffset.UtcNow;
            var user = new ApplicationUser
            {
                Id = id,
                UserName = $"{id}@example.invalid",
                NormalizedUserName = $"{id}@EXAMPLE.INVALID",
                Email = $"{id}@example.invalid",
                NormalizedEmail = $"{id}@EXAMPLE.INVALID",
                PhoneNumber = "1234567890",
                NormalizedPhoneNumber = id,
                FullName = "Synthetic Professional",
                EmailConfirmed = true
            };
            var profile = new ProfessionalProfile
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                IsVerified = false,
                CreatedAt = now,
                UpdatedAt = now
            };
            await using var db = CreateDbContext();
            db.Users.Add(user);
            db.ProfessionalProfiles.Add(profile);
            if (await db.Services.AnyAsync(service => service.Id == serviceId))
            {
                db.ProfessionalServices.Add(new ProfessionalService
                {
                    Id = Guid.NewGuid(),
                    ProfessionalProfileId = profile.Id,
                    ServiceId = serviceId,
                    ExperienceYears = 5,
                    Description = "Synthetic",
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
            await db.SaveChangesAsync();
            var account = new AccountInfo(user.Id, user.FullName, user.Email!, user.PhoneNumber!,
                [AccountRoles.Professional], null,
                new ProfessionalProfileInfo(profile.Id, profile.IsVerified, profile.CreatedAt, profile.UpdatedAt));
            var token = Services.GetRequiredService<TokenService>().Create(account).AccessToken;
            return new TestProfessional(user.Id, profile.Id, serviceId, token);
        }

        public async Task<TestProfessional> CreateDualProfileAsync(Guid serviceId)
        {
            var id = Guid.NewGuid().ToString("N");
            var now = DateTimeOffset.UtcNow;
            var user = new ApplicationUser
            {
                Id = id,
                UserName = $"{id}@example.invalid",
                NormalizedUserName = $"{id}@EXAMPLE.INVALID",
                Email = $"{id}@example.invalid",
                NormalizedEmail = $"{id}@EXAMPLE.INVALID",
                PhoneNumber = "1234567890",
                NormalizedPhoneNumber = id,
                FullName = "Synthetic Dual Profile",
                EmailConfirmed = true
            };
            var customerProfile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                CreatedAt = now,
                UpdatedAt = now
            };
            var professionalProfile = new ProfessionalProfile
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                IsVerified = false,
                CreatedAt = now,
                UpdatedAt = now
            };
            await using var db = CreateDbContext();
            db.Users.Add(user);
            db.CustomerProfiles.Add(customerProfile);
            db.ProfessionalProfiles.Add(professionalProfile);
            if (await db.Services.AnyAsync(service => service.Id == serviceId))
            {
                db.ProfessionalServices.Add(new ProfessionalService
                {
                    Id = Guid.NewGuid(),
                    ProfessionalProfileId = professionalProfile.Id,
                    ServiceId = serviceId,
                    ExperienceYears = 3,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
            await db.SaveChangesAsync();
            var account = new AccountInfo(user.Id, user.FullName, user.Email!, user.PhoneNumber!,
                [AccountRoles.Customer, AccountRoles.Professional], null,
                new ProfessionalProfileInfo(professionalProfile.Id, false, now, now));
            var token = Services.GetRequiredService<TokenService>().Create(account).AccessToken;
            return new TestProfessional(user.Id, professionalProfile.Id, serviceId, token, customerProfile.Id);
        }

        public async Task SetServiceActiveAsync(Guid serviceId, bool active)
        {
            await using var db = CreateDbContext();
            await db.Services.Where(service => service.Id == serviceId)
                .ExecuteUpdateAsync(updates => updates.SetProperty(service => service.IsActive, active));
        }

        public async Task InsertRequestAsync(DomainServiceRequest request)
        {
            await using var db = CreateDbContext();
            db.ServiceRequests.Add(request);
            await db.SaveChangesAsync();
        }

        public async Task<Guid> InsertLegacyRequestAsync(TestCustomer owner)
        {
            var id = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddDays(7);
            await using var db = CreateDbContext();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO dbo.ServiceRequests
                    (Id, CustomerProfileId, ServiceId, Description, RequestType, RequiresInspection,
                     AddressLine, Latitude, Longitude, Status, CreatedAt, UpdatedAt, ExpiresAt)
                VALUES ({id}, {owner.ProfileId}, {owner.ServiceId}, {"Synthetic legacy request"},
                        {"KnownProblem"}, {false}, {"Synthetic legacy address"}, {17.4m}, {78.4m},
                        {"Open"}, {now}, {now}, {expiresAt})
                """);
            return id;
        }

        public async Task<DomainServiceRequest?> ReadRequestAsync(Guid id)
        {
            await using var db = CreateDbContext();
            return await db.ServiceRequests.AsNoTracking().SingleOrDefaultAsync(request => request.Id == id);
        }

        public async Task RemoveProfessionalServiceAsync(Guid profileId, Guid serviceId)
        {
            await using var db = CreateDbContext();
            await db.ProfessionalServices.Where(item =>
                item.ProfessionalProfileId == profileId && item.ServiceId == serviceId).ExecuteDeleteAsync();
        }

        public async Task InsertQuotationAsync(DomainQuotation quotation)
        {
            await using var db = CreateDbContext();
            db.Quotations.Add(quotation);
            await db.SaveChangesAsync();
        }

        public async Task<DomainQuotation?> ReadQuotationAsync(Guid id)
        {
            await using var db = CreateDbContext();
            return await db.Quotations.AsNoTracking().SingleOrDefaultAsync(quotation => quotation.Id == id);
        }

        public async Task SetQuotationStatusAsync(Guid id, QuotationStatus status)
        {
            await using var db = CreateDbContext();
            await db.Quotations.Where(quotation => quotation.Id == id)
                .ExecuteUpdateAsync(updates => updates.SetProperty(quotation => quotation.Status, status));
        }

        public async Task<(string CompletedByUserId, DateTimeOffset CompletedAt)?> ReadInspectionRecordAsync(
            Guid serviceRequestId)
        {
            await using var db = CreateDbContext();
            var result = await db.InspectionRecords.AsNoTracking()
                .Where(record => record.InspectionAssignment.ServiceRequestId == serviceRequestId)
                .Select(record => new { record.CompletedByUserId, record.CompletedAt })
                .SingleOrDefaultAsync();
            return result is null ? null : (result.CompletedByUserId, result.CompletedAt);
        }

        public async Task<(Guid ProfessionalProfileId, InspectionAssignmentStatus Status)[]>
            ReadInspectionAssignmentsAsync(Guid serviceRequestId)
        {
            await using var db = CreateDbContext();
            var result = await db.InspectionAssignments.AsNoTracking()
                .Where(assignment => assignment.ServiceRequestId == serviceRequestId)
                .Select(assignment => new { assignment.ProfessionalProfileId, assignment.Status })
                .ToArrayAsync();
            return result.Select(item => (item.ProfessionalProfileId, item.Status)).ToArray();
        }

        public async Task DeleteProfessionalAsync(TestProfessional professional)
        {
            await using var db = CreateDbContext();
            var assignmentIds = await db.InspectionAssignments
                .Where(assignment => assignment.ProfessionalProfileId == professional.ProfileId)
                .Select(assignment => assignment.Id)
                .ToArrayAsync();
            await db.InspectionRecords.Where(record => assignmentIds.Contains(record.InspectionAssignmentId))
                .ExecuteDeleteAsync();
            await db.InspectionAssignments.Where(assignment => assignmentIds.Contains(assignment.Id))
                .ExecuteDeleteAsync();
            await db.InspectionPayments.Where(payment => db.Quotations.Any(quotation =>
                    quotation.Id == payment.QuotationId
                    && quotation.ProfessionalProfileId == professional.ProfileId))
                .ExecuteDeleteAsync();
            await db.Quotations.Where(quotation => quotation.ProfessionalProfileId == professional.ProfileId)
                .ExecuteDeleteAsync();
            await db.ProfessionalServices.Where(association => association.ProfessionalProfileId == professional.ProfileId)
                .ExecuteDeleteAsync();
            if (professional.CustomerProfileId.HasValue)
                await db.ServiceRequests.Where(request => request.CustomerProfileId == professional.CustomerProfileId)
                    .ExecuteDeleteAsync();
            await db.ProfessionalProfiles.Where(profile => profile.Id == professional.ProfileId).ExecuteDeleteAsync();
            await db.Users.Where(user => user.Id == professional.UserId).ExecuteDeleteAsync();
        }

        public async Task DeleteCustomerAsync(TestCustomer customer)
        {
            await using var db = CreateDbContext();
            var requestIds = await db.ServiceRequests.Where(request => request.CustomerProfileId == customer.ProfileId)
                .Select(request => request.Id)
                .ToArrayAsync();
            var assignmentIds = await db.InspectionAssignments
                .Where(assignment => requestIds.Contains(assignment.ServiceRequestId))
                .Select(assignment => assignment.Id)
                .ToArrayAsync();
            await db.InspectionRecords.Where(record => assignmentIds.Contains(record.InspectionAssignmentId))
                .ExecuteDeleteAsync();
            await db.InspectionAssignments.Where(assignment => assignmentIds.Contains(assignment.Id))
                .ExecuteDeleteAsync();
            await db.InspectionPayments.Where(payment => db.Quotations.Any(quotation =>
                    quotation.Id == payment.QuotationId && requestIds.Contains(quotation.ServiceRequestId)))
                .ExecuteDeleteAsync();
            await db.Quotations.Where(quotation => requestIds.Contains(quotation.ServiceRequestId))
                .ExecuteDeleteAsync();
            await db.ServiceRequests.Where(request => request.CustomerProfileId == customer.ProfileId).ExecuteDeleteAsync();
            await db.ProfessionalServices.Where(association => association.ServiceId == customer.ServiceId).ExecuteDeleteAsync();
            await db.Services.Where(service => service.Id == customer.ServiceId).ExecuteDeleteAsync();
            await db.ServiceCategories.Where(category => category.Id == customer.CategoryId).ExecuteDeleteAsync();
            await db.CustomerProfiles.Where(profile => profile.Id == customer.ProfileId).ExecuteDeleteAsync();
            await db.Users.Where(user => user.Id == customer.UserId).ExecuteDeleteAsync();
        }

        private ServiceHubDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<ServiceHubDbContext>().UseSqlServer(connectionString).Options);

        public sealed record TestCustomer(
            string UserId,
            Guid ProfileId,
            Guid CategoryId,
            Guid ServiceId,
            string AccessToken);

        public sealed record TestProfessional(
            string UserId,
            Guid ProfileId,
            Guid ServiceId,
            string AccessToken,
            Guid? CustomerProfileId = null);
    }
}
