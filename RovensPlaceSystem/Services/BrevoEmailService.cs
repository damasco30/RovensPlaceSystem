using System.Net.Http.Json;

namespace RovensPlaceSystem.Services;

public sealed class BrevoEmailService(HttpClient http, IConfiguration configuration, ILogger<BrevoEmailService> logger)
{
    public const string SenderName = "Roven's Place Resort Reservations";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration["BREVO_API_KEY"]) &&
        GuestEmailAccessService.TryNormalizeEmail(configuration["GUEST_EMAIL_FROM"], out _);

    public bool IsPreview => configuration.GetValue<bool>("PREVIEW_MODE");
    public bool IsPreviewAddress(string email) => IsPreview && email.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase);

    public string SiteUrl => IsPreview
        ? "https://rovensplace-preview.onrender.com"
        : "https://rovensplacesystem.onrender.com";

    public enum SendResult { Accepted, Rejected, Unconfirmed }

    public async Task<SendResult> SendAsync(string email, string subject, string body, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            return SendResult.Rejected;

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", configuration["BREVO_API_KEY"]!.Trim());
        request.Content = JsonContent.Create(new
        {
            sender = new { name = SenderName, email = configuration["GUEST_EMAIL_FROM"]!.Trim() },
            to = new[] { new { email } },
            subject,
            textContent = body
        });

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
                return SendResult.Accepted;

            var status = (int)response.StatusCode;
            logger.LogWarning("Brevo returned HTTP {StatusCode} for a transactional email.", status);
            return status is >= 400 and < 500 && status != 408 ? SendResult.Rejected : SendResult.Unconfirmed;
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("The transactional email request could not be confirmed.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The transactional email request timed out.");
        }

        return SendResult.Unconfirmed;
    }
}
