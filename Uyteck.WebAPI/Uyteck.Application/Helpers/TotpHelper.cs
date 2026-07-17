using System.Security.Cryptography;
using System.Text;

namespace Uyteck.Application.Helpers;

/// <summary>
/// RFC 6238 TOTP (Time-based One-Time Password) helper.
/// Compatible with Google Authenticator, Authy, Microsoft Authenticator.
/// </summary>
public static class TotpHelper
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int TimeStepSeconds   = 30;
    private const int Digits            = 6;

    /// <summary>Generates a cryptographically random 20-byte Base32-encoded secret.</summary>
    public static string GenerateSecret()
    {
        var bytes = new byte[20];
        RandomNumberGenerator.Fill(bytes);
        return Base32Encode(bytes);
    }

    /// <summary>
    /// Returns an otpauth:// URI for QR-code scanning.
    /// The frontend can render this via a QR library (e.g. qrcode.js).
    /// </summary>
    public static string GetTotpUri(string secret, string accountEmail, string issuer = "Enterprise Admin")
        => $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountEmail)}"
         + $"?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits={Digits}&period={TimeStepSeconds}";

    /// <summary>
    /// Verifies a 6-digit TOTP code.
    /// Allows ±1 time-step window to compensate for clock drift.
    /// </summary>
    public static bool VerifyCode(string secret, string code)
    {
        if (!long.TryParse(code, out var codeInt) || code.Length != Digits)
            return false;

        var keyBytes = Base32Decode(secret);
        var counter  = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / TimeStepSeconds;

        for (var delta = -1L; delta <= 1L; delta++)
        {
            if (ComputeTotp(keyBytes, counter + delta) == codeInt)
                return true;
        }
        return false;
    }

    // ── Internals ────────────────────────────────────────────────────────────

    private static long ComputeTotp(byte[] key, long counter)
    {
        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counterBytes);

        var offset = hash[^1] & 0x0f;
        var binary = ((hash[offset]     & 0x7f) << 24)
                   | ((hash[offset + 1] & 0xff) << 16)
                   | ((hash[offset + 2] & 0xff) << 8)
                   |  (hash[offset + 3] & 0xff);

        return binary % (long)Math.Pow(10, Digits);
    }

    private static string Base32Encode(byte[] data)
    {
        var sb       = new StringBuilder();
        int buffer   = data[0];
        int next     = 1;
        int bitsLeft = 8;

        while (bitsLeft > 0 || next < data.Length)
        {
            if (bitsLeft < 5)
            {
                if (next < data.Length)
                {
                    buffer   <<= 8;
                    buffer    |= data[next++] & 0xff;
                    bitsLeft  += 8;
                }
                else
                {
                    var pad = 5 - bitsLeft;
                    buffer   <<= pad;
                    bitsLeft  += pad;
                }
            }
            var index = 0x1f & (buffer >> (bitsLeft - 5));
            bitsLeft -= 5;
            sb.Append(Base32Alphabet[index]);
        }
        return sb.ToString();
    }

    private static byte[] Base32Decode(string input)
    {
        input = input.ToUpperInvariant().TrimEnd('=');
        var output    = new byte[input.Length * 5 / 8];
        int bitBuffer = 0;
        int bitsLeft  = 0;
        int outputPos = 0;

        foreach (var c in input)
        {
            var val = Base32Alphabet.IndexOf(c);
            if (val < 0) continue;
            bitBuffer = (bitBuffer << 5) | val;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                output[outputPos++] = (byte)(bitBuffer >> (bitsLeft - 8));
                bitsLeft -= 8;
            }
        }
        return output[..outputPos];
    }
}
