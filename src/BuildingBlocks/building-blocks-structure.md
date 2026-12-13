src/
└── BuildingBlocks/
│
├── Cohesio.BuildingBlocks.Domain/
│   ├── Entities/
│   │   ├── Entity.cs
│   │   ├── BaseEntity.cs
│   │   └── AggregateRoot.cs
│   │
│   ├── ValueObjects/
│   ├── Identifiers/
│   │   └── IStronglyTypedId.cs
│   ├── DomainEvents/
│   ├── Exceptions/
│   ├── Specifications/
│   ├── Policies/
│   ├── Enums/
│   ├── Constants/
│   │
│   └── Cohesio.BuildingBlocks.Domain.csproj
│
├── Cohesio.BuildingBlocks.Application/
│   ├── Abstractions/
│   │   ├── Messaging/
│   │   ├── Persistence/
│   │   ├── Identity/
│   │   ├── Security/
│   │   ├── Time/
│   │   ├── Caching/
│   │   └── Transactions/
│   │
│   ├── Behaviors/
│   │   ├── Validation/
│   │   ├── Authorization/
│   │   ├── Logging/
│   │   ├── Performance/
│   │   ├── Idempotency/
│   │   └── Transactions/
│   │
│   ├── Results/
│   │   ├── Result.cs
│   │   ├── ResultOfT.cs
│   │   ├── Error.cs
│   │   ├── ErrorType.cs
│   │   ├── ValidationError.cs
│   │   └── PagedResult.cs
│   │
│   ├── Messaging/
│   │   ├── Commands/
│   │   ├── Queries/
│   │   ├── Handlers/
│   │   └── DomainEvents/
│   │
│   ├── Contracts/
│   │   ├── IntegrationEvents/
│   │   └── Messaging/
│   │
│   ├── Exceptions/
│   ├── DependencyInjection.cs
│   ├── AssemblyReference.cs
│   └── Cohesio.BuildingBlocks.Application.csproj
│
├── Cohesio.BuildingBlocks.Infrastructure/
│   ├── Persistence/
│   │   ├── Interceptors/
│   │   ├── Transactions/
│   │   ├── Auditing/
│   │   └── Concurrency/
│   │
│   ├── Messaging/
│   │   ├── Outbox/
│   │   ├── Inbox/
│   │   ├── Dispatching/
│   │   └── Serialization/
│   │
│   ├── Security/
│   ├── Identity/
│   ├── Time/
│   ├── Caching/
│   ├── BackgroundServices/
│   ├── Exceptions/
│   ├── DependencyInjection.cs
│   ├── AssemblyReference.cs
│   └── Cohesio.BuildingBlocks.Infrastructure.csproj
│
└── Cohesio.BuildingBlocks.Presentation/
├── Responses/
│   ├── ApiResponse.cs
│   └── ApiError.cs
│
├── Results/
│   └── ResultHttpMapper.cs
│
├── Exceptions/
│   └── GlobalExceptionHandler.cs
│
├── Filters/
├── OpenApi/
├── Extensions/
├── DependencyInjection.cs
├── AssemblyReference.cs
└── Cohesio.BuildingBlocks.Presentation.csproj