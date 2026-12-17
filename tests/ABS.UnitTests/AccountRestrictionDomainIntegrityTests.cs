using System.Reflection;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class AccountRestrictionDomainIntegrityTests
{
    [Theory]
    [InlineData(typeof(RestrictionType))]
    [InlineData(typeof(AccountRestriction))]
    [InlineData(typeof(AccountRestrictionChangeContext))]
    [InlineData(typeof(AccountRestrictionSnapshot))]
    [InlineData(typeof(AccountRestrictionEvaluationResult))]
    [InlineData(typeof(AccountRestrictionArchivalInstruction))]
    public void DomainType_IsSealed(Type domainType)
    {
        Assert.True(domainType.IsSealed);
    }

    [Theory]
    [InlineData(typeof(RestrictionType))]
    [InlineData(typeof(AccountRestriction))]
    [InlineData(typeof(AccountRestrictionEvaluationResult))]
    [InlineData(typeof(AccountRestrictionArchivalInstruction))]
    public void DomainType_HasNoPublicConstructors(
        Type domainType)
    {
        Assert.Empty(
            domainType.GetConstructors(
                BindingFlags.Public |
                BindingFlags.Instance));
    }

    [Theory]
    [InlineData(typeof(RestrictionType))]
    [InlineData(typeof(AccountRestriction))]
    [InlineData(typeof(AccountRestrictionChangeContext))]
    [InlineData(typeof(AccountRestrictionSnapshot))]
    [InlineData(typeof(AccountRestrictionEvaluationResult))]
    [InlineData(typeof(AccountRestrictionArchivalInstruction))]
    public void DomainType_HasNoPublicPropertySetters(
        Type domainType)
    {
        PropertyInfo[] properties =
            domainType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance);

        Assert.All(
            properties,
            property => Assert.Null(
                property.GetSetMethod(nonPublic: false)));
    }

    [Theory]
    [InlineData(typeof(RestrictionType))]
    [InlineData(typeof(AccountRestriction))]
    [InlineData(typeof(AccountRestrictionChangeContext))]
    [InlineData(typeof(AccountRestrictionSnapshot))]
    [InlineData(typeof(AccountRestrictionEvaluationResult))]
    [InlineData(typeof(AccountRestrictionArchivalInstruction))]
    public void DomainType_HasNoPublicInstanceFields(
        Type domainType)
    {
        Assert.Empty(
            domainType.GetFields(
                BindingFlags.Public |
                BindingFlags.Instance));
    }

    [Theory]
    [InlineData(typeof(RestrictionType))]
    [InlineData(typeof(AccountRestriction))]
    [InlineData(typeof(AccountRestrictionChangeContext))]
    [InlineData(typeof(AccountRestrictionSnapshot))]
    [InlineData(typeof(AccountRestrictionEvaluationResult))]
    [InlineData(typeof(AccountRestrictionArchivalInstruction))]
    public void DomainType_HasNoPublicInstanceMutators(
        Type domainType)
    {
        MethodInfo[] methods =
            domainType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.DoesNotContain(
            methods,
            method => !method.IsSpecialName);
    }

    [Theory]
    [InlineData(typeof(RestrictionType))]
    [InlineData(typeof(AccountRestriction))]
    public void Entity_HasOnlyApprovedFactories(
        Type entityType)
    {
        MethodInfo[] methods =
            GetPublicStaticMethods(entityType);

        string[] actualNames = methods
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[] { "Create", "Reconstitute" },
            actualNames);

        Assert.All(
            methods,
            method => Assert.Equal(
                entityType,
                method.ReturnType));
    }

    [Fact]
    public void RestrictionType_Create_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(RestrictionType),
            "Create");

        AssertParameters(
            method,
            "isAssignable",
            ("restrictionCode", typeof(string)),
            ("description", typeof(string)),
            ("timestamp", typeof(DateTimeOffset)),
            ("blockDeposits", typeof(bool)),
            ("blockWithdrawals", typeof(bool)),
            ("blockTransfersIn", typeof(bool)),
            ("blockTransfersOut", typeof(bool)),
            ("blockAccountClosure", typeof(bool)),
            ("blockOwnershipChanges", typeof(bool)),
            ("isAssignable", typeof(bool)));
    }

    [Fact]
    public void RestrictionType_Reconstitute_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(RestrictionType),
            "Reconstitute");

        AssertParameters(
            method,
            null,
            ("restrictionTypeId", typeof(long)),
            ("restrictionCode", typeof(string)),
            ("description", typeof(string)),
            ("effectiveFrom", typeof(DateTimeOffset)),
            ("createdAt", typeof(DateTimeOffset)),
            ("updatedAt", typeof(DateTimeOffset)),
            ("blockDeposits", typeof(bool)),
            ("blockWithdrawals", typeof(bool)),
            ("blockTransfersIn", typeof(bool)),
            ("blockTransfersOut", typeof(bool)),
            ("blockAccountClosure", typeof(bool)),
            ("blockOwnershipChanges", typeof(bool)),
            ("isAssignable", typeof(bool)));
    }

    [Fact]
    public void AccountRestriction_Create_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(AccountRestriction),
            "Create");

        AssertParameters(
            method,
            null,
            ("account", typeof(BankAccount)),
            ("restrictionType", typeof(RestrictionType)),
            ("reason", typeof(string)),
            ("changeContext",
                typeof(AccountRestrictionChangeContext)));
    }

    [Fact]
    public void AccountRestriction_Reconstitute_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(AccountRestriction),
            "Reconstitute");

        AssertParameters(
            method,
            null,
            ("accountRestrictionId", typeof(long)),
            ("accountId", typeof(long)),
            ("restrictionTypeId", typeof(long)),
            ("effectiveFrom", typeof(DateTimeOffset)),
            ("reason", typeof(string)));
    }

    [Fact]
    public void ChangeContext_HasApprovedConstructor()
    {
        ConstructorInfo constructor =
            Assert.Single(
                typeof(AccountRestrictionChangeContext)
                    .GetConstructors());

        AssertParameters(
            constructor,
            null,
            ("actorId", typeof(long)),
            ("changeReason", typeof(string)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void Snapshot_HasApprovedConstructor()
    {
        ConstructorInfo constructor =
            Assert.Single(
                typeof(AccountRestrictionSnapshot)
                    .GetConstructors());

        AssertParameters(
            constructor,
            null,
            ("accountId", typeof(long)),
            ("effectiveAt", typeof(DateTimeOffset)),
            ("restrictions",
                typeof(IEnumerable<AccountRestriction>)),
            ("restrictionTypes",
                typeof(IEnumerable<RestrictionType>)),
            ("isComplete", typeof(bool)),
            ("isVerified", typeof(bool)));
    }

    [Fact]
    public void Snapshot_ExposesReadOnlyCollectionContracts()
    {
        Assert.Equal(
            typeof(IReadOnlyList<AccountRestriction>),
            typeof(AccountRestrictionSnapshot)
                .GetProperty(
                    nameof(AccountRestrictionSnapshot.Restrictions))!
                .PropertyType);

        Assert.Equal(
            typeof(IReadOnlyList<RestrictionType>),
            typeof(AccountRestrictionSnapshot)
                .GetProperty(
                    nameof(AccountRestrictionSnapshot.RestrictionTypes))!
                .PropertyType);
    }

    [Theory]
    [InlineData(typeof(AccountRestrictionChangeContext))]
    [InlineData(typeof(AccountRestrictionSnapshot))]
    [InlineData(typeof(AccountRestrictionEvaluationResult))]
    [InlineData(typeof(AccountRestrictionArchivalInstruction))]
    public void ValueObject_HasNoPublicStaticFactories(
        Type domainType)
    {
        Assert.Empty(GetPublicStaticMethods(domainType));
    }

    [Fact]
    public void ArchivalInstruction_ExposesApprovedProperties()
    {
        AssertPublicProperties(
            typeof(AccountRestrictionArchivalInstruction),
            "AccountRestrictionId",
            "AccountId",
            "RestrictionTypeId",
            "Reason",
            "EffectiveFrom",
            "EffectiveTo",
            "ArchivedBy",
            "ChangeReason");
    }

    [Fact]
    public void EvaluationResult_ExposesApprovedProperties()
    {
        AssertPublicProperties(
            typeof(AccountRestrictionEvaluationResult),
            "AccountId",
            "Operation",
            "EffectiveAt",
            "Status",
            "BlockingRestrictionIds");
    }

    [Fact]
    public void ChangeContext_ExposesApprovedProperties()
    {
        AssertPublicProperties(
            typeof(AccountRestrictionChangeContext),
            "ActorId",
            "ChangeReason",
            "EffectiveAt");
    }

    [Fact]
    public void Snapshot_ExposesApprovedProperties()
    {
        AssertPublicProperties(
            typeof(AccountRestrictionSnapshot),
            "AccountId",
            "EffectiveAt",
            "Restrictions",
            "RestrictionTypes",
            "IsComplete",
            "IsVerified");
    }

    [Theory]
    [InlineData(typeof(AccountRestrictionEvaluator))]
    [InlineData(typeof(AccountRestrictionReleaseEvaluator))]
    [InlineData(typeof(AccountClosureRestrictionClearanceEvaluator))]
    public void Evaluator_IsStaticWithSinglePublicOperation(
        Type evaluatorType)
    {
        Assert.True(evaluatorType.IsAbstract);
        Assert.True(evaluatorType.IsSealed);

        MethodInfo method =
            Assert.Single(
                GetPublicStaticMethods(evaluatorType));

        Assert.Equal("Evaluate", method.Name);
    }

    [Fact]
    public void RestrictionEvaluator_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(AccountRestrictionEvaluator),
            "Evaluate");

        Assert.Equal(
            typeof(AccountRestrictionEvaluationResult),
            method.ReturnType);

        AssertParameters(
            method,
            null,
            ("account", typeof(BankAccount)),
            ("operation", typeof(AccountRestrictionOperation)),
            ("snapshot", typeof(AccountRestrictionSnapshot)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void ReleaseEvaluator_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(AccountRestrictionReleaseEvaluator),
            "Evaluate");

        Assert.Equal(
            typeof(AccountRestrictionArchivalInstruction),
            method.ReturnType);

        AssertParameters(
            method,
            null,
            ("account", typeof(BankAccount)),
            ("accountRestrictionId", typeof(long)),
            ("snapshot", typeof(AccountRestrictionSnapshot)),
            ("changeContext",
                typeof(AccountRestrictionChangeContext)));
    }

    [Fact]
    public void TerminationClearanceEvaluator_HasApprovedSignature()
    {
        MethodInfo method = GetPublicStaticMethod(
            typeof(AccountClosureRestrictionClearanceEvaluator),
            "Evaluate");

        Assert.Equal(
            typeof(AccountClosureRestrictionClearance),
            method.ReturnType);

        AssertParameters(
            method,
            null,
            ("account", typeof(BankAccount)),
            ("operation", typeof(AccountRestrictionOperation)),
            ("snapshot", typeof(AccountRestrictionSnapshot)),
            ("effectiveAt", typeof(DateTimeOffset)));
    }

    [Fact]
    public void BankAccount_HasNoUnrestrictedDepositOverload()
    {
        MethodInfo[] methods =
            typeof(BankAccount).GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        MethodInfo deposit = Assert.Single(
            methods,
            method => method.Name == "Deposit");

        Assert.Equal(typeof(void), deposit.ReturnType);

        AssertParameters(
            deposit,
            null,
            ("amount", typeof(decimal)),
            ("timestamp", typeof(DateTimeOffset)),
            ("restrictionSnapshot",
                typeof(AccountRestrictionSnapshot)));
    }

    [Theory]
    [InlineData("Close")]
    [InlineData("Cancel")]
    public void BankAccount_TerminationRetainsApprovedContract(
        string methodName)
    {
        MethodInfo method = Assert.Single(
            typeof(BankAccount)
                .GetMethods(
                    BindingFlags.Public |
                    BindingFlags.Instance |
                    BindingFlags.DeclaredOnly),
            item => item.Name == methodName);

        Assert.Equal(
            typeof(AccountLifecycleTransition),
            method.ReturnType);

        AssertParameters(
            method,
            null,
            ("relationshipSnapshot",
                typeof(AccountLifecycleRelationshipSnapshot)),
            ("financialClearance",
                typeof(AccountClosureFinancialClearance)),
            ("restrictionClearance",
                typeof(AccountClosureRestrictionClearance)),
            ("changeContext",
                typeof(AccountLifecycleChangeContext)));
    }

    [Fact]
    public void RestrictionOperation_RetainsApprovedValues()
    {
        Assert.Equal(
            0,
            (int)AccountRestrictionOperation.Unspecified);

        Assert.Equal(
            1,
            (int)AccountRestrictionOperation.Deposit);

        Assert.Equal(
            2,
            (int)AccountRestrictionOperation.Withdrawal);

        Assert.Equal(
            3,
            (int)AccountRestrictionOperation.TransferIn);

        Assert.Equal(
            4,
            (int)AccountRestrictionOperation.TransferOut);

        Assert.Equal(
            5,
            (int)AccountRestrictionOperation.AccountClosure);

        Assert.Equal(
            6,
            (int)AccountRestrictionOperation.AccountCancellation);

        Assert.Equal(
            7,
            (int)AccountRestrictionOperation.OwnershipChange);

        Assert.Equal(
            8,
            Enum.GetValues<AccountRestrictionOperation>().Length);
    }

    [Fact]
    public void EvaluationStatus_RetainsApprovedValues()
    {
        Assert.Equal(
            0,
            (int)AccountRestrictionEvaluationStatus.NotEvaluated);

        Assert.Equal(
            1,
            (int)AccountRestrictionEvaluationStatus.Clear);

        Assert.Equal(
            2,
            (int)AccountRestrictionEvaluationStatus.Blocked);

        Assert.Equal(
            3,
            (int)AccountRestrictionEvaluationStatus.Indeterminate);

        Assert.Equal(
            4,
            Enum.GetValues<AccountRestrictionEvaluationStatus>()
                .Length);
    }

    private static MethodInfo[] GetPublicStaticMethods(
        Type domainType)
    {
        return domainType
            .GetMethods(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .ToArray();
    }

    private static MethodInfo GetPublicStaticMethod(
        Type domainType,
        string methodName)
    {
        return Assert.Single(
            GetPublicStaticMethods(domainType),
            method => method.Name == methodName);
    }

    private static void AssertPublicProperties(
        Type domainType,
        params string[] expectedProperties)
    {
        string[] actualProperties =
            domainType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance)
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            expectedProperties
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray(),
            actualProperties);
    }

    private static void AssertParameters(
        MethodBase method,
        string? optionalBooleanParameter,
        params (string Name, Type Type)[] expectedParameters)
    {
        ParameterInfo[] parameters = method.GetParameters();

        Assert.Equal(
            expectedParameters.Length,
            parameters.Length);

        for (int index = 0; index < parameters.Length; index++)
        {
            ParameterInfo parameter = parameters[index];

            Assert.Equal(
                expectedParameters[index].Name,
                parameter.Name);

            Assert.Equal(
                expectedParameters[index].Type,
                parameter.ParameterType);

            Assert.False(parameter.IsOut);
            Assert.False(parameter.ParameterType.IsByRef);

            bool isOptional =
                parameter.Name == optionalBooleanParameter;

            Assert.Equal(isOptional, parameter.IsOptional);
            Assert.Equal(isOptional, parameter.HasDefaultValue);

            if (isOptional)
            {
                Assert.True(
                    Assert.IsType<bool>(parameter.DefaultValue));
            }
        }
    }
}
