using ContratacaoService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ContratacaoService.Infrastructure.Persistence.Configurations;

public class ContratacaoConfiguration : IEntityTypeConfiguration<Contratacao>
{
    public void Configure(EntityTypeBuilder<Contratacao> builder)
    {
        builder.ToTable("Contratacoes");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.PropostaId)
            .IsRequired();

        builder.HasIndex(c => c.PropostaId)
            .IsUnique();

        builder.Property(c => c.DataContratacao)
            .IsRequired();
    }
}
