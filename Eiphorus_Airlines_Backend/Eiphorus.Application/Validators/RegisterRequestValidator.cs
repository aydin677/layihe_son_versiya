using Eiphorus.Application.DTOs.Auth;

namespace Eiphorus.Application.Validators;

/// <summary>
/// RegisterRequest için temel doğrulama kuralları.
/// FluentValidation entegrasyonu ilerleyen aşamada eklenecek.
/// Şu an manuel validation metodları içerir.
/// </summary>
public static class RegisterRequestValidator
{
    public static IEnumerable<string> Validate(RegisterRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.FirstName))
            errors.Add("First name is required.");

        if (string.IsNullOrWhiteSpace(request.LastName))
            errors.Add("Last name is required.");

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            errors.Add("A valid email address is required.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            errors.Add("Password must be at least 8 characters.");

        if (request.Password != request.ConfirmPassword)
            errors.Add("Passwords do not match.");

        if (string.IsNullOrWhiteSpace(request.DocumentNumber))
            errors.Add("Document number is required.");

        if (request.BirthDate == default)
            errors.Add("Birth date is required.");
        else
        {
            // Age validation: must be 18+
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - request.BirthDate.Year;
            if (request.BirthDate > today.AddYears(-age)) age--;
            if (age < 18)
                errors.Add("You must be at least 18 years old to register.");
        }

        if (request.ExpiryDate == default)
            errors.Add("Document expiry date is required.");
        else
        {
            // Expiry validation: document must not be expired (using server UTC)
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (request.ExpiryDate < today)
                errors.Add("Your document has expired. Please use a valid document.");
        }

        if (string.IsNullOrWhiteSpace(request.Citizenship))
            errors.Add("Citizenship is required.");

        return errors;
    }
}
