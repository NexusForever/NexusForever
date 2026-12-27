using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusForever.Database.World.Model;

namespace NexusForever.Database.World.Configuration
{
    public class ExperienceDifferentialConfiguration : IEntityTypeConfiguration<ExperienceDifferentialModel>
    {
        public void Configure(EntityTypeBuilder<ExperienceDifferentialModel> builder)
        {
            builder.ToTable("experience_differential");

            builder.HasKey(e => e.Differential)
                .HasName("PRIMARY");

            builder.Property(e => e.Differential)
                .HasColumnName("differential")
                .HasColumnType("int(10)")
                .ValueGeneratedNever();

            builder.Property(e => e.Multiplier)
                .HasColumnName("multiplier")
                .HasColumnType("float");

            builder.HasData(
                new ExperienceDifferentialModel
                {
                    Differential = -4,
                    Multiplier   = 0.0f
                },
                new ExperienceDifferentialModel
                {
                    Differential = -3,
                    Multiplier   = 0.50f
                },
                new ExperienceDifferentialModel
                {
                    Differential = -2,
                    Multiplier   = 0.70f
                },
                new ExperienceDifferentialModel
                {
                    Differential = -1,
                    Multiplier   = 0.90f
                },
                new ExperienceDifferentialModel
                {
                    Differential = 0,
                    Multiplier   = 1.0f
                },
                new ExperienceDifferentialModel
                {
                    Differential = 1,
                    Multiplier   = 1.02f
                },
                new ExperienceDifferentialModel
                {
                    Differential = 2,
                    Multiplier   = 1.04f
                },
                new ExperienceDifferentialModel
                {
                    Differential = 3,
                    Multiplier   = 1.07f
                },
                new ExperienceDifferentialModel
                {
                    Differential = 4,
                    Multiplier   = 1.10f
                });
        }
    }
}
