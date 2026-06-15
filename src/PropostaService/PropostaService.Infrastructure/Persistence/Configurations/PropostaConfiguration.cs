using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropostaService.Domain.Entities;
using PropostaService.Domain.Enums;

namespace PropostaService.Infrastructure.Persistence.Configurations;

public class PropostaConfiguration : IEntityTypeConfiguration<Proposta>
{
    public void Configure(EntityTypeBuilder<Proposta> builder)
    {
        builder.ToTable("Propostas");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.NomeSegurado)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.TipoSeguro)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.ValorProposto)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion<int>()
            .IsRequired()
            .HasSentinel(StatusProposta.EmAnalise);

        builder.Property(p => p.DataCriacao)
            .IsRequired();

        builder.HasIndex(p => p.Status);
    }
}
