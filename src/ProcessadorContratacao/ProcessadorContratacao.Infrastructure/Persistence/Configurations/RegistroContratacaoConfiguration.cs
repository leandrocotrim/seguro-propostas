using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProcessadorContratacao.Domain.Entities;

namespace ProcessadorContratacao.Infrastructure.Persistence.Configurations;

public class RegistroContratacaoConfiguration : IEntityTypeConfiguration<RegistroContratacao>
{
    public void Configure(EntityTypeBuilder<RegistroContratacao> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.ContratacaoId).IsRequired();
        builder.HasIndex(r => r.ContratacaoId).IsUnique();
        builder.Property(r => r.PropostaId).IsRequired();
        builder.Property(r => r.DataContratacao).IsRequired();
        builder.Property(r => r.DataProcessamento).IsRequired();
    }
}
