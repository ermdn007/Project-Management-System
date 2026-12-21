using System.Net.Mail;
using System.Text;
using Backend.Common;

namespace Backend.Modules.Auth;

// B-02: hesap oluştururken girdiyi backend'de doğrular (arayüz kontrolü güvenlik sayılmaz).
public static class AccountInputValidator
{
    public const int MinPasswordLength = 10;

    // BCrypt yalnızca ilk 72 baytı kullanır; daha uzun parolanın fazlası sessizce yok sayılır.
    public const int MaxPasswordBytes = 72;

    public static void Validate(string? email, string? password, string? firstName, string? lastName, string? phone)
    {
        if (!IsValidEmail(email))
        {
            throw new ValidationException("account.emailInvalid", "Enter a valid email address.");
        }

        ValidatePassword(password);

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new ValidationException("account.nameRequired", "First name and last name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ValidationException("account.phoneRequired", "Phone number cannot be empty.");
        }
    }

    public static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            throw new ValidationException(
                "account.passwordTooShort",
                $"Password must be at least {MinPasswordLength} characters.",
                new { min = MinPasswordLength });
        }

        if (Encoding.UTF8.GetByteCount(password) > MaxPasswordBytes)
        {
            throw new ValidationException(
                "account.passwordTooLong",
                $"Password can be at most {MaxPasswordBytes} bytes (about {MaxPasswordBytes} characters).",
                new { max = MaxPasswordBytes });
        }
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254 || email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        // MailAddress "a@b" gibi noktasız alan adlarını da kabul eder; gerçek bir alan adı için nokta şart.
        if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
        {
            return false;
        }

        return parsed.Host.Contains('.');
    }
}
