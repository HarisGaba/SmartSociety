using QRCoder;

namespace SmartSociety.Services
{
    public class QrCodeService
    {
        /// <summary>
        /// Generates a QR code for the given text and returns it as a Base64 PNG string.
        /// Use directly in <img src="data:image/png;base64,..." />
        /// </summary>
        public string GenerateQrBase64(string text, int pixelsPerModule = 6)
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var bytes = qrCode.GetGraphic(pixelsPerModule);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// Returns the full data URI for use in src= attributes.
        /// </summary>
        public string GenerateQrDataUri(string text, int pixelsPerModule = 6)
        {
            return "data:image/png;base64," + GenerateQrBase64(text, pixelsPerModule);
        }
    }
}
