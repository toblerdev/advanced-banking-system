using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Audit;
using ABS.Infrastructure.Persistence.Models.Customer;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;

namespace ABS.Infrastructure.Persistence;

/// <summary>
/// EF Core persistence boundary for the ABS banking data model.
/// One database per financial institution.
/// </summary>
public sealed class BankingDbContext : DbContext
{
    public BankingDbContext(
        DbContextOptions<BankingDbContext> options)
        : base(options)
    {
    }

    public DbSet<CurrencyRecord> Currencies =>
        Set<CurrencyRecord>();

    public DbSet<SyntheticDataAuthorizationRecord> SyntheticDataAuthorizations =>
        Set<SyntheticDataAuthorizationRecord>();

    public DbSet<BankConfigurationRecord> BankConfigurations =>
        Set<BankConfigurationRecord>();

    public DbSet<CreationAuditRecord> CreationAudits =>
        Set<CreationAuditRecord>();

    public DbSet<CustomerTypeRecord> CustomerTypes =>
        Set<CustomerTypeRecord>();

    public DbSet<CustomerStatusRecord> CustomerStatuses =>
        Set<CustomerStatusRecord>();

    public DbSet<AccountTypeRecord> AccountTypes =>
        Set<AccountTypeRecord>();

    public DbSet<AccountStatusRecord> AccountStatuses =>
        Set<AccountStatusRecord>();

    public DbSet<CustomerRecord> Customers =>
        Set<CustomerRecord>();

    public DbSet<IndividualCustomerRecord> IndividualCustomers =>
        Set<IndividualCustomerRecord>();

    public DbSet<AccountProductRecord> AccountProducts =>
        Set<AccountProductRecord>();

    public DbSet<AccountRecord> Accounts =>
        Set<AccountRecord>();

    public DbSet<RelationshipRoleRecord> RelationshipRoles =>
        Set<RelationshipRoleRecord>();

    public DbSet<CustomerAccountRecord> CustomerAccounts =>
        Set<CustomerAccountRecord>();

    public DbSet<RestrictionTypeRecord> RestrictionTypes =>
        Set<RestrictionTypeRecord>();

    public DbSet<AccountRestrictionRecord> AccountRestrictions =>
        Set<AccountRestrictionRecord>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ABS-171: Isolated synthetic-preview customer numbering.
        // This sequence is independent of the internal customer identity.
        modelBuilder.HasSequence<long>(
                "preview_customer_number_seq",
                "configuration")
            .StartsAt(1)
            .IncrementsBy(1)
            .HasMin(1)
            .HasMax(99999999)
            .IsCyclic(false);

        // Apply explicit persistence mappings from this assembly.
        // Individual entity configurations will be introduced
        // incrementally as part of ABS-172.
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(BankingDbContext).Assembly);
    }
}
