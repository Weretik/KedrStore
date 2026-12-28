using Sales.Domain.Employees;

namespace Sales.Infrastructure.Persistence.Employees;

public sealed class OneCEmployeeConfiguration : IEntityTypeConfiguration<OneCEmployee>
{
    public void Configure(EntityTypeBuilder<OneCEmployee> builder)
    {
        builder.ToTable("OneCEmployees");
        builder.HasKey(employee => employee.Id);
        builder.Property(employee => employee.Id).ValueGeneratedNever();
        builder.Property(employee => employee.Name).HasMaxLength(OneCEmployee.MaxNameLength).IsRequired();
        builder.Property(employee => employee.Email).HasMaxLength(OneCEmployee.MaxContactLength);
        builder.Property(employee => employee.Phone).HasMaxLength(OneCEmployee.MaxContactLength);
    }
}
