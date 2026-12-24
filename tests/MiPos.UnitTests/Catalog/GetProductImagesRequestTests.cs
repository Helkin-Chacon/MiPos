using System.ComponentModel.DataAnnotations;
using MiPos.Application.Catalog.Requests;

namespace MiPos.UnitTests.Catalog;

public class GetProductImagesRequestTests
{
    [Fact]
    public void AcceptsBetweenOneAndTwentyProductIds()
    {
        Assert.Empty(Validate(new GetProductImagesRequest { ProductIds = [Guid.NewGuid()] }));
        Assert.Empty(Validate(new GetProductImagesRequest
        {
            ProductIds = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToList()
        }));
    }

    [Fact]
    public void RejectsEmptyProductIdList()
    {
        Assert.NotEmpty(Validate(new GetProductImagesRequest { ProductIds = [] }));
    }

    [Fact]
    public void RejectsMoreThanTwentyProductIds()
    {
        Assert.NotEmpty(Validate(new GetProductImagesRequest
        {
            ProductIds = Enumerable.Range(0, 21).Select(_ => Guid.NewGuid()).ToList()
        }));
    }

    private static List<ValidationResult> Validate(GetProductImagesRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }
}
