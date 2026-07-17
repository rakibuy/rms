namespace Uyteck.Application.Services.Interfaces;

/// <summary>Generates QR code images on-the-fly from a URL — no entity/storage, purely a rendering helper.</summary>
public interface IQrCodeService
{
    /// <summary>Renders a PNG QR code encoding the given text/URL.</summary>
    byte[] GeneratePng(string content);
}
