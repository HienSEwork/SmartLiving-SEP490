using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartLiving.Domain.Constants;
using SmartLiving.Domain.Entities;
using SmartLiving.Infrastructure.Persistence;
using SmartLiving.Infrastructure.Persistence.Database;
using SmartLiving.Infrastructure.Storage;
using SmartLiving.Tests.Maintenance;
using Xunit;

namespace SmartLiving.Tests.Payments;

/// <summary>End-to-end tests of FE-23 Monthly Payment Management (UC-107 … UC-110) through the HTTP API.</summary>
public sealed class PaymentApiTests(PaymentApiFactory factory) : IClassFixture<PaymentApiFactory>
{
    private const decimal Rent = 3_500_000m;
    private const decimal Utility = 500_000m;
    private const decimal Total = Rent + Utility;

    private readonly HttpClient _client = factory.CreateClient();

    // ------------------------------------------------------------------ helpers

    private static async Task<JsonElement> Body(HttpResponseMessage response) => (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    private static async Task<JsonElement> Data(HttpResponseMessage response) => (await Body(response)).GetProperty("data");

    private static async Task<string> Code(HttpResponseMessage response) => (await Body(response)).GetProperty("code").GetString()!;

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string email, object? body = null)
    {
        await factory.SeedAsync();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await factory.TokenAsync(_client, email));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return await _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> Get(string path, string email) => Send(HttpMethod.Get, path, email);

    private Task<HttpResponseMessage> Post(string path, string email, object body) => Send(HttpMethod.Post, path, email, body);

    private static IEnumerable<Guid> Ids(JsonElement array) => array.EnumerateArray().Select(e => e.GetProperty("id").GetGuid());

    private async Task SetAccountAsync()
    {
        var house = await factory.HouseIdAsync("Riverside");
        var saved = await Send(HttpMethod.Put, $"/api/v1/payments/accounts/{house}", PaymentApiFactory.OwnerEmail,
            new { bankName = "Vietcombank", accountNumber = "0123456789", accountHolder = "NGUYEN VAN DONG" });
        saved.EnsureSuccessStatusCode();
    }

    private static readonly byte[] Png =[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52];

