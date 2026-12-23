using System.ComponentModel.DataAnnotations;

namespace ServiceHub.Application.Catalogue;

public sealed class ImageUrlAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        if (value is null || string.IsNullOrWhiteSpace(value.ToString()))
            return ValidationResult.Success;

        var imageUrl = value.ToString()!;

        // Allow local application image paths.
        if (imageUrl.StartsWith("/images/", StringComparison.Ordinal)
            && !imageUrl.Contains("..")
            && !imageUrl.Contains('\\')
            && !imageUrl.Contains('?')
            && !imageUrl.Contains('#'))
        {
            return ValidationResult.Success;
        }

        // Allow external HTTP and HTTPS URLs.
        if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp ||
                uri.Scheme == Uri.UriSchemeHttps))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(
            "ImageUrl must be a valid HTTP/HTTPS URL or a local path starting with /images/.");
    }
}