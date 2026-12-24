using MiPos.Application.Catalog.Services;
using MiPos.Application.Common.Exceptions;

namespace MiPos.UnitTests.Catalog;

public class ProductImageNormalizerTests
{
    private const string TinyPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

    [Fact]
    public void NormalizesRawPngBase64IntoCanonicalDataUri()
    {
        var result = ProductImageNormalizer.Normalize(TinyPngBase64);

        Assert.Equal($"data:image/png;base64,{TinyPngBase64}", result);
    }

    [Fact]
    public void AcceptsDataUriInput()
    {
        var result = ProductImageNormalizer.Normalize($"data:image/png;base64,{TinyPngBase64}");

        Assert.Equal($"data:image/png;base64,{TinyPngBase64}", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReturnsNullForEmptyInput(string? input)
    {
        Assert.Null(ProductImageNormalizer.Normalize(input));
    }

    [Theory]
    [InlineData("no-es-base64")]
    [InlineData("data:text/plain;base64,bm90YW5pbWFnZQ==")]
    [InlineData("data:image/svg+xml;base64,PHN2Zy8+")]
    public void RejectsInvalidFormats(string input)
    {
        var exception = Assert.Throws<BusinessValidationException>(() => ProductImageNormalizer.Normalize(input));

        Assert.Equal("Imagen inválida", exception.Title);
    }

    [Fact]
    public void RejectsImagesLargerThanTwoMegabytes()
    {
        var oversized = Convert.ToBase64String(new byte[(2 * 1024 * 1024) + 1]);

        var exception = Assert.Throws<BusinessValidationException>(() => ProductImageNormalizer.Normalize(oversized));

        Assert.Equal("Imagen demasiado grande", exception.Title);
    }

    [Fact]
    public void UpdateKeepsCurrentImageWhenOmittedAndClearsWhenEmpty()
    {
        const string current = "data:image/png;base64,current";
        Assert.Equal(current, ProductImageNormalizer.NormalizeForUpdate(null, current));
        Assert.Null(ProductImageNormalizer.NormalizeForUpdate("", current));
    }
}
