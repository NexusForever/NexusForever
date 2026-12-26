using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusForever.Database.World.Model;

namespace NexusForever.Database.World.Configuration
{
    public class ExperienceBaseConfiguration : IEntityTypeConfiguration<ExperienceBaseModel>
    {
        public void Configure(EntityTypeBuilder<ExperienceBaseModel> builder)
        {
            builder.ToTable("experience_base");

            builder.HasKey(e => e.Level)
                .HasName("PRIMARY");

            builder.Property(e => e.Level)
                .HasColumnName("level")
                .HasColumnType("int(10) unsigned")
                .ValueGeneratedNever();

            builder.Property(e => e.Base)
                .HasColumnName("base")
                .HasColumnType("float");

            builder.HasData(
                new ExperienceBaseModel
                {
                    Level = 1,
                    Base  = 38f
                },
                new ExperienceBaseModel
                {
                    Level = 2,
                    Base  = 40f
                },
                new ExperienceBaseModel
                {
                    Level = 3,
                    Base  = 45f
                },
                new ExperienceBaseModel
                {
                    Level = 4,
                    Base  = 51f
                },
                new ExperienceBaseModel
                {
                    Level = 5,
                    Base  = 60f
                },
                new ExperienceBaseModel
                {
                    Level = 6,
                    Base  = 86f
                },
                new ExperienceBaseModel
                {
                    Level = 7,
                    Base  = 98f
                },
                new ExperienceBaseModel
                {
                    Level = 8,
                    Base  = 113f
                },
                new ExperienceBaseModel
                {
                    Level = 9,
                    Base  = 131f
                },
                new ExperienceBaseModel
                {
                    Level = 10,
                    Base  = 150f
                },
                new ExperienceBaseModel
                {
                    Level = 11,
                    Base  = 172f
                },
                new ExperienceBaseModel
                {
                    Level = 12,
                    Base  = 195f
                },
                new ExperienceBaseModel
                {
                    Level = 13,
                    Base  = 221f
                },
                new ExperienceBaseModel
                {
                    Level = 14,
                    Base  = 248f
                },
                new ExperienceBaseModel
                {
                    Level = 15,
                    Base  = 278f
                },
                new ExperienceBaseModel
                {
                    Level = 16,
                    Base  = 311f
                },
                new ExperienceBaseModel
                {
                    Level = 17,
                    Base  = 345f
                },
                new ExperienceBaseModel
                {
                    Level = 18,
                    Base  = 382f
                },
                new ExperienceBaseModel
                {
                    Level = 19,
                    Base  = 420f
                },
                new ExperienceBaseModel
                {
                    Level = 20,
                    Base  = 461f
                },
                new ExperienceBaseModel
                {
                    Level = 21,
                    Base  = 503f
                },
                new ExperienceBaseModel
                {
                    Level = 22,
                    Base  = 548f
                },
                new ExperienceBaseModel
                {
                    Level = 23,
                    Base  = 596f
                },
                new ExperienceBaseModel
                {
                    Level = 24,
                    Base  = 645f
                },
                new ExperienceBaseModel
                {
                    Level = 25,
                    Base  = 751f
                },
                new ExperienceBaseModel
                {
                    Level = 26,
                    Base  = 869f
                },
                new ExperienceBaseModel
                {
                    Level = 27,
                    Base  = 1003f
                },
                new ExperienceBaseModel
                {
                    Level = 28,
                    Base  = 1149f
                },
                new ExperienceBaseModel
                {
                    Level = 29,
                    Base  = 1314f
                },
                new ExperienceBaseModel
                {
                    Level = 30,
                    Base  = 1495f
                },
                new ExperienceBaseModel
                {
                    Level = 31,
                    Base  = 1694f
                },
                new ExperienceBaseModel
                {
                    Level = 32,
                    Base  = 1913f
                },
                new ExperienceBaseModel
                {
                    Level = 33,
                    Base  = 2155f
                },
                new ExperienceBaseModel
                {
                    Level = 34,
                    Base  = 2415f
                },
                new ExperienceBaseModel
                {
                    Level = 35,
                    Base  = 2701f
                },
                new ExperienceBaseModel
                {
                    Level = 36,
                    Base  = 3012f
                },
                new ExperienceBaseModel
                {
                    Level = 37,
                    Base  = 3349f
                },
                new ExperienceBaseModel
                {
                    Level = 38,
                    Base  = 3502f
                },
                new ExperienceBaseModel
                {
                    Level = 39,
                    Base  = 3668f
                },
                new ExperienceBaseModel
                {
                    Level = 40,
                    Base  = 3839f
                },
                new ExperienceBaseModel
                {
                    Level = 41,
                    Base  = 4022f
                },
                new ExperienceBaseModel
                {
                    Level = 42,
                    Base  = 4214f
                },
                new ExperienceBaseModel
                {
                    Level = 43,
                    Base  = 4415f
                },
                new ExperienceBaseModel
                {
                    Level = 44,
                    Base  = 4624f
                },
                new ExperienceBaseModel
                {
                    Level = 45,
                    Base  = 4846f
                },
                new ExperienceBaseModel
                {
                    Level = 46,
                    Base  = 5073f
                },
                new ExperienceBaseModel
                {
                    Level = 47,
                    Base  = 5313f
                },
                new ExperienceBaseModel
                {
                    Level = 48,
                    Base  = 5561f
                },
                new ExperienceBaseModel
                {
                    Level = 49,
                    Base  = 5820f
                },
                new ExperienceBaseModel
                {
                    Level = 50,
                    Base  = 6078f
                });
        }
    }
}
