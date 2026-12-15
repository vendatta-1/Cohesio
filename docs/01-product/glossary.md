# Cohesio Product Glossary

| Term | Definition |
|---|---|
| Cohesio | The multi-tenant SaaS learning platform. |
| SaaS | Software as a Service. A provider operates software for customers. |
| LMS | Learning Management System. Software for managing learning activities and educational content. |
| Tenant | A customer organization using Cohesio. |
| Academy | An independently managed educational environment owned by a Tenant. |
| Branch | An organizational subdivision of an Academy. |
| Control Plane | The central platform responsible for platform management, tenancy metadata, subscriptions, and provisioning. |
| Academy Database | The independent database owned by an Academy. |
| Platform IAM | Identity and access management for Cohesio platform operators. |
| Tenant IAM | Identity and access management within the tenant administration context. |
| Academy IAM | Identity and access management within an academy context. |
| Identity Context | The boundary within which an identity is authenticated and authorized. |
| Account | An authentication identity within a specific identity context. |
| Person | A human profile represented in the People domain. A Person is not automatically an account. |
| Membership | The association that grants an account participation within an organizational context. |
| Role | A named collection of permissions used for authorization. |
| Permission | A defined capability that can be granted to an authorized identity. |
| Scope | The organizational boundary within which an authorization assignment applies. |
| Course | A learning unit managed within the catalog. |
| Learning Path | An organized sequence or collection of learning units. |
| Curriculum | A structured educational program composed of learning elements. |
| Course Offering | The availability of a catalog course within an educational context. |
| Aggregate | A domain boundary responsible for protecting business invariants. |
| Domain Event | A record of something meaningful that happened inside a domain model. |
| Integration Event | A message representing a committed event communicated across a module or system boundary. |
| Outbox | A persistence mechanism for reliably recording outgoing messages with business changes. |
| Inbox | A persistence mechanism for tracking received messages and preventing duplicate processing. |
| Idempotency | The ability to process repeated logical requests without repeating the operation. |
| ADR | Architecture Decision Record. |
| SRS | Software Requirements Specification. |
| CQRS | Command Query Responsibility Segregation. |
| DDD | Domain-Driven Design. |
| EF Core | Entity Framework Core. |
| UoW | Unit of Work. |
| DTO | Data Transfer Object. |
| MFA | Multi-Factor Authentication. |
| CI/CD | Continuous Integration and Continuous Delivery/Deployment. |

## Identity Terminology Rules

1. Platform, Tenant, and Academy identities are separate contexts.
2. An account must not be assumed to exist in every identity context.
3. A Person profile is not itself an authentication credential.
4. Membership represents participation in an organizational context.
5. Role assignment and permission evaluation must respect the relevant organizational scope.
6. Authentication does not automatically imply authorization.

## Organizational Terminology Rules

1. A Tenant owns one or more Academies.
2. An Academy may contain multiple Branches.
3. A Branch belongs to one Academy.
4. An Academy is an independent educational and data boundary.
5. A Branch does not own an independent Academy identity context.
