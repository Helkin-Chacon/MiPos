using System.ComponentModel.DataAnnotations;
using MiPos.Domain.Entities.RestaurantTables;

namespace MiPos.Application.RestaurantTables.Requests;

public class CreateRestaurantTablesRequest
{
    [Range(1, RestaurantTable.MaximumBatchSize)]
    public int TableCount { get; set; }
}
