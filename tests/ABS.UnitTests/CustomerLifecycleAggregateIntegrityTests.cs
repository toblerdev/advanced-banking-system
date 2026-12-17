using System.Reflection;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public class CustomerLifecycleAggregateIntegrityTests
{
    [Fact]
    public void Customer_HasOnlyApprovedPublicLifecycleOperations()
    {
        MethodInfo[] methods =
            typeof(Customer).GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        string[] expected =
        [
            nameof(Customer.Activate),
            nameof(Customer.Deactivate),
            nameof(Customer.MarkDeceased),
            nameof(Customer.Reactivate)
        ];

        string[] actual = methods
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(nameof(Customer.Activate),
        typeof(CustomerLifecycleReviewEvidence),
        "reviewEvidence")]
    [InlineData(nameof(Customer.Deactivate),
        typeof(IReadOnlyCollection<CustomerLifecycleRelationship>),
        "relationships")]
    [InlineData(nameof(Customer.Reactivate),
        typeof(CustomerLifecycleReviewEvidence),
        "reviewEvidence")]
    [InlineData(nameof(Customer.MarkDeceased),
        typeof(CustomerDeathConfirmation),
        "deathConfirmation")]
    public void Customer_LifecycleOperationHasApprovedSignature(
        string methodName,
        Type evidenceType,
        string evidenceParameterName)
    {
        MethodInfo[] methods =
            typeof(Customer).GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        MethodInfo method =
            Assert.Single(
                methods,
                candidate => candidate.Name == methodName);

        Assert.Equal(
            typeof(CustomerLifecycleTransition),
            method.ReturnType);

        Assert.False(method.IsGenericMethod);
        Assert.False(method.IsStatic);

        VerifyParameters(
            method.GetParameters(),
            [
                (evidenceParameterName, evidenceType),
                ("changeContext",
                    typeof(CustomerLifecycleChangeContext))
            ]);
    }

    [Fact]
    public void Customer_HasOnlyApprovedCurrentStateProperties()
    {
        VerifyProperties(
            typeof(Customer),
            [
                ("CustomerId", typeof(long)),
                ("CustomerNumber", typeof(string)),
                ("CustomerTypeId", typeof(long)),
                ("CustomerStatusId", typeof(long)),
                ("StatusEffectiveFrom", typeof(DateTimeOffset)),
                ("CreatedAt", typeof(DateTimeOffset)),
                ("UpdatedAt", typeof(DateTimeOffset)),
                ("IndividualCustomer", typeof(IndividualCustomer))
            ],
            requireReadOnly: false);
    }

    [Fact]
    public void Customer_HasNoPublicStaticFieldsOrProperties()
    {
        Assert.Empty(
            typeof(Customer).GetFields(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly));

        Assert.Empty(
            typeof(Customer).GetProperties(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly));
    }

    [Fact]
    public void IndividualCustomer_HasNoPublicInstanceOperations()
    {
        MethodInfo[] methods =
            typeof(IndividualCustomer).GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        Assert.DoesNotContain(
            methods,
            method => !method.IsSpecialName);
    }

    [Theory]
    [InlineData(typeof(CustomerLifecycleReviewEvidence))]
    [InlineData(typeof(CustomerLifecycleRelationship))]
    [InlineData(typeof(CustomerDeathConfirmation))]
    [InlineData(typeof(CustomerLifecycleChangeContext))]
    [InlineData(typeof(CustomerLifecycleTransition))]
    public void LifecycleValueObject_IsSealed(
        Type valueObjectType)
    {
        Assert.True(valueObjectType.IsSealed);
    }

    [Theory]
    [InlineData(typeof(CustomerLifecycleReviewEvidence))]
    [InlineData(typeof(CustomerLifecycleRelationship))]
    [InlineData(typeof(CustomerDeathConfirmation))]
    [InlineData(typeof(CustomerLifecycleChangeContext))]
    [InlineData(typeof(CustomerLifecycleTransition))]
    public void LifecycleValueObject_HasApprovedReadOnlyProperties(
        Type valueObjectType)
    {
        (string Name, Type Type)[] expected;

        if (valueObjectType ==
            typeof(CustomerLifecycleReviewEvidence))
        {
            expected =
            [
                ("CustomerId", typeof(long)),
                ("ReviewPurpose",
                    typeof(CustomerLifecycleReviewPurpose)),
                ("ReviewedAt", typeof(DateTimeOffset))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerLifecycleRelationship))
        {
            expected =
            [
                ("Relationship", typeof(CustomerAccount)),
                ("Account", typeof(BankAccount)),
                ("Role", typeof(RelationshipRole))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerDeathConfirmation))
        {
            expected =
            [
                ("CustomerId", typeof(long)),
                ("ConfirmedAt", typeof(DateTimeOffset))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerLifecycleChangeContext))
        {
            expected =
            [
                ("ActorId", typeof(long)),
                ("ChangeReason", typeof(string)),
                ("EffectiveAt", typeof(DateTimeOffset))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerLifecycleTransition))
        {
            expected =
            [
                ("CustomerId", typeof(long)),
                ("PreviousCustomerStatusId", typeof(long)),
                ("NewCustomerStatusId", typeof(long)),
                ("PreviousStatusEffectiveFrom",
                    typeof(DateTimeOffset)),
                ("EffectiveAt", typeof(DateTimeOffset)),
                ("ActorId", typeof(long)),
                ("ChangeReason", typeof(string)),
                ("RequiresManualReview", typeof(bool))
            ];
        }
        else
        {
            throw new ArgumentOutOfRangeException(
                nameof(valueObjectType));
        }

        VerifyProperties(
            valueObjectType,
            expected,
            requireReadOnly: true);
    }

    [Theory]
    [InlineData(typeof(CustomerLifecycleReviewEvidence))]
    [InlineData(typeof(CustomerLifecycleRelationship))]
    [InlineData(typeof(CustomerDeathConfirmation))]
    [InlineData(typeof(CustomerLifecycleChangeContext))]
    [InlineData(typeof(CustomerLifecycleTransition))]
    public void LifecycleValueObject_HasNoAdditionalPublicMembers(
        Type valueObjectType)
    {
        Assert.Empty(
            valueObjectType.GetFields(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly));

        Assert.Empty(
            valueObjectType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly));

        MethodInfo[] methods =
            valueObjectType.GetMethods(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

        Assert.DoesNotContain(
            methods,
            method => !method.IsSpecialName);
    }

    [Theory]
    [InlineData(typeof(CustomerLifecycleReviewEvidence))]
    [InlineData(typeof(CustomerLifecycleRelationship))]
    [InlineData(typeof(CustomerDeathConfirmation))]
    [InlineData(typeof(CustomerLifecycleChangeContext))]
    public void LifecycleEvidence_HasOnlyApprovedPublicConstructor(
        Type valueObjectType)
    {
        ConstructorInfo constructor =
            Assert.Single(
                valueObjectType.GetConstructors(
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.Instance |
                    BindingFlags.DeclaredOnly));

        Assert.True(constructor.IsPublic);

        (string Name, Type Type)[] expected;

        if (valueObjectType ==
            typeof(CustomerLifecycleReviewEvidence))
        {
            expected =
            [
                ("customerId", typeof(long)),
                ("reviewPurpose",
                    typeof(CustomerLifecycleReviewPurpose)),
                ("reviewedAt", typeof(DateTimeOffset))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerLifecycleRelationship))
        {
            expected =
            [
                ("relationship", typeof(CustomerAccount)),
                ("account", typeof(BankAccount)),
                ("role", typeof(RelationshipRole))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerDeathConfirmation))
        {
            expected =
            [
                ("customerId", typeof(long)),
                ("confirmedAt", typeof(DateTimeOffset))
            ];
        }
        else if (valueObjectType ==
            typeof(CustomerLifecycleChangeContext))
        {
            expected =
            [
                ("actorId", typeof(long)),
                ("changeReason", typeof(string)),
                ("effectiveAt", typeof(DateTimeOffset))
            ];
        }
        else
        {
            throw new ArgumentOutOfRangeException(
                nameof(valueObjectType));
        }

        VerifyParameters(
            constructor.GetParameters(),
            expected);
    }

    [Fact]
    public void CustomerLifecycleTransition_HasOnlyInternalConstructor()
    {
        ConstructorInfo constructor =
            Assert.Single(
                typeof(CustomerLifecycleTransition).GetConstructors(
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.Instance |
                    BindingFlags.DeclaredOnly));

        Assert.True(constructor.IsAssembly);
        Assert.False(constructor.IsPublic);

        VerifyParameters(
            constructor.GetParameters(),
            [
                ("customerId", typeof(long)),
                ("previousCustomerStatusId", typeof(long)),
                ("newCustomerStatusId", typeof(long)),
                ("previousStatusEffectiveFrom",
                    typeof(DateTimeOffset)),
                ("changeContext",
                    typeof(CustomerLifecycleChangeContext))
            ]);
    }

    [Fact]
    public void CustomerLifecycleReviewPurpose_HasOnlyApprovedValues()
    {
        CustomerLifecycleReviewPurpose[] expected =
        [
            CustomerLifecycleReviewPurpose.Unspecified,
            CustomerLifecycleReviewPurpose.OnboardingCompleted,
            CustomerLifecycleReviewPurpose.ReactivationApproved
        ];

        Assert.Equal(
            expected,
            Enum.GetValues<CustomerLifecycleReviewPurpose>());

        Assert.Equal(
            0,
            (int)CustomerLifecycleReviewPurpose.Unspecified);

        Assert.Equal(
            1,
            (int)CustomerLifecycleReviewPurpose.OnboardingCompleted);

        Assert.Equal(
            2,
            (int)CustomerLifecycleReviewPurpose.ReactivationApproved);
    }

    [Fact]
    public void CustomerLifecycleValidator_RemainsInternal()
    {
        Type? validator = typeof(Customer).Assembly.GetType(
            "ABS.Domain.Validation.CustomerLifecycleValidator");

        Assert.NotNull(validator);
        Assert.True(validator.IsNotPublic);
        Assert.True(validator.IsAbstract);
        Assert.True(validator.IsSealed);

        MethodInfo[] methods = validator.GetMethods(
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.Static |
            BindingFlags.DeclaredOnly);

        Assert.DoesNotContain(
            methods,
            method => method.IsPublic);

        string[] expected =
        [
            "ValidateActivation",
            "ValidateDeactivation",
            "ValidateDeceasedDesignation",
            "ValidateReactivation"
        ];

        string[] actual = methods
            .Where(method => method.IsAssembly)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(nameof(Customer.Activate))]
    [InlineData(nameof(Customer.Deactivate))]
    [InlineData(nameof(Customer.Reactivate))]
    [InlineData(nameof(Customer.MarkDeceased))]
    public void SuccessfulLifecycleOperation_PreservesPersonalInformation(
        string operation)
    {
        Customer customer =
            CreateCustomerForOperation(operation);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        IndividualCustomer individual =
            customer.IndividualCustomer;

        var personalInformation =
            CapturePersonalInformation(individual);

        CustomerLifecycleTransition transition =
            ExecuteOperation(
                customer,
                operation,
                CustomerLifecycleTestData.CreateContext());

        Assert.Equal(
            before.CustomerId,
            customer.CustomerId);

        Assert.Equal(
            before.CustomerNumber,
            customer.CustomerNumber);

        Assert.Equal(
            before.CustomerTypeId,
            customer.CustomerTypeId);

        Assert.Equal(
            before.CreatedAt,
            customer.CreatedAt);

        Assert.Same(
            individual,
            customer.IndividualCustomer);

        Assert.Equal(
            personalInformation,
            CapturePersonalInformation(
                customer.IndividualCustomer));

        Assert.Equal(
            transition.NewCustomerStatusId,
            customer.CustomerStatusId);

        Assert.Equal(
            transition.EffectiveAt,
            customer.StatusEffectiveFrom);

        Assert.Equal(
            transition.EffectiveAt,
            customer.UpdatedAt);
    }

    [Theory]
    [InlineData(nameof(Customer.Activate))]
    [InlineData(nameof(Customer.Deactivate))]
    [InlineData(nameof(Customer.Reactivate))]
    [InlineData(nameof(Customer.MarkDeceased))]
    public void RejectedLifecycleOperation_PreservesEntireAggregate(
        string operation)
    {
        Customer customer =
            CreateCustomerForOperation(operation);

        var before =
            CustomerLifecycleTestData.CaptureState(customer);

        var personalInformation =
            CapturePersonalInformation(
                customer.IndividualCustomer);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => ExecuteOperation(
                customer,
                operation,
                CustomerLifecycleTestData.CreateContext(
                    effectiveAt: customer.StatusEffectiveFrom)));

        Assert.Equal(
            before,
            CustomerLifecycleTestData.CaptureState(customer));

        Assert.Equal(
            personalInformation,
            CapturePersonalInformation(
                customer.IndividualCustomer));
    }

    private static void VerifyProperties(
        Type entityType,
        (string Name, Type Type)[] expectedProperties,
        bool requireReadOnly)
    {
        PropertyInfo[] properties =
            entityType.GetProperties(
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly);

        string[] expectedNames = expectedProperties
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        string[] actualNames = properties
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedNames, actualNames);

        foreach (var expected in expectedProperties)
        {
            PropertyInfo property =
                Assert.Single(
                    properties,
                    candidate =>
                        candidate.Name == expected.Name);

            Assert.Equal(
                expected.Type,
                property.PropertyType);

            Assert.NotNull(
                property.GetGetMethod(nonPublic: false));

            if (requireReadOnly)
            {
                Assert.Null(
                    property.GetSetMethod(nonPublic: true));
            }
            else
            {
                MethodInfo? setter =
                    property.GetSetMethod(nonPublic: true);

                Assert.NotNull(setter);
                Assert.True(setter.IsPrivate);
            }
        }
    }

    private static void VerifyParameters(
        ParameterInfo[] parameters,
        (string Name, Type Type)[] expectedParameters)
    {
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

            Assert.False(parameter.IsOptional);
            Assert.False(parameter.HasDefaultValue);
            Assert.False(parameter.IsOut);
            Assert.False(parameter.ParameterType.IsByRef);
        }
    }

    private static (
        long CustomerId,
        string FirstName,
        string? MiddleName,
        string LastName,
        DateOnly DateOfBirth)
        CapturePersonalInformation(
            IndividualCustomer customer)
    {
        return (
            customer.CustomerId,
            customer.FirstName,
            customer.MiddleName,
            customer.LastName,
            customer.DateOfBirth);
    }

    private static Customer CreateCustomerForOperation(
        string operation)
    {
        long customerStatusId = operation switch
        {
            nameof(Customer.Activate) =>
                CustomerStatusConstants.PendingId,

            nameof(Customer.Deactivate) =>
                CustomerStatusConstants.ActiveId,

            nameof(Customer.Reactivate) =>
                CustomerStatusConstants.InactiveId,

            nameof(Customer.MarkDeceased) =>
                CustomerStatusConstants.ActiveId,

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };

        DateTimeOffset timestamp =
            CustomerLifecycleTestData.Timestamp;

        return Customer.ReconstituteIndividual(
            customerId: CustomerLifecycleTestData.CustomerId,
            customerNumber: "CUST-4201",
            customerTypeId: CustomerTypeConstants.IndividualId,
            customerStatusId: customerStatusId,
            firstName: "Synthetic",
            middleName: "Example",
            lastName: "Customer",
            dateOfBirth: new DateOnly(1985, 1, 1),
            currentDate: new DateOnly(2026, 12, 1),
            statusEffectiveFrom: timestamp,
            createdAt: timestamp,
            updatedAt: timestamp);
    }

    private static CustomerLifecycleTransition ExecuteOperation(
        Customer customer,
        string operation,
        CustomerLifecycleChangeContext context)
    {
        return operation switch
        {
            nameof(Customer.Activate) =>
                customer.Activate(
                    CustomerLifecycleTestData.CreateReviewEvidence(),
                    context),

            nameof(Customer.Deactivate) =>
                customer.Deactivate(
                    Array.Empty<CustomerLifecycleRelationship>(),
                    context),

            nameof(Customer.Reactivate) =>
                customer.Reactivate(
                    CustomerLifecycleTestData.CreateReviewEvidence(
                        purpose: CustomerLifecycleReviewPurpose
                            .ReactivationApproved),
                    context),

            nameof(Customer.MarkDeceased) =>
                customer.MarkDeceased(
                    CustomerLifecycleTestData.CreateDeathConfirmation(),
                    context),

            _ => throw new ArgumentOutOfRangeException(
                nameof(operation))
        };
    }
}
