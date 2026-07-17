using QRCoder;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Generates QR codes on-the-fly via QRCoder — no entity, nothing is persisted.
/// Uses PngByteQRCode (pure managed renderer) rather than the System.Drawing-based renderer,
/// so it works the same regardless of platform.</summary>
public class QrCodeService : IQrCodeService
{
    public byte[] GeneratePng(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        var pngQrCode = new PngByteQRCode(data);
        return pngQrCode.GetGraphic(20); // 20px per module
    }
}
