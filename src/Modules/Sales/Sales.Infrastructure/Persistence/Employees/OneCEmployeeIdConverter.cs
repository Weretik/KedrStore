using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Sales.Domain.Employees;

namespace Sales.Infrastructure.Persistence.Employees;

/// <summary>Stores a <see cref="OneCEmployeeId"/> as its 1C code text.</summary>
internal sealed class OneCEmployeeIdConverter() : ValueConverter<OneCEmployeeId, string>(
    id => id.Value,
    value => OneCEmployeeId.FromStorage(value));
