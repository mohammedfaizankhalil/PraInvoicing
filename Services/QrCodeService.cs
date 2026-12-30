using QRCoder;

namespace PraInvoicing.Web.Services;

public class QrCodeService
{
    public string GenerateBase64Png(string content)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(data);
        var pngBytes = qrCode.GetGraphic(8);
        return $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
    }
}
