using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ABS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBankingSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "account");

            migrationBuilder.EnsureSchema(
                name: "configuration");

            migrationBuilder.EnsureSchema(
                name: "audit");

            migrationBuilder.EnsureSchema(
                name: "customer");

            migrationBuilder.CreateTable(
                name: "account_statuses",
                schema: "account",
                columns: table => new
                {
                    account_status_id = table.Column<long>(type: "bigint", nullable: false),
                    account_status_code = table.Column<string>(type: "character(2)", nullable: false),
                    description = table.Column<string>(type: "character varying(100)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_statuses", x => x.account_status_id);
                    table.CheckConstraint("ck_account_statuses_code_format", "account_status_code ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_account_statuses_description_not_blank", "length(btrim(description)) > 0");
                    table.CheckConstraint("ck_account_statuses_id_positive", "account_status_id > 0");
                });

            migrationBuilder.CreateTable(
                name: "account_types",
                schema: "account",
                columns: table => new
                {
                    account_type_id = table.Column<long>(type: "bigint", nullable: false),
                    account_type_code = table.Column<string>(type: "character(2)", nullable: false),
                    description = table.Column<string>(type: "character varying(100)", nullable: false),
                    is_assignable = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_types", x => x.account_type_id);
                    table.CheckConstraint("ck_account_types_code_format", "account_type_code ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_account_types_description_not_blank", "length(btrim(description)) > 0");
                    table.CheckConstraint("ck_account_types_id_positive", "account_type_id > 0");
                    table.CheckConstraint("ck_account_types_timestamp_order", "updated_at >= created_at");
                });

            migrationBuilder.CreateTable(
                name: "creation_audits",
                schema: "audit",
                columns: table => new
                {
                    creation_audit_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    entity_type = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    entity_id = table.Column<long>(type: "bigint", nullable: false),
                    actor_id = table.Column<long>(type: "bigint", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_creation_audits", x => x.creation_audit_id);
                    table.CheckConstraint("ck_creation_audits_actor_id", "actor_id > 0");
                    table.CheckConstraint("ck_creation_audits_correlation_id", "correlation_id <> '00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("ck_creation_audits_entity_id", "entity_id > 0");
                    table.CheckConstraint("ck_creation_audits_entity_type", "entity_type IN ('CUSTOMER', 'ACCOUNT')");
                    table.CheckConstraint("ck_creation_audits_reason", "length(btrim(reason)) > 0 AND reason = btrim(reason)");
                });

            migrationBuilder.CreateTable(
                name: "currencies",
                schema: "configuration",
                columns: table => new
                {
                    currency_id = table.Column<long>(type: "bigint", nullable: false),
                    currency_code = table.Column<string>(type: "character(3)", nullable: false),
                    currency_numeric_code = table.Column<string>(type: "character(3)", nullable: false),
                    currency_name = table.Column<string>(type: "character varying(100)", nullable: false),
                    minor_unit_digits = table.Column<short>(type: "smallint", nullable: false),
                    is_supported = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_currencies", x => x.currency_id);
                    table.CheckConstraint("ck_currencies_currency_code_format", "currency_code ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_currencies_currency_id_positive", "currency_id > 0");
                    table.CheckConstraint("ck_currencies_currency_name_not_blank", "length(btrim(currency_name)) > 0");
                    table.CheckConstraint("ck_currencies_currency_numeric_code_format", "currency_numeric_code ~ '^[0-9]{3}$'");
                    table.CheckConstraint("ck_currencies_minor_unit_digits", "minor_unit_digits BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_currencies_timestamp_order", "updated_at >= created_at");
                });

            migrationBuilder.CreateTable(
                name: "customer_statuses",
                schema: "customer",
                columns: table => new
                {
                    customer_status_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_status_code = table.Column<string>(type: "character(2)", nullable: false),
                    description = table.Column<string>(type: "character varying(100)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customer_statuses", x => x.customer_status_id);
                    table.CheckConstraint("ck_customer_statuses_code_format", "customer_status_code ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_customer_statuses_description_not_blank", "length(btrim(description)) > 0");
                    table.CheckConstraint("ck_customer_statuses_id_positive", "customer_status_id > 0");
                });

            migrationBuilder.CreateTable(
                name: "customer_types",
                schema: "customer",
                columns: table => new
                {
                    customer_type_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_type_code = table.Column<string>(type: "character(2)", nullable: false),
                    description = table.Column<string>(type: "character varying(100)", nullable: false),
                    is_assignable = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customer_types", x => x.customer_type_id);
                    table.CheckConstraint("ck_customer_types_code_format", "customer_type_code ~ '^[A-Z]{2}$'");
                    table.CheckConstraint("ck_customer_types_description_not_blank", "length(btrim(description)) > 0");
                    table.CheckConstraint("ck_customer_types_id_positive", "customer_type_id > 0");
                });

            migrationBuilder.CreateTable(
                name: "relationship_roles",
                schema: "account",
                columns: table => new
                {
                    relationship_role_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_code = table.Column<string>(type: "character varying(20)", nullable: false),
                    description = table.Column<string>(type: "character varying(255)", nullable: false),
                    is_primary_owner = table.Column<bool>(type: "boolean", nullable: false),
                    is_joint_owner = table.Column<bool>(type: "boolean", nullable: false),
                    is_primary_borrower = table.Column<bool>(type: "boolean", nullable: false),
                    is_co_borrower = table.Column<bool>(type: "boolean", nullable: false),
                    can_view_balance = table.Column<bool>(type: "boolean", nullable: false),
                    can_view_transactions = table.Column<bool>(type: "boolean", nullable: false),
                    can_deposit = table.Column<bool>(type: "boolean", nullable: false),
                    can_withdraw = table.Column<bool>(type: "boolean", nullable: false),
                    can_transfer = table.Column<bool>(type: "boolean", nullable: false),
                    can_close_account = table.Column<bool>(type: "boolean", nullable: false),
                    can_manage_signers = table.Column<bool>(type: "boolean", nullable: false),
                    can_manage_beneficiaries = table.Column<bool>(type: "boolean", nullable: false),
                    is_assignable = table.Column<bool>(type: "boolean", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_relationship_roles", x => x.relationship_role_id);
                    table.CheckConstraint("ck_relationship_roles_code_format", "role_code ~ '^[A-Z0-9_-]{1,20}$'");
                    table.CheckConstraint("ck_relationship_roles_description_canonical", "length(btrim(description)) > 0 AND description = btrim(description)");
                    table.CheckConstraint("ck_relationship_roles_id_positive", "relationship_role_id > 0");
                    table.CheckConstraint("ck_relationship_roles_ownership_exclusive", "(is_primary_owner::integer + is_joint_owner::integer + is_primary_borrower::integer + is_co_borrower::integer) <= 1");
                    table.CheckConstraint("ck_relationship_roles_timestamp_order", "created_at <= effective_from AND created_at <= updated_at");
                });

            migrationBuilder.CreateTable(
                name: "restriction_types",
                schema: "account",
                columns: table => new
                {
                    restriction_type_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    restriction_code = table.Column<string>(type: "character varying(20)", nullable: false),
                    description = table.Column<string>(type: "character varying(255)", nullable: false),
                    block_deposits = table.Column<bool>(type: "boolean", nullable: false),
                    block_withdrawals = table.Column<bool>(type: "boolean", nullable: false),
                    block_transfers_in = table.Column<bool>(type: "boolean", nullable: false),
                    block_transfers_out = table.Column<bool>(type: "boolean", nullable: false),
                    block_account_closure = table.Column<bool>(type: "boolean", nullable: false),
                    block_ownership_changes = table.Column<bool>(type: "boolean", nullable: false),
                    is_assignable = table.Column<bool>(type: "boolean", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_restriction_types", x => x.restriction_type_id);
                    table.CheckConstraint("ck_restriction_types_blocking_flags", "(block_deposits::integer + block_withdrawals::integer + block_transfers_in::integer + block_transfers_out::integer + block_account_closure::integer + block_ownership_changes::integer) >= 1");
                    table.CheckConstraint("ck_restriction_types_code_format", "restriction_code ~ '^[A-Z0-9_-]{1,20}$'");
                    table.CheckConstraint("ck_restriction_types_description_canonical", "length(btrim(description)) > 0 AND description = btrim(description)");
                    table.CheckConstraint("ck_restriction_types_id_positive", "restriction_type_id > 0");
                    table.CheckConstraint("ck_restriction_types_timestamp_order", "created_at <= effective_from AND effective_from <= updated_at");
                });

            migrationBuilder.CreateTable(
                name: "account_products",
                schema: "account",
                columns: table => new
                {
                    account_product_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    account_type_id = table.Column<long>(type: "bigint", nullable: false),
                    product_code = table.Column<string>(type: "character(20)", nullable: false),
                    description = table.Column<string>(type: "character varying(255)", nullable: false),
                    currency_id = table.Column<long>(type: "bigint", nullable: false),
                    max_joint_owners = table.Column<int>(type: "integer", nullable: true),
                    max_co_borrowers = table.Column<int>(type: "integer", nullable: true),
                    dormancy_enabled = table.Column<bool>(type: "boolean", nullable: true),
                    dormancy_threshold_days = table.Column<int>(type: "integer", nullable: true),
                    allow_dormant_deposits = table.Column<bool>(type: "boolean", nullable: true),
                    require_dormancy_reactivation = table.Column<bool>(type: "boolean", nullable: true),
                    minimum_opening_deposit = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    minimum_balance = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    allow_overdraft = table.Column<bool>(type: "boolean", nullable: false),
                    allow_individual_customers = table.Column<bool>(type: "boolean", nullable: false),
                    allow_organization_customers = table.Column<bool>(type: "boolean", nullable: false),
                    is_assignable = table.Column<bool>(type: "boolean", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_products", x => x.account_product_id);
                    table.UniqueConstraint("uq_account_products_id_currency", x => new { x.account_product_id, x.currency_id });
                    table.CheckConstraint("ck_account_products_co_borrowers", "max_co_borrowers IS NULL OR max_co_borrowers >= 0");
                    table.CheckConstraint("ck_account_products_code_format", "btrim(product_code) ~ '^[A-Z0-9_-]{1,20}$'");
                    table.CheckConstraint("ck_account_products_description_canonical", "length(btrim(description)) > 0 AND description = btrim(description)");
                    table.CheckConstraint("ck_account_products_dormancy_threshold", "dormancy_threshold_days IS NULL OR dormancy_threshold_days > 0");
                    table.CheckConstraint("ck_account_products_id_positive", "account_product_id > 0");
                    table.CheckConstraint("ck_account_products_joint_owners", "max_joint_owners IS NULL OR max_joint_owners >= 0");
                    table.CheckConstraint("ck_account_products_minimum_balance", "minimum_balance >= 0");
                    table.CheckConstraint("ck_account_products_minimum_opening", "minimum_opening_deposit >= 0");
                    table.CheckConstraint("ck_account_products_preview_policies", "allow_overdraft = FALSE AND allow_organization_customers = FALSE");
                    table.CheckConstraint("ck_account_products_timestamp_order", "created_at <= effective_from AND created_at <= updated_at");
                    table.ForeignKey(
                        name: "fk_account_products_account_types",
                        column: x => x.account_type_id,
                        principalSchema: "account",
                        principalTable: "account_types",
                        principalColumn: "account_type_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_products_currencies",
                        column: x => x.currency_id,
                        principalSchema: "configuration",
                        principalTable: "currencies",
                        principalColumn: "currency_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bank_configuration",
                schema: "configuration",
                columns: table => new
                {
                    bank_configuration_id = table.Column<long>(type: "bigint", nullable: false),
                    base_currency_id = table.Column<long>(type: "bigint", nullable: false),
                    default_max_joint_owners = table.Column<int>(type: "integer", nullable: false),
                    default_max_co_borrowers = table.Column<int>(type: "integer", nullable: false),
                    default_dormancy_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    default_dormancy_threshold_days = table.Column<int>(type: "integer", nullable: false),
                    default_allow_dormant_deposits = table.Column<bool>(type: "boolean", nullable: false),
                    default_require_dormancy_reactivation = table.Column<bool>(type: "boolean", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bank_configuration", x => x.bank_configuration_id);
                    table.CheckConstraint("ck_bank_configuration_dormancy_threshold", "default_dormancy_threshold_days > 0");
                    table.CheckConstraint("ck_bank_configuration_max_co_borrowers", "default_max_co_borrowers >= 0");
                    table.CheckConstraint("ck_bank_configuration_max_joint_owners", "default_max_joint_owners >= 0");
                    table.CheckConstraint("ck_bank_configuration_singleton_id", "bank_configuration_id = 1");
                    table.CheckConstraint("ck_bank_configuration_timestamp_order", "created_at <= effective_from AND effective_from <= updated_at");
                    table.ForeignKey(
                        name: "fk_bank_configuration_base_currency",
                        column: x => x.base_currency_id,
                        principalSchema: "configuration",
                        principalTable: "currencies",
                        principalColumn: "currency_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customers",
                schema: "customer",
                columns: table => new
                {
                    customer_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    customer_number = table.Column<string>(type: "character varying(20)", nullable: false),
                    customer_type_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_status_id = table.Column<long>(type: "bigint", nullable: false),
                    status_effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.customer_id);
                    table.CheckConstraint("ck_customers_id_positive", "customer_id > 0");
                    table.CheckConstraint("ck_customers_number_format", "customer_number ~ '^[A-Z0-9_-]{1,20}$'");
                    table.CheckConstraint("ck_customers_timestamp_order", "created_at <= status_effective_from AND status_effective_from <= updated_at");
                    table.ForeignKey(
                        name: "fk_customers_customer_statuses",
                        column: x => x.customer_status_id,
                        principalSchema: "customer",
                        principalTable: "customer_statuses",
                        principalColumn: "customer_status_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_customers_customer_types",
                        column: x => x.customer_type_id,
                        principalSchema: "customer",
                        principalTable: "customer_types",
                        principalColumn: "customer_type_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "accounts",
                schema: "account",
                columns: table => new
                {
                    account_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    account_number = table.Column<string>(type: "character varying(20)", nullable: false),
                    account_product_id = table.Column<long>(type: "bigint", nullable: false),
                    account_status_id = table.Column<long>(type: "bigint", nullable: false),
                    currency_id = table.Column<long>(type: "bigint", nullable: false),
                    current_balance = table.Column<decimal>(type: "numeric(19,4)", nullable: false),
                    status_effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    product_effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts", x => x.account_id);
                    table.CheckConstraint("ck_accounts_id_positive", "account_id > 0");
                    table.CheckConstraint("ck_accounts_number_format", "account_number ~ '^[0-9]{1,20}$'");
                    table.CheckConstraint("ck_accounts_timestamp_order", "created_at <= updated_at AND status_effective_from BETWEEN created_at AND updated_at AND product_effective_from BETWEEN created_at AND updated_at");
                    table.ForeignKey(
                        name: "fk_accounts_account_statuses",
                        column: x => x.account_status_id,
                        principalSchema: "account",
                        principalTable: "account_statuses",
                        principalColumn: "account_status_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_accounts_product_currency",
                        columns: x => new { x.account_product_id, x.currency_id },
                        principalSchema: "account",
                        principalTable: "account_products",
                        principalColumns: new[] { "account_product_id", "currency_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "individual_customers",
                schema: "customer",
                columns: table => new
                {
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    first_name = table.Column<string>(type: "character varying(100)", nullable: false),
                    middle_name = table.Column<string>(type: "character varying(100)", nullable: true),
                    last_name = table.Column<string>(type: "character varying(100)", nullable: false),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_individual_customers", x => x.customer_id);
                    table.CheckConstraint("ck_individual_customers_birth_date", "date_of_birth > DATE '0001-01-01'");
                    table.CheckConstraint("ck_individual_customers_first_name_canonical", "length(btrim(first_name)) > 0 AND first_name = btrim(first_name)");
                    table.CheckConstraint("ck_individual_customers_id_positive", "customer_id > 0");
                    table.CheckConstraint("ck_individual_customers_last_name_canonical", "length(btrim(last_name)) > 0 AND last_name = btrim(last_name)");
                    table.CheckConstraint("ck_individual_customers_middle_name_canonical", "middle_name IS NULL OR (length(btrim(middle_name)) > 0 AND middle_name = btrim(middle_name))");
                    table.ForeignKey(
                        name: "fk_individual_customers_customers",
                        column: x => x.customer_id,
                        principalSchema: "customer",
                        principalTable: "customers",
                        principalColumn: "customer_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "account_restrictions",
                schema: "account",
                columns: table => new
                {
                    account_restriction_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    account_id = table.Column<long>(type: "bigint", nullable: false),
                    restriction_type_id = table.Column<long>(type: "bigint", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_restrictions", x => x.account_restriction_id);
                    table.CheckConstraint("ck_account_restrictions_account_id_positive", "account_id > 0");
                    table.CheckConstraint("ck_account_restrictions_id_positive", "account_restriction_id > 0");
                    table.CheckConstraint("ck_account_restrictions_reason_canonical", "length(btrim(reason)) > 0 AND reason = btrim(reason) AND reason !~ '[[:cntrl:]]'");
                    table.CheckConstraint("ck_account_restrictions_type_id_positive", "restriction_type_id > 0");
                    table.ForeignKey(
                        name: "fk_account_restrictions_accounts",
                        column: x => x.account_id,
                        principalSchema: "account",
                        principalTable: "accounts",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_restrictions_restriction_types",
                        column: x => x.restriction_type_id,
                        principalSchema: "account",
                        principalTable: "restriction_types",
                        principalColumn: "restriction_type_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_accounts",
                schema: "account",
                columns: table => new
                {
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    account_id = table.Column<long>(type: "bigint", nullable: false),
                    relationship_role_id = table.Column<long>(type: "bigint", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp(6) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customer_accounts", x => new { x.customer_id, x.account_id });
                    table.CheckConstraint("ck_customer_accounts_account_id_positive", "account_id > 0");
                    table.CheckConstraint("ck_customer_accounts_customer_id_positive", "customer_id > 0");
                    table.CheckConstraint("ck_customer_accounts_role_id_positive", "relationship_role_id > 0");
                    table.ForeignKey(
                        name: "fk_customer_accounts_accounts",
                        column: x => x.account_id,
                        principalSchema: "account",
                        principalTable: "accounts",
                        principalColumn: "account_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_customer_accounts_customers",
                        column: x => x.customer_id,
                        principalSchema: "customer",
                        principalTable: "customers",
                        principalColumn: "customer_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_customer_accounts_relationship_roles",
                        column: x => x.relationship_role_id,
                        principalSchema: "account",
                        principalTable: "relationship_roles",
                        principalColumn: "relationship_role_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "account",
                table: "account_statuses",
                columns: new[] { "account_status_id", "account_status_code", "description" },
                values: new object[,]
                {
                    { 1L, "PE", "Pending" },
                    { 2L, "OP", "Open" },
                    { 3L, "DO", "Dormant" },
                    { 4L, "CL", "Closed" },
                    { 5L, "CA", "Cancelled" }
                });

            migrationBuilder.InsertData(
                schema: "account",
                table: "account_types",
                columns: new[] { "account_type_id", "account_type_code", "created_at", "description", "is_assignable", "updated_at" },
                values: new object[,]
                {
                    { 1L, "CK", new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Checking", true, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { 2L, "SV", new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Savings", true, new DateTimeOffset(new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.InsertData(
                schema: "customer",
                table: "customer_statuses",
                columns: new[] { "customer_status_id", "customer_status_code", "description" },
                values: new object[,]
                {
                    { 1L, "PE", "Pending" },
                    { 2L, "AC", "Active" },
                    { 3L, "IA", "Inactive" },
                    { 4L, "DE", "Deceased" }
                });

            migrationBuilder.InsertData(
                schema: "customer",
                table: "customer_types",
                columns: new[] { "customer_type_id", "customer_type_code", "description", "is_assignable" },
                values: new object[,]
                {
                    { 1L, "IN", "Individual", true },
                    { 2L, "OR", "Organization", false }
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_products_account_type_id",
                schema: "account",
                table: "account_products",
                column: "account_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_account_products_currency_id",
                schema: "account",
                table: "account_products",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "uq_account_products_product_code",
                schema: "account",
                table: "account_products",
                column: "product_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_account_restrictions_account_id",
                schema: "account",
                table: "account_restrictions",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_restrictions_restriction_type_id",
                schema: "account",
                table: "account_restrictions",
                column: "restriction_type_id");

            migrationBuilder.CreateIndex(
                name: "uq_account_statuses_code",
                schema: "account",
                table: "account_statuses",
                column: "account_status_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_account_types_code",
                schema: "account",
                table: "account_types",
                column: "account_type_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accounts_account_product_id_currency_id",
                schema: "account",
                table: "accounts",
                columns: new[] { "account_product_id", "currency_id" });

            migrationBuilder.CreateIndex(
                name: "IX_accounts_account_status_id",
                schema: "account",
                table: "accounts",
                column: "account_status_id");

            migrationBuilder.CreateIndex(
                name: "uq_accounts_account_number",
                schema: "account",
                table: "accounts",
                column: "account_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bank_configuration_base_currency_id",
                schema: "configuration",
                table: "bank_configuration",
                column: "base_currency_id");

            migrationBuilder.CreateIndex(
                name: "ix_creation_audits_correlation_id",
                schema: "audit",
                table: "creation_audits",
                column: "correlation_id");

            migrationBuilder.CreateIndex(
                name: "ix_creation_audits_entity_history",
                schema: "audit",
                table: "creation_audits",
                columns: new[] { "entity_type", "entity_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "uq_currencies_currency_code",
                schema: "configuration",
                table: "currencies",
                column: "currency_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_currencies_currency_numeric_code",
                schema: "configuration",
                table: "currencies",
                column: "currency_numeric_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_accounts_account_id",
                schema: "account",
                table: "customer_accounts",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_customer_accounts_relationship_role_id",
                schema: "account",
                table: "customer_accounts",
                column: "relationship_role_id");

            migrationBuilder.CreateIndex(
                name: "uq_customer_statuses_code",
                schema: "customer",
                table: "customer_statuses",
                column: "customer_status_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_customer_types_code",
                schema: "customer",
                table: "customer_types",
                column: "customer_type_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customers_customer_status_id",
                schema: "customer",
                table: "customers",
                column: "customer_status_id");

            migrationBuilder.CreateIndex(
                name: "IX_customers_customer_type_id",
                schema: "customer",
                table: "customers",
                column: "customer_type_id");

            migrationBuilder.CreateIndex(
                name: "uq_customers_customer_number",
                schema: "customer",
                table: "customers",
                column: "customer_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_relationship_roles_role_code",
                schema: "account",
                table: "relationship_roles",
                column: "role_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_restriction_types_restriction_code",
                schema: "account",
                table: "restriction_types",
                column: "restriction_code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_restrictions",
                schema: "account");

            migrationBuilder.DropTable(
                name: "bank_configuration",
                schema: "configuration");

            migrationBuilder.DropTable(
                name: "creation_audits",
                schema: "audit");

            migrationBuilder.DropTable(
                name: "customer_accounts",
                schema: "account");

            migrationBuilder.DropTable(
                name: "individual_customers",
                schema: "customer");

            migrationBuilder.DropTable(
                name: "restriction_types",
                schema: "account");

            migrationBuilder.DropTable(
                name: "accounts",
                schema: "account");

            migrationBuilder.DropTable(
                name: "relationship_roles",
                schema: "account");

            migrationBuilder.DropTable(
                name: "customers",
                schema: "customer");

            migrationBuilder.DropTable(
                name: "account_statuses",
                schema: "account");

            migrationBuilder.DropTable(
                name: "account_products",
                schema: "account");

            migrationBuilder.DropTable(
                name: "customer_statuses",
                schema: "customer");

            migrationBuilder.DropTable(
                name: "customer_types",
                schema: "customer");

            migrationBuilder.DropTable(
                name: "account_types",
                schema: "account");

            migrationBuilder.DropTable(
                name: "currencies",
                schema: "configuration");
        }
    }
}
