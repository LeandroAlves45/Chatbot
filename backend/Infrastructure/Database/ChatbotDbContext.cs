using Domain.Entities;
using Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

/// <summary>
/// Contexto EF Core para PostgreSQL.
/// Migrations geradas aqui, nunca manualmente.
/// </summary>
public class ChatbotDbContext : DbContext
{
    /// <summary>
    /// Construtor injetado pelo DI em runtime e pelo EF tools em design time.
    /// </summary>
    public ChatbotDbContext(DbContextOptions<ChatbotDbContext> options) : base(options) { }

    // Um DBSet por entidade, expõe cada tabela como collecção consultável.
    public DbSet<User> Users => Set<User>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Attachment> Attachments => Set<Attachment>();

    /// <summary>
    /// Configuração de entidades, índices, constraints e seed data.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // --- User ---
        modelBuilder.Entity<User>()
            .HasKey(u => u.Id);
        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .HasMaxLength(255)
            .IsRequired();
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();
        modelBuilder.Entity<User>()
            .Property(u => u.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        // --- Conversation ---
        modelBuilder.Entity<Conversation>()
            .HasKey(c => c.Id);
        // Id é sempre gerado no domínio (CreateConversationUseCase -> Guid.NewGuid()),
        // nunca pela BD — mesma razão da configuração equivalente em Message.
        modelBuilder.Entity<Conversation>()
            .Property(c => c.Id)
            .ValueGeneratedNever();
        modelBuilder.Entity<Conversation>()
            .Property(c => c.Title)
            .HasMaxLength(ConversationRules.MaxTitleLength)
            .HasDefaultValue("New Conversation")
            .IsRequired();
        modelBuilder.Entity<Conversation>()
            .HasOne(c => c.User)
            .WithMany(u => u.Conversations)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // --- Message ---
        modelBuilder.Entity<Message>()
            .HasKey(m => m.Id);
        // Id é sempre gerado no domínio (Conversation.AddMessage -> Guid.NewGuid()),
        // nunca pela BD. Sem isto, o EF pode assumir incorretamente que uma Message
        // nova (com Id já preenchido, adicionada via conversation.Messages.Add) já
        // existe na BD e gerar um UPDATE em vez de um INSERT.
        modelBuilder.Entity<Message>()
            .Property(m => m.Id)
            .ValueGeneratedNever();
        modelBuilder.Entity<Message>()
            .Property(m => m.Role)
            .HasMaxLength(50)
            .IsRequired();
        modelBuilder.Entity<Message>()
            .Property(m => m.Content)
            .IsRequired();
        modelBuilder.Entity<Message>()
            .Property(m => m.ImageUrl)
            .HasMaxLength(500);
        modelBuilder.Entity<Message>()
            .Property(m => m.ConversationId);
        modelBuilder.Entity<Message>()
            .HasIndex(m => m.ConversationId);
        modelBuilder.Entity<Message>()
            .Property(m => m.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<Message>()
            .HasIndex(m => m.CreatedAt);
        modelBuilder.Entity<Message>()
            .HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Message>()
            .Property(m => m.AttachmentId);
        modelBuilder.Entity<Message>()
            .HasIndex(m => m.AttachmentId)
            .IsUnique();
        modelBuilder.Entity<Message>()
            .HasOne(m => m.Attachment)
            .WithOne(a => a.Message)
            .HasForeignKey<Message>(m => m.AttachmentId)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Message>()
            .HasIndex(m => new
            {
                m.ConversationId,
                m.CreatedAt,
                m.Id
            });
        // CHECK constraints para role
        modelBuilder.Entity<Message>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_messages_role",
                "\"Role\" IN ('user', 'assistant')"));

        // --- Attachment ---
        modelBuilder.Entity<Attachment>(attachment =>
        {
            attachment.HasKey(item => item.Id);
            attachment.Property(item => item.Id)
                .ValueGeneratedNever();
            attachment.Property(item => item.StoragePath)
                .HasMaxLength(500)
                .IsRequired();
            attachment.Property(item => item.ContentType)
                .HasMaxLength(50)
                .IsRequired();
            attachment.Property(item => item.SizeInBytes)
                .IsRequired();
            attachment.Property(item => item.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
            attachment.HasIndex(item => item.ConversationId);
            attachment.HasIndex(item => item.CreatedAt);
            attachment.HasOne(item => item.Conversation)
                .WithMany(conversation => conversation.Attachments)
                .HasForeignKey(item => item.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // --- Seed: utilizador único do MVP ---
        SeedDefaultUser(modelBuilder);
    }

    /// <summary>
    /// Insere o utilizador fixo na migration inicial.
    /// </summary>
    private static void SeedDefaultUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasData(new User
            {
                Id = DefaultUser.Id,
                Email = DefaultUser.Email,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
    }
}
