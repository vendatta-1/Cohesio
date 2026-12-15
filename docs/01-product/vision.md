# Cohesio Product Vision

## 1. Vision

Cohesio is a multi-tenant SaaS learning platform that enables organizations to create, manage, and operate independent educational environments.

The platform provides the infrastructure for academies to manage people, learning catalogs, curricula, course offerings, and educational operations while allowing the platform provider to manage tenants, subscriptions, provisioning, and platform-wide operations.

## 2. Problem Statement

Organizations that deliver education often need to combine several capabilities:

- Manage their own educational identity and organization.
- Organize academies and branches.
- Manage learners, instructors, and other participants.
- Create and maintain courses and learning paths.
- Control which learning opportunities are available in each branch.
- Manage access according to organizational responsibilities.
- Operate independently without sharing another organization's private data.

Cohesio aims to provide these capabilities through one platform with clearly separated organizational and identity boundaries.

## 3. Product Vision

Cohesio aims to become a flexible learning platform where:

- Each tenant manages its educational organization.
- Each academy operates an independent educational environment.
- Each academy has its own identity and data boundary.
- Branches can operate within the academy's organizational structure.
- Learning catalogs and offerings can be managed consistently.
- Platform administration remains separate from customer administration.
- Subscription and provisioning operations are managed centrally.

## 4. Target Customers

- Educational academies.
- Training centers.
- Corporate learning organizations.
- Organizations operating multiple educational branches.
- Education providers that need independent branded environments.

## 5. Product Principles

1. **Tenant isolation:** Customer data must remain isolated.
2. **Academy independence:** Each academy owns its educational environment.
3. **Explicit identity boundaries:** Platform, Tenant, and Academy identities are separate contexts.
4. **Least privilege:** Access must be limited to the required organizational scope.
5. **Operational simplicity:** Prefer understandable solutions over unnecessary infrastructure.
6. **Extensibility:** Modules must evolve without breaking established boundaries.
7. **Consistency:** Shared platform rules must be applied consistently.
8. **Data ownership:** Each module and organizational context must have clear ownership of its data.

## 6. Product Structure

The organizational hierarchy is:

Tenant → Academy → Branch

A tenant may own multiple academies. An academy may contain multiple branches.

Each academy has an independent database and identity context.

The central Control Plane manages platform-level metadata, tenancy, subscriptions, provisioning, and platform operations.

## 7. Product Success

Product success is measured by the platform's ability to:

- Provision and operate isolated academies.
- Support multiple tenants and academies.
- Enforce identity and authorization boundaries.
- Manage educational catalogs and offerings.
- Maintain reliable subscription and lifecycle operations.
- Evolve without compromising tenant isolation or module ownership.

## 8. Long-Term Direction

The platform should support additional educational capabilities and integrations while preserving its foundational boundaries.

Potential future capabilities must be evaluated against the approved requirements and architecture before implementation.