    /// <summary>The resident's payment report as a multipart form, with an optional receipt file.</summary>
    private async Task<HttpResponseMessage> Report(Guid dueId, string email, decimal? amount, string? method, string? reference = null,
        byte[]? evidence = null, string fileName = "receipt.png")
    {
        await factory.SeedAsync();
        using var form = new MultipartFormDataContent();
        if (amount is { } value)
        {
            form.Add(new StringContent(value.ToString(CultureInfo.InvariantCulture)), "amount");
        }
        if (method is not null)
        {
            form.Add(new StringContent(method), "method");
        }
        if (reference is not null)
        {
            form.Add(new StringContent(reference), "referenceCode");
        }
        if (evidence is not null)
        {
            form.Add(new ByteArrayContent(evidence), "evidence", fileName);
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/dues/{dueId}/payment-reports") { Content = form };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await factory.TokenAsync(_client, email));
        return await _client.SendAsync(request);
    }

    // ------------------------------------------------------------------ UC-107 View Monthly Amounts Due

    [Fact]
    public async Task OwnerSeesOnlyTheDuesOfTheirMiniHouses()
    {
        var mine = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var otherOwners = await factory.AddDueAsync(PaymentApiFactory.ContractOtherOwner, dueInDays: 10);

        var response = await Get("/api/v1/dues", PaymentApiFactory.OwnerEmail);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ids = Ids(await Data(response)).ToList();
        Assert.Contains(mine, ids);
        Assert.DoesNotContain(otherOwners, ids);
    }

    [Fact]
    public async Task ResidentSeesOnlyTheirOwnDues()
    {
        var mine = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var neighbour = await factory.AddDueAsync(PaymentApiFactory.ContractA102, dueInDays: 10);

        var ids = Ids(await Data(await Get("/api/v1/dues", PaymentApiFactory.ResidentEmail))).ToList();

        Assert.Contains(mine, ids);
        Assert.DoesNotContain(neighbour, ids);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/dues/{neighbour}", PaymentApiFactory.ResidentEmail)).StatusCode);
    }

    [Theory]
    [InlineData(PaymentApiFactory.TechnicianEmail)]
    [InlineData(PaymentApiFactory.AdminEmail)]
    public async Task OtherRolesCannotViewDues(string email)
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Get("/api/v1/dues", email)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Get("/api/v1/payments", email)).StatusCode);
    }

    [Fact]
    public async Task DueDetailShowsAmountsOutstandingAndPayments()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10, paid: 1_000_000m);
        var payment = await factory.AddPaymentAsync(due, 500_000m, PaymentStatus.Pending);

        var response = await Get($"/api/v1/dues/{due}", PaymentApiFactory.OwnerEmail);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await Data(response);
        var summary = data.GetProperty("due");
        Assert.Equal(Total, summary.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(1_000_000m, summary.GetProperty("paidAmount").GetDecimal());
        Assert.Equal(Total - 1_000_000m, summary.GetProperty("outstandingAmount").GetDecimal());
        Assert.Equal("A101", summary.GetProperty("roomCode").GetString());
        Assert.Equal(payment, Assert.Single(data.GetProperty("payments").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/dues/{due}", PaymentApiFactory.OtherOwnerEmail)).StatusCode);
    }

    [Fact]
    public async Task DuesCanBeFilteredByPeriodAndStatus()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var period = await factory.PeriodOfAsync(due);

        var byPeriod = await Data(await Get($"/api/v1/dues?period={period}", PaymentApiFactory.OwnerEmail));
        var paidOnly = await Data(await Get($"/api/v1/dues?period={period}&status=paid", PaymentApiFactory.OwnerEmail));

        Assert.Equal(due, Assert.Single(Ids(byPeriod)));
        Assert.Empty(paidOnly.EnumerateArray());
    }

    [Theory]
    [InlineData("period=2026-13", "period")]
    [InlineData("period=08-2026", "period")]
    [InlineData("status=Late", "status")]
    public async Task InvalidDueFiltersAreRejected(string query, string field)
    {
        var response = await Get($"/api/v1/dues?{query}", PaymentApiFactory.OwnerEmail);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal("MSG03", error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
    }

    // ------------------------------------------------------------------ UC-109 overdue monitor

    [Fact]
    public async Task PastDueUnpaidBecomesOverdueAndTheResidentIsNotifiedOnce()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: -1);

        var first = await Data(await Get($"/api/v1/dues/{due}", PaymentApiFactory.OwnerEmail));
        await Get("/api/v1/dues", PaymentApiFactory.ResidentEmail);

        Assert.Equal(MonthlyDueStatus.Overdue, first.GetProperty("due").GetProperty("status").GetString());
        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, due));
        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Owner, due));
        Assert.Equal(1, first.GetProperty("due").GetProperty("daysOverdue").GetInt32());
        Assert.Equal(Total, first.GetProperty("due").GetProperty("totalAmount").GetDecimal());     // no late fee
    }

    [Fact]
    public async Task ResidentIsRemindedOnceShortlyBeforeTheDueDate()
    {
        var soon = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 2);
        var later = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);

        await Get("/api/v1/dues", PaymentApiFactory.ResidentEmail);
        await Get("/api/v1/dues", PaymentApiFactory.OwnerEmail);

        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, soon));
        Assert.Equal(0, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, later));
        Assert.Equal(MonthlyDueStatus.Unpaid, await factory.StatusOfAsync(soon));
    }

    [Fact]
    public async Task PartiallyPaidPastDueBecomesOverdueButPaidStaysPaid()
    {
        var partial = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: -3, paid: 1_000_000m);
        var paid = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: -3, paid: Total);

        await Get("/api/v1/dues", PaymentApiFactory.OwnerEmail);

        Assert.Equal(MonthlyDueStatus.Overdue, await factory.StatusOfAsync(partial));
        Assert.Equal(MonthlyDueStatus.Paid, await factory.StatusOfAsync(paid));
    }

    // ------------------------------------------------------------------ UC-108 Record Resident Payment

    [Fact]
    public async Task RecordingPartialThenFullPaymentUpdatesTheDue()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);

        var first = await Post($"/api/v1/dues/{due}/payments", PaymentApiFactory.OwnerEmail,
            new { amount = 1_000_000, method = "cash", referenceCode = "CASH-123" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstData = await Data(first);
        // Cash has no transaction code: a code sent with it is not stored.
        Assert.Equal(JsonValueKind.Null, Assert.Single(firstData.GetProperty("payments").EnumerateArray()).GetProperty("referenceCode").ValueKind);
        var afterFirst = firstData.GetProperty("due");
        Assert.Equal(MonthlyDueStatus.PartiallyPaid, afterFirst.GetProperty("status").GetString());
        Assert.Equal(Total - 1_000_000m, afterFirst.GetProperty("outstandingAmount").GetDecimal());

        var second = await Post($"/api/v1/dues/{due}/payments", PaymentApiFactory.OwnerEmail,
            new { amount = Total - 1_000_000m, method = "BankTransfer", referenceCode = "VCB-20261020-0001" });
        var data = await Data(second);

        Assert.Equal(MonthlyDueStatus.Paid, data.GetProperty("due").GetProperty("status").GetString());
        Assert.Equal(0m, data.GetProperty("due").GetProperty("outstandingAmount").GetDecimal());
        Assert.All(data.GetProperty("payments").EnumerateArray(),
            p => Assert.Equal(PaymentStatus.Confirmed, p.GetProperty("status").GetString()));
        Assert.Equal(2, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, due));
    }

    [Theory]
    [InlineData(null, "Cash", null, null, "MSG02", "amount")]
    [InlineData(0.0, "Cash", null, null, "MSG03", "amount")]
    [InlineData(1500.5, "Cash", null, null, "MSG03", "amount")]
    [InlineData(100000.0, null, null, null, "MSG02", "method")]
    [InlineData(100000.0, "Card", null, null, "MSG03", "method")]
    [InlineData(100000.0, "BankTransfer", null, null, "MSG02", "referenceCode")]
    [InlineData(100000.0, "BankTransfer", "@@", null, "MSG03", "referenceCode")]
    [InlineData(100000.0, "Cash", null, 3, "MSG03", "paidAt")]
    [InlineData(100000.0, "Cash", null, -800, "MSG03", "paidAt")]
    public async Task InvalidPaymentsAreRejectedAndNothingIsSaved(double? amount, string? method, string? reference, int? paidInDays,
        string code, string field)
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        DateTime? paidAt = paidInDays is { } days ? DateTime.UtcNow.AddDays(days) : null;

        var response = await Post($"/api/v1/dues/{due}/payments", PaymentApiFactory.OwnerEmail,
            new { amount = (decimal?)amount, method, referenceCode = reference, paidAt });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
        Assert.Equal(0m, await factory.PaidAmountOfAsync(due));
    }

    [Fact]
    public async Task PaymentCannotExceedTheOutstandingBalanceOrAPaidDue()
    {
        var open = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10, paid: Total - 200_000m);
        var paid = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10, paid: Total);

        var tooMuch = await Post($"/api/v1/dues/{open}/payments", PaymentApiFactory.OwnerEmail, new { amount = 300_000, method = "Cash" });
        var onPaid = await Post($"/api/v1/dues/{paid}/payments", PaymentApiFactory.OwnerEmail, new { amount = 1_000, method = "Cash" });

        Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode);
        Assert.Equal("amount", (await Body(tooMuch)).GetProperty("field").GetString());
        Assert.Equal(HttpStatusCode.Conflict, onPaid.StatusCode);
        Assert.Equal("DUE_ALREADY_PAID", await Code(onPaid));
    }

    [Fact]
    public async Task OnlyTheManagingOwnerCanRecordAPayment()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var body = new { amount = 100_000, method = "Cash" };

        Assert.Equal(HttpStatusCode.Forbidden, (await Post($"/api/v1/dues/{due}/payments", PaymentApiFactory.ResidentEmail, body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post($"/api/v1/dues/{due}/payments", PaymentApiFactory.OtherOwnerEmail, body)).StatusCode);
        Assert.Equal(0m, await factory.PaidAmountOfAsync(due));
    }

    // ------------------------------------------------------------------ UC-109 Confirm Payment

    [Fact]
    public async Task ConfirmingAPendingPaymentAddsItToTheDue()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var payment = await factory.AddPaymentAsync(due, 1_000_000m, PaymentStatus.Pending);

        var response = await Post($"/api/v1/payments/{payment}/confirm", PaymentApiFactory.OwnerEmail, new { });
        var again = await Post($"/api/v1/payments/{payment}/confirm", PaymentApiFactory.OwnerEmail, new { });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await Data(response);
        Assert.Equal(MonthlyDueStatus.PartiallyPaid, data.GetProperty("due").GetProperty("status").GetString());
        Assert.Equal(1_000_000m, data.GetProperty("due").GetProperty("paidAmount").GetDecimal());
        Assert.Equal(PaymentStatus.Confirmed, Assert.Single(data.GetProperty("payments").EnumerateArray()).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("PAYMENT_NOT_PENDING", await Code(again));
        Assert.Equal(1_000_000m, await factory.PaidAmountOfAsync(due));
        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, due));
    }

    [Fact]
    public async Task APendingPaymentAboveTheOutstandingBalanceCannotBeConfirmed()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10, paid: Total - 500_000m);
        var payment = await factory.AddPaymentAsync(due, 1_000_000m, PaymentStatus.Pending);

        var response = await Post($"/api/v1/payments/{payment}/confirm", PaymentApiFactory.OwnerEmail, new { });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("PAYMENT_EXCEEDS_OUTSTANDING", await Code(response));
        Assert.Equal(Total - 500_000m, await factory.PaidAmountOfAsync(due));
    }

    [Fact]
    public async Task RejectingAPendingPaymentKeepsTheDueUnchanged()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var payment = await factory.AddPaymentAsync(due, 1_000_000m, PaymentStatus.Pending);

        var noReason = await Post($"/api/v1/payments/{payment}/reject", PaymentApiFactory.OwnerEmail, new { reason = " " });
        var shortReason = await Post($"/api/v1/payments/{payment}/reject", PaymentApiFactory.OwnerEmail, new { reason = "no" });
        var response = await Post($"/api/v1/payments/{payment}/reject", PaymentApiFactory.OwnerEmail,
            new { reason = "Không thấy giao dịch trong sao kê" });
        var confirmAfter = await Post($"/api/v1/payments/{payment}/confirm", PaymentApiFactory.OwnerEmail, new { });

        Assert.Equal("MSG02", await Code(noReason));
        Assert.Equal("MSG03", await Code(shortReason));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rejected = Assert.Single((await Data(response)).GetProperty("payments").EnumerateArray());
        Assert.Equal(PaymentStatus.Rejected, rejected.GetProperty("status").GetString());
        Assert.Equal("Không thấy giao dịch trong sao kê", rejected.GetProperty("rejectReason").GetString());
        Assert.Equal(0m, await factory.PaidAmountOfAsync(due));
        Assert.Equal("PAYMENT_NOT_PENDING", await Code(confirmAfter));
    }

    [Fact]
    public async Task OnlyTheManagingOwnerCanConfirmOrReject()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var payment = await factory.AddPaymentAsync(due, 1_000_000m, PaymentStatus.Pending);

        Assert.Equal(HttpStatusCode.Forbidden, (await Post($"/api/v1/payments/{payment}/confirm", PaymentApiFactory.ResidentEmail, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post($"/api/v1/payments/{payment}/confirm", PaymentApiFactory.OtherOwnerEmail, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await Post($"/api/v1/payments/{payment}/reject", PaymentApiFactory.OtherOwnerEmail, new { reason = "Not received" })).StatusCode);
        Assert.Equal(0m, await factory.PaidAmountOfAsync(due));
    }

    // ------------------------------------------------------------------ UC-110 View Payment History

    [Fact]
    public async Task PaymentHistoryIsLimitedToTheCallersScope()
    {
        var mineDue = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var neighbourDue = await factory.AddDueAsync(PaymentApiFactory.ContractA102, dueInDays: 10);
        var otherOwnerDue = await factory.AddDueAsync(PaymentApiFactory.ContractOtherOwner, dueInDays: 10);
        var mine = await factory.AddPaymentAsync(mineDue, 100_000m, PaymentStatus.Pending);
        var neighbour = await factory.AddPaymentAsync(neighbourDue, 100_000m, PaymentStatus.Confirmed);
        var otherOwners = await factory.AddPaymentAsync(otherOwnerDue, 100_000m, PaymentStatus.Confirmed);

        var owner = Ids(await Data(await Get("/api/v1/payments", PaymentApiFactory.OwnerEmail))).ToList();
        var resident = Ids(await Data(await Get("/api/v1/payments", PaymentApiFactory.ResidentEmail))).ToList();
        var pendingOnly = Ids(await Data(await Get("/api/v1/payments?status=pending", PaymentApiFactory.OwnerEmail))).ToList();
        var ofDue = Ids(await Data(await Get($"/api/v1/payments?dueId={mineDue}", PaymentApiFactory.OwnerEmail))).ToList();

        Assert.Contains(mine, owner);
        Assert.Contains(neighbour, owner);
        Assert.DoesNotContain(otherOwners, owner);
        Assert.Contains(mine, resident);
        Assert.DoesNotContain(neighbour, resident);
        Assert.Contains(mine, pendingOnly);
        Assert.DoesNotContain(neighbour, pendingOnly);
        Assert.Equal(mine, Assert.Single(ofDue));
        Assert.Equal(HttpStatusCode.OK, (await Get($"/api/v1/payments/{mine}", PaymentApiFactory.ResidentEmail)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/payments/{otherOwners}", PaymentApiFactory.OwnerEmail)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/payments/{neighbour}", PaymentApiFactory.ResidentEmail)).StatusCode);
    }

    [Fact]
    public async Task InvalidHistoryFilterIsRejected()
    {
        var response = await Get("/api/v1/payments?status=Refunded", PaymentApiFactory.OwnerEmail);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("status", (await Body(response)).GetProperty("field").GetString());
    }

    // ------------------------------------------------------------------ Resident payment report

    [Fact]
    public async Task ResidentReportsAPartialBankTransferWithReceiptForTheOwnerToConfirm()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        await SetAccountAsync();

        var response = await Report(due, PaymentApiFactory.ResidentEmail, 1_000_000m, "BankTransfer", "VCB-20261020-7788", Png);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var data = await Data(response);
        var dueData = data.GetProperty("due");
        Assert.Equal(0m, dueData.GetProperty("paidAmount").GetDecimal());
        Assert.Equal(1_000_000m, dueData.GetProperty("pendingAmount").GetDecimal());
        Assert.Equal(Total - 1_000_000m, dueData.GetProperty("payableAmount").GetDecimal());
        Assert.Equal("SL A101 " + "T" + (await factory.PeriodOfAsync(due))[5..] + "-" + (await factory.PeriodOfAsync(due))[..4],
            dueData.GetProperty("transferNote").GetString());
        var payment = Assert.Single(data.GetProperty("payments").EnumerateArray());
        Assert.Equal(PaymentStatus.Pending, payment.GetProperty("status").GetString());
        Assert.True(payment.GetProperty("reportedByResident").GetBoolean());
        Assert.True(payment.GetProperty("hasEvidence").GetBoolean());
        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Owner, due));

        var id = payment.GetProperty("id").GetGuid();
        var ownerReceipt = await Get($"/api/v1/payments/{id}/evidence", PaymentApiFactory.OwnerEmail);
        Assert.Equal(HttpStatusCode.OK, ownerReceipt.StatusCode);
        Assert.Equal("image/png", ownerReceipt.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await ownerReceipt.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.OK, (await Get($"/api/v1/payments/{id}/evidence", PaymentApiFactory.ResidentEmail)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/payments/{id}/evidence", PaymentApiFactory.Resident2Email)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get($"/api/v1/payments/{id}/evidence", PaymentApiFactory.OtherOwnerEmail)).StatusCode);

        var confirmed = await Post($"/api/v1/payments/{id}/confirm", PaymentApiFactory.OwnerEmail, new { });
        Assert.Equal(MonthlyDueStatus.PartiallyPaid, (await Data(confirmed)).GetProperty("due").GetProperty("status").GetString());
        Assert.Equal(1_000_000m, await factory.PaidAmountOfAsync(due));
    }

    [Fact]
    public async Task ResidentCanReportATransferWithOnlyAReceipt()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        await SetAccountAsync();

        var response = await Report(due, PaymentApiFactory.ResidentEmail, 500_000m, "BankTransfer", evidence: Png);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payment = Assert.Single((await Data(response)).GetProperty("payments").EnumerateArray());
        Assert.True(payment.GetProperty("hasEvidence").GetBoolean());
        Assert.Equal(JsonValueKind.Null, payment.GetProperty("referenceCode").ValueKind);
    }

    [Fact]
    public async Task ResidentCannotReportATransferBeforeTheOwnerSetsAnAccount()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        await factory.RemoveAccountAsync(await factory.HouseIdAsync("Riverside"));

        var transfer = await Report(due, PaymentApiFactory.ResidentEmail, 500_000m, "BankTransfer", "VCB-20261020-1234");
        var cash = await Report(due, PaymentApiFactory.ResidentEmail, 500_000m, "Cash");

        Assert.Equal(HttpStatusCode.BadRequest, transfer.StatusCode);
        Assert.Equal("method", (await Body(transfer)).GetProperty("field").GetString());
        Assert.Equal(HttpStatusCode.Created, cash.StatusCode);
    }

    [Fact]
    public async Task ResidentReportsTheFullAmountInCashAndCannotReportItTwice()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);

        var full = await Report(due, PaymentApiFactory.ResidentEmail, Total, "Cash");
        var again = await Report(due, PaymentApiFactory.ResidentEmail, 100_000m, "Cash");

        Assert.Equal(HttpStatusCode.Created, full.StatusCode);
        var data = await Data(full);
        var payment = Assert.Single(data.GetProperty("payments").EnumerateArray());
        Assert.Equal(PaymentMethod.Cash, payment.GetProperty("method").GetString());
        Assert.False(payment.GetProperty("hasEvidence").GetBoolean());
        Assert.Equal(0m, data.GetProperty("due").GetProperty("payableAmount").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Equal("amount", (await Body(again)).GetProperty("field").GetString());
        Assert.Equal(0m, await factory.PaidAmountOfAsync(due));
    }

    [Theory]
    [InlineData(null, "Cash", null, false, "MSG02", "amount")]
    [InlineData(5_000_000.0, "Cash", null, false, "MSG03", "amount")]
    [InlineData(100_000.0, null, null, false, "MSG02", "method")]
    [InlineData(100_000.0, "Momo", null, false, "MSG03", "method")]
    [InlineData(100_000.0, "BankTransfer", null, false, "MSG02", "referenceCode")]
    [InlineData(100_000.0, "Cash", null, true, "MSG03", "evidence")]
    public async Task InvalidPaymentReportsAreRejected(double? amount, string? method, string? reference, bool textFile, string code, string field)
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);

        var response = await Report(due, PaymentApiFactory.ResidentEmail, (decimal?)amount, method, reference,
            textFile ? "not an image"u8.ToArray() : null, textFile ? "receipt.txt" : "receipt.png");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
        Assert.Equal(0, await factory.PaymentCountAsync(due));
    }

    [Fact]
    public async Task OnlyTheDuesResidentCanReportAPayment()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var paid = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10, paid: Total);

        Assert.Equal(HttpStatusCode.NotFound, (await Report(due, PaymentApiFactory.Resident2Email, 100_000m, "Cash")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Report(due, PaymentApiFactory.OwnerEmail, 100_000m, "Cash")).StatusCode);
        var onPaid = await Report(paid, PaymentApiFactory.ResidentEmail, 100_000m, "Cash");
        Assert.Equal(HttpStatusCode.Conflict, onPaid.StatusCode);
        Assert.Equal("DUE_ALREADY_PAID", await Code(onPaid));
        Assert.Equal(0, await factory.PaymentCountAsync(due));
    }

    [Fact]
    public async Task ResidentCanWithdrawOnlyTheirOwnPendingReport()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var reported = await Data(await Report(due, PaymentApiFactory.ResidentEmail, 500_000m, "Cash"));
        var id = reported.GetProperty("payments")[0].GetProperty("id").GetGuid();
        var confirmed = await factory.AddPaymentAsync(due, 100_000m, PaymentStatus.Confirmed);

        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, $"/api/v1/payments/{id}", PaymentApiFactory.Resident2Email)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Send(HttpMethod.Delete, $"/api/v1/payments/{id}", PaymentApiFactory.OwnerEmail)).StatusCode);
        var withdrawn = await Send(HttpMethod.Delete, $"/api/v1/payments/{id}", PaymentApiFactory.ResidentEmail);
        var handled = await Send(HttpMethod.Delete, $"/api/v1/payments/{confirmed}", PaymentApiFactory.ResidentEmail);

        Assert.Equal(HttpStatusCode.OK, withdrawn.StatusCode);
        Assert.Equal(0m, (await Data(withdrawn)).GetProperty("due").GetProperty("pendingAmount").GetDecimal());
        Assert.Equal(HttpStatusCode.Conflict, handled.StatusCode);
        Assert.Equal("PAYMENT_NOT_PENDING", await Code(handled));
        Assert.Equal(1, await factory.PaymentCountAsync(due));
    }

    // ------------------------------------------------------------------ Generate the dues of a period

    [Fact]
    public async Task OwnerGeneratesTheDuesOfAPeriodOnceForEveryActiveContract()
    {
        var period = VietnamTime.DateOf(DateTime.UtcNow).ToString("yyyy-MM", CultureInfo.InvariantCulture);

        var first = await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period });
        var second = await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstData = await Data(first);
        var created = firstData.GetProperty("created").EnumerateArray().ToList();
        Assert.Equal(["A101", "A102"], created.Select(d => d.GetProperty("roomCode").GetString()).Order());
        var a101 = created.Single(d => d.GetProperty("roomCode").GetString() == "A101");
        Assert.Equal(3_500_000m, a101.GetProperty("totalAmount").GetDecimal());
        var next = VietnamTime.DateOf(DateTime.UtcNow).AddMonths(1);
        Assert.Equal(new DateOnly(next.Year, next.Month, 5), DateOnly.Parse(a101.GetProperty("dueDate").GetString()!, CultureInfo.InvariantCulture));
        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, a101.GetProperty("id").GetGuid()));
        // No utility bill is issued in the test data: each room is billed rent only, with a warning.
        Assert.Equal(2, firstData.GetProperty("warnings").EnumerateArray()
            .Count(w => w.GetString()!.Contains("chưa phát hành hóa đơn điện nước", StringComparison.Ordinal)));

        // Running it again would bill twice: refused with the reason.
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("DUES_ALREADY_GENERATED", await Code(second));
    }

    [Fact]
    public async Task GeneratingAPeriodWithoutActiveContractsIsRefused()
    {
        // The seeded contracts start six months ago, so nine months ago no contract was active.
        var period = VietnamTime.DateOf(DateTime.UtcNow).AddMonths(-9).ToString("yyyy-MM", CultureInfo.InvariantCulture);

        var response = await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await Body(response);
        Assert.Equal("NO_CONTRACTS_IN_PERIOD", error.GetProperty("code").GetString());
        Assert.Contains("Không có hợp đồng nào", error.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task APastPeriodIsBilledAsOverdueWithAWarning()
    {
        var period = VietnamTime.DateOf(DateTime.UtcNow).AddMonths(-2).ToString("yyyy-MM", CultureInfo.InvariantCulture);

        var response = await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await Data(response);
        Assert.All(data.GetProperty("created").EnumerateArray(),
            d => Assert.Equal(MonthlyDueStatus.Overdue, d.GetProperty("status").GetString()));
        Assert.Contains(data.GetProperty("warnings").EnumerateArray(), w => w.GetString()!.Contains("đã qua", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, "MSG02")]
    [InlineData("2026/10", "MSG03")]
    [InlineData("1990-01", "MSG03")]
    public async Task GeneratingDuesNeedsAValidRecentPeriod(string? period, string code)
    {
        var response = await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal("period", error.GetProperty("field").GetString());
    }

    [Fact]
    public async Task AFutureMonthCannotBeBilledYet()
    {
        var next = VietnamTime.DateOf(DateTime.UtcNow).AddMonths(1).ToString("yyyy-MM", CultureInfo.InvariantCulture);

        var response = await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period = next });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal("MSG03", error.GetProperty("code").GetString());
        Assert.Equal("period", error.GetProperty("field").GetString());
        Assert.Contains("chưa có hóa đơn điện nước", error.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OnlyOwnersGenerateDuesAndOnlyForTheirOwnMiniHouses()
    {
        var period = VietnamTime.DateOf(DateTime.UtcNow).ToString("yyyy-MM", CultureInfo.InvariantCulture);

        Assert.Equal(HttpStatusCode.Forbidden, (await Post("/api/v1/dues/generate", PaymentApiFactory.ResidentEmail, new { period })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await Post("/api/v1/dues/generate", PaymentApiFactory.OwnerEmail, new { period, miniHouseId = await factory.OtherHouseIdAsync() })).StatusCode);
    }

    // ------------------------------------------------------------------ Receiving bank account

    [Fact]
    public async Task OwnerSetsTheReceivingAccountAndTheResidentSeesItOnTheirDue()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var house = await factory.HouseIdAsync("Riverside");
        var audits = await factory.AuditCountAsync("UpdatePaymentAccount", house);

        var saved = await Send(HttpMethod.Put, $"/api/v1/payments/accounts/{house}", PaymentApiFactory.OwnerEmail,
            new { bankName = " Vietcombank ", accountNumber = "0123 456 789", accountHolder = "Nguyễn Văn Đông", note = "Chi nhánh Cần Thơ" });
        var list = await Data(await Get("/api/v1/payments/accounts", PaymentApiFactory.OwnerEmail));
        var detail = await Data(await Get($"/api/v1/dues/{due}", PaymentApiFactory.ResidentEmail));

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var account = (await Data(saved));
        Assert.Equal("Vietcombank", account.GetProperty("bankName").GetString());
        Assert.Equal("0123456789", account.GetProperty("accountNumber").GetString());
        Assert.Equal("NGUYEN VAN DONG", account.GetProperty("accountHolder").GetString());
        Assert.True(list.EnumerateArray().Single(a => a.GetProperty("miniHouseId").GetGuid() == house).GetProperty("configured").GetBoolean());
        Assert.DoesNotContain(list.EnumerateArray(), a => a.GetProperty("miniHouseName").GetString() == "Other House");
        var receiving = detail.GetProperty("receivingAccount");
        Assert.Equal("0123456789", receiving.GetProperty("accountNumber").GetString());
        Assert.Equal(audits + 1, await factory.AuditCountAsync("UpdatePaymentAccount", house));
    }

    [Theory]
    [InlineData(null, "0123456789", "NGUYEN VAN A", "MSG02", "bankName")]
    [InlineData("V", "0123456789", "NGUYEN VAN A", "MSG03", "bankName")]
    [InlineData("Vietcombank", null, "NGUYEN VAN A", "MSG02", "accountNumber")]
    [InlineData("Vietcombank", "12345", "NGUYEN VAN A", "MSG03", "accountNumber")]
    [InlineData("Vietcombank", "0123abc789", "NGUYEN VAN A", "MSG03", "accountNumber")]
    [InlineData("Vietcombank", "0123456789", " ", "MSG02", "accountHolder")]
    [InlineData("Vietcombank", "0123456789", "NGUYEN VAN 1", "MSG03", "accountHolder")]
    public async Task InvalidReceivingAccountsAreRejected(string? bankName, string? accountNumber, string? holder, string code, string field)
    {
        var house = await factory.HouseIdAsync("Riverside");

        var response = await Send(HttpMethod.Put, $"/api/v1/payments/accounts/{house}", PaymentApiFactory.OwnerEmail,
            new { bankName, accountNumber, accountHolder = holder });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await Body(response);
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
    }

    [Fact]
    public async Task OnlyTheOwnerOfTheMiniHouseSetsItsAccount()
    {
        var body = new { bankName = "MB Bank", accountNumber = "99998888", accountHolder = "OTHER OWNER" };

        Assert.Equal(HttpStatusCode.NotFound,
            (await Send(HttpMethod.Put, $"/api/v1/payments/accounts/{await factory.OtherHouseIdAsync()}", PaymentApiFactory.OwnerEmail, body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await Send(HttpMethod.Put, $"/api/v1/payments/accounts/{await factory.HouseIdAsync("Riverside")}", PaymentApiFactory.ResidentEmail, body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Get("/api/v1/payments/accounts", PaymentApiFactory.ResidentEmail)).StatusCode);
    }

    // ------------------------------------------------------------------ Reminders sent by the owner

    [Fact]
    public async Task OwnerRemindsAResidentAtMostOncePerDay()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);

        var first = await Post($"/api/v1/dues/{due}/remind", PaymentApiFactory.OwnerEmail, new { });
        var again = await Post($"/api/v1/dues/{due}/remind", PaymentApiFactory.OwnerEmail, new { });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.NotEqual(JsonValueKind.Null, (await Data(first)).GetProperty("due").GetProperty("lastRemindedAt").ValueKind);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("ALREADY_REMINDED", await Code(again));
        Assert.Equal(1, await factory.NotificationCountAsync(DatabaseInitializer.DemoIds.Resident, due));
        Assert.Equal(1, await factory.AuditCountAsync("RemindDue", due));
    }

    [Fact]
    public async Task PaidDuesAndOtherOwnersDuesCannotBeReminded()
    {
        var paid = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10, paid: Total);
        var other = await factory.AddDueAsync(PaymentApiFactory.ContractOtherOwner, dueInDays: -5);

        var onPaid = await Post($"/api/v1/dues/{paid}/remind", PaymentApiFactory.OwnerEmail, new { });

        Assert.Equal("DUE_ALREADY_PAID", await Code(onPaid));
        Assert.Equal(HttpStatusCode.NotFound, (await Post($"/api/v1/dues/{other}/remind", PaymentApiFactory.OwnerEmail, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post($"/api/v1/dues/{paid}/remind", PaymentApiFactory.ResidentEmail, new { })).StatusCode);
    }

    [Fact]
    public async Task OneClickRemindsEveryOverdueResidentOnce()
    {
        var overdue = await factory.AddDueAsync(PaymentApiFactory.ContractA102, dueInDays: -4);
        var upcoming = await factory.AddDueAsync(PaymentApiFactory.ContractA102, dueInDays: 10);
        var resident2 = await factory.UserIdAsync(PaymentApiFactory.Resident2Email);

        var first = await Data(await Post("/api/v1/dues/remind-overdue", PaymentApiFactory.OwnerEmail, new { }));
        var second = await Data(await Post("/api/v1/dues/remind-overdue", PaymentApiFactory.OwnerEmail, new { }));

        Assert.True(first.GetProperty("remindedCount").GetInt32() >= 1);
        Assert.Equal(0, second.GetProperty("remindedCount").GetInt32());
        Assert.Equal(2, await factory.NotificationCountAsync(resident2, overdue));     // became overdue + reminder
        Assert.Equal(0, await factory.NotificationCountAsync(resident2, upcoming));
    }

    // ------------------------------------------------------------------ Receipt and audit

    [Fact]
    public async Task ConfirmedPaymentsGetAReceiptAndEveryDecisionIsAudited()
    {
        var due = await factory.AddDueAsync(PaymentApiFactory.ContractA101, dueInDays: 10);
        var pending = await factory.AddPaymentAsync(due, 500_000m, PaymentStatus.Pending);
        var other = await factory.AddPaymentAsync(due, 200_000m, PaymentStatus.Pending);

        var confirmed = await Data(await Post($"/api/v1/payments/{pending}/confirm", PaymentApiFactory.OwnerEmail, new { }));
        await Post($"/api/v1/payments/{other}/reject", PaymentApiFactory.OwnerEmail, new { reason = "Không thấy giao dịch" });
        var recorded = await Data(await Post($"/api/v1/dues/{due}/payments", PaymentApiFactory.OwnerEmail, new { amount = 100_000, method = "Cash" }));

        var payment = confirmed.GetProperty("payments").EnumerateArray().Single(p => p.GetProperty("id").GetGuid() == pending);
        Assert.Matches(@"^PT-\d{8}-[0-9A-F]{8}$", payment.GetProperty("receiptNo").GetString());
        Assert.False(string.IsNullOrWhiteSpace(payment.GetProperty("confirmedByName").GetString()));
        var rejected = recorded.GetProperty("payments").EnumerateArray().Single(p => p.GetProperty("id").GetGuid() == other);
        Assert.Equal(JsonValueKind.Null, rejected.GetProperty("receiptNo").ValueKind);
        Assert.Equal(1, await factory.AuditCountAsync("ConfirmPayment", pending));
        Assert.Equal(1, await factory.AuditCountAsync("RejectPayment", other));
        var recordedId = recorded.GetProperty("payments").EnumerateArray()
            .Single(p => p.GetProperty("amount").GetDecimal() == 100_000m).GetProperty("id").GetGuid();
        Assert.Equal(1, await factory.AuditCountAsync("RecordPayment", recordedId));
    }
}

/// <summary>
/// Core API on an in-memory SQLite database: the demo owner's Mini-House with rooms A101 (demo resident) and A102
/// (second resident), and another owner's Mini-House with one contract. Each test adds its own dues.
/// </summary>
public sealed class PaymentApiFactory : WebApplicationFactory<Program>
{
    public const string GatewaySecret = "test-gateway-secret";
    public const string OwnerEmail = "demo@smartliving.local";
    public const string ResidentEmail = "resident@smartliving.local";
    public const string TechnicianEmail = "technician@smartliving.local";
    public const string AdminEmail = "admin@smartliving.local";
    public const string Resident2Email = "resident2@payments.test";
    public const string OtherOwnerEmail = "owner2@payments.test";

    public static readonly Guid ContractA101 = Guid.Parse("77000000-0000-0000-0000-000000000001");
    public static readonly Guid ContractA102 = Guid.Parse("77000000-0000-0000-0000-000000000002");
    public static readonly Guid ContractOtherOwner = Guid.Parse("77000000-0000-0000-0000-000000000003");

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly Dictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);
    private bool _seeded;
    private int _period;

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Gateway-Secret", GatewaySecret);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.UseSetting("Auth:RequestsPerMinutePerIp", "100000");
        builder.UseSetting("Gateway:RequireGateway", "true");
        builder.UseSetting("Gateway:SharedSecret", GatewaySecret);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<SmartLivingDbContext>>();
            services.AddDbContext<SmartLivingDbContext>(o => o.UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteRowVersionModelCustomizer>());
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage, MemoryFileStorage>();
        });
    }

    public async Task SeedAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_seeded)
            {
                return;
            }
            await WithDbAsync(async db =>
            {
                var now = DateTime.UtcNow;
                var today = VietnamTime.DateOf(now);
                var owner = DatabaseInitializer.DemoIds.Owner;
                var resident2User = new User(Guid.NewGuid(), Resident2Email, "Second Resident", null, UserRoles.Resident,
                    DatabaseInitializer.DemoPasswordHash, UserStatus.Active, now);
                var otherOwner = new User(Guid.NewGuid(), OtherOwnerEmail, "Other Owner", null, UserRoles.Owner,
                    DatabaseInitializer.DemoPasswordHash, UserStatus.Active, now);
                db.Users.AddRange(resident2User, otherOwner);

                var house = new MiniHouse(Guid.NewGuid(), owner, "Riverside", "45 Duong 3/2", null, null, "Can Tho", null, null, now);
                var otherHouse = new MiniHouse(Guid.NewGuid(), otherOwner.Id, "Other House", "2 Other Street", null, null, "Can Tho", null, null, now);
                var a101 = new Room(Guid.NewGuid(), house.Id, "A101", 1, 25, 3_500_000, 3, now);
                var a102 = new Room(Guid.NewGuid(), house.Id, "A102", 1, 20, 3_200_000, 2, now);
                var c101 = new Room(Guid.NewGuid(), otherHouse.Id, "C101", 1, 16, 2_500_000, 2, now);
                var resident = new Resident(Guid.NewGuid(), owner, DatabaseInitializer.DemoIds.Resident, "Demo Resident", "093203000111", null, ResidentEmail, null, now);
                var resident2 = new Resident(Guid.NewGuid(), owner, resident2User.Id, "Second Resident", "089202000222", null, Resident2Email, null, now);
                var resident3 = new Resident(Guid.NewGuid(), otherOwner.Id, null, "Third Resident", "086304000333", null, null, null, now);
                db.MiniHouses.AddRange(house, otherHouse);
                db.Rooms.AddRange(a101, a102, c101);
                db.Residents.AddRange(resident, resident2, resident3);
                db.Contracts.AddRange(
                    new RentalContract(ContractA101, "HD-A101", house.Id, a101.Id, resident.Id, today.AddMonths(-6), today.AddMonths(6), 3_500_000, 7_000_000, 5, owner, now),
                    new RentalContract(ContractA102, "HD-A102", house.Id, a102.Id, resident2.Id, today.AddMonths(-6), today.AddMonths(6), 3_200_000, 6_400_000, 5, owner, now),
                    new RentalContract(ContractOtherOwner, "HD-C101", otherHouse.Id, c101.Id, resident3.Id, today.AddMonths(-6), today.AddMonths(6), 2_500_000, 5_000_000, 5, otherOwner.Id, now));
                // Contracts are signed elsewhere (FE-05); here they are simply active, as in the demo seed.
                foreach (var entry in db.ChangeTracker.Entries<RentalContract>())
                {
                    entry.Property(c => c.Status).CurrentValue = ContractStatus.Active;
                }
                await db.SaveChangesAsync();
            });
            _seeded = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>A due of 4,000,000 VND in a period of its own, due in <paramref name="dueInDays"/> days, with <paramref name="paid"/> already paid.</summary>
    public async Task<Guid> AddDueAsync(Guid contractId, int dueInDays, decimal paid = 0)
    {
        await SeedAsync();
        var n = Interlocked.Increment(ref _period);
        var period = string.Create(CultureInfo.InvariantCulture, $"{2100 + n / 12}-{n % 12 + 1:00}");
        var id = Guid.NewGuid();
        await WithDbAsync(async db =>
        {
            var now = DateTime.UtcNow;
            var due = new MonthlyDue(id, contractId, null, period, 3_500_000m, 500_000m, 0, VietnamTime.DateOf(now).AddDays(dueInDays), now);
            db.MonthlyDues.Add(due);
            if (paid > 0)
            {
                db.Entry(due).Property(d => d.PaidAmount).CurrentValue = paid;
                db.Entry(due).Property(d => d.Status).CurrentValue = paid >= due.TotalAmount ? MonthlyDueStatus.Paid : MonthlyDueStatus.PartiallyPaid;
            }
            await db.SaveChangesAsync();
        });
        return id;
    }

    /// <summary>A payment the resident reported (Pending) or an already confirmed one; the due's paid amount is not changed.</summary>
    public async Task<Guid> AddPaymentAsync(Guid dueId, decimal amount, string status)
    {
        var id = Guid.NewGuid();
        await WithDbAsync(async db =>
        {
            var payment = new Payment(id, dueId, amount, PaymentMethod.BankTransfer, "ACB-TEST-0001", DateTime.UtcNow.AddHours(-1),
                DatabaseInitializer.DemoIds.Resident, DateTime.UtcNow);
            if (status == PaymentStatus.Confirmed)
            {
                payment.Confirm(DatabaseInitializer.DemoIds.Owner, DateTime.UtcNow);
            }
            db.Payments.Add(payment);
            await db.SaveChangesAsync();
        });
        return id;
    }

    public Task<decimal> PaidAmountOfAsync(Guid dueId) =>
        QueryAsync(db => db.MonthlyDues.AsNoTracking().Where(d => d.Id == dueId).Select(d => d.PaidAmount).SingleAsync());

    public Task<string> StatusOfAsync(Guid dueId) =>
        QueryAsync(db => db.MonthlyDues.AsNoTracking().Where(d => d.Id == dueId).Select(d => d.Status).SingleAsync());

    public Task<string> PeriodOfAsync(Guid dueId) =>
        QueryAsync(db => db.MonthlyDues.AsNoTracking().Where(d => d.Id == dueId).Select(d => d.PeriodMonth).SingleAsync());

    public Task<Guid> HouseIdAsync(string name) =>
        QueryAsync(db => db.MiniHouses.AsNoTracking().Where(h => h.Name == name).Select(h => h.Id).SingleAsync());

    public Task<Guid> UserIdAsync(string email) =>
        QueryAsync(db => db.Users.AsNoTracking().Where(u => u.Email == email).Select(u => u.Id).SingleAsync());

    public Task<int> AuditCountAsync(string action, Guid entityId) =>
        QueryAsync(db => db.AuditLogs.AsNoTracking().CountAsync(a => a.Action == action && a.EntityId == entityId.ToString()));

    public Task RemoveAccountAsync(Guid houseId) =>
        WithDbAsync(db => db.Set<PaymentAccount>().Where(a => a.MiniHouseId == houseId).ExecuteDeleteAsync());

    public Task<int> PaymentCountAsync(Guid dueId) =>
        QueryAsync(db => db.Payments.AsNoTracking().CountAsync(p => p.MonthlyDueId == dueId));

    public Task<Guid> OtherHouseIdAsync() =>
        QueryAsync(db => db.MiniHouses.AsNoTracking().Where(h => h.Name == "Other House").Select(h => h.Id).SingleAsync());

    public Task<int> NotificationCountAsync(Guid userId, Guid dueId) =>
        QueryAsync(db => db.Notifications.AsNoTracking().CountAsync(n => n.UserId == userId && n.ReferenceId == dueId
                                                                         && n.Type == NotificationType.Payment));

    /// <summary>Access token of <paramref name="email"/> (cached; every account uses the demo password).</summary>
    public async Task<string> TokenAsync(HttpClient client, string email)
    {
        if (_tokens.TryGetValue(email, out var cached))
        {
            return cached;
        }
        var response = await client.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative),
            new { email, password = DatabaseInitializer.DemoPassword });
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("accessToken").GetString()!;
        _tokens[email] = token;
        return token;
    }

    private async Task WithDbAsync(Func<SmartLivingDbContext, Task> work)
    {
        using var scope = Services.CreateScope();
        await work(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    private async Task<T> QueryAsync<T>(Func<SmartLivingDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<SmartLivingDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            _lock.Dispose();
        }
    }
}
