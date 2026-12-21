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
            throw new ValidationException("Geçerli bir e-posta adresi girin.");
        }

        ValidatePassword(password);

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new ValidationException("Ad ve soyad boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ValidationException("Telefon numarası boş olamaz.");
        }
    }

    public static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            throw new ValidationException($"Parola en az {MinPasswordLength} karakter olmalı.");
        }

        if (Encoding.UTF8.GetByteCount(password) > MaxPasswordBytes)
        {
            throw new ValidationException($"Parola en fazla {MaxPasswordBytes} bayt (yaklaşık {MaxPasswordBytes} karakter) olabilir.");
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
