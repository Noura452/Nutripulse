using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NutriPulse.Models;

namespace NutriPulse.Data.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.Age).IsRequired();
        builder.ToTable(tableBuilder =>
            tableBuilder.HasCheckConstraint("CK_AspNetUsers_Age", "[Age] >= 0 AND [Age] <= 150"));
    }
}
