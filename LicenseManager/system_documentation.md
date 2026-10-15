# License Manager System Documentation

# 1. Overview

## Purpose

The License Manager is an enterprise licensing platform responsible for securely issuing, activating, renewing, managing, and auditing software licenses for clients.

The system ensures that every license is uniquely bound to a specific machine through a hardware fingerprint while maintaining a complete audit trail of every operation performed throughout the license lifecycle.

The platform consists of:

* License Manager Web Application (Admin Portal)
* Client Portal
* Client Request Generator (.req Generator)
* License Generation Engine
* Email Notification Service

---

# 2. System Objectives

The system is designed to:

* Securely bind licenses to a machine.
* Prevent unauthorized license duplication.
* Support multiple products per client.
* Allow reusable contract templates.
* Generate encrypted `.lic` files.
* Maintain complete audit logs.
* Support offline and online license requests.
* Provide granular role- and permission-based authorization.

---

# 3. High-Level Architecture

```text
Client
   │
   ▼
Generate .req
   │
   ▼
Client Portal / Admin Upload
   │
   ▼
License Requests
   │
   ▼
Admin Review
   │
   ▼
Contract Creation
   │
   ▼
License Creation
   │
   ▼
Activation Key Email
   │
   ▼
Client Activation
   │
   ▼
Generate .lic
   │
   ▼
Running License
```

---

# 4. Core Modules

## Dashboard

Provides a high-level overview of the system through summary statistics.

Displays totals for:

* Clients
* Products
* Serial Numbers
* License Requests
* Licenses
* Contract Templates
* Contracts

---

## Clients

Represents companies or organizations that consume licensed products.

Responsibilities:

* Register clients.
* Edit client information.
* Soft delete clients.
* Track associated products.
* Display license status.
* Display product count.

Business Rules:

* Clients are soft deleted.
* Soft-deleted clients cannot submit requests.
* Historical records are preserved.

---

## Products

Represents software products that can be licensed.

Responsibilities:

* CRUD operations.
* Display registered clients.
* Maintain reusable contract templates.

Each product has independent licensing.

---

## Serial Numbers

Represents the unique business identifier for a licensed Client–Product–Machine combination.

Responsibilities:

* Identify a license.
* Link client, product, machine, and license.
* Track lifecycle events.

Business Rules:

One unique combination of:

```text
Client + Product + Machine
```

creates exactly:

* One Serial Number
* One License

Multiple requests reuse the existing Serial Number.

---

## License Requests

Represents every licensing operation initiated by a client or administrator.

A request can be:

* Activate
* Renew

Sources:

* API
* Uploaded

Statuses:

* Binding
* Approved
* Rejected

Requests are immutable and never deleted.

---

## Licenses

Represents issued software licenses.

Statuses:

* Binding
* Running
* Revoked

Only the status is editable.

All other data is immutable.

Every license references:

* Client
* Product
* Serial Number
* Contract
* License Request

---

## Contract Templates

Reusable templates defining the structure of a contract.

Each template belongs to one product.

Stored as JSON schema.

Example:

```json
[
  {
    "key":"ExpiryDate",
    "type":"date"
  },
  {
    "key":"MaxUsers",
    "type":"number"
  }
]
```

Templates may be duplicated and reused.

---

## Contracts

Represents populated contract values generated from a Contract Template.

Stored as JSON.

Example:

```json
{
  "ExpiryDate":"2027-01-01",
  "MaxUsers":50
}
```

Each license references exactly one contract.

---

## Events

The system tracks every operation.

Includes:

* License Request Events
* License Events
* Serial Number Events

Events provide complete auditability.

---

# 5. Security Architecture

The client and vendor share an asymmetric key pair.

Workflow:

1. Client generates `.req`.
2. `.req` contains encrypted:

* Processor ID
* Baseboard ID

3. Backend decrypts the request.
4. Backend generates the Machine Fingerprint:

```text
SHA256(
ProcessorId +
BaseboardId
)
```

5. License content is encrypted using AES-GCM with the Machine Fingerprint-derived key.

The resulting encrypted payload becomes the `.lic` file.

---

# 6. Client Registration Workflow

## Offline

1. Admin creates Client.
2. Client generates `.req`.
3. Admin uploads `.req`.
4. Backend:

* decrypts request
* generates fingerprint
* creates Serial Number
* creates License Request

5. Admin approves.
6. Contract created.
7. License created.
8. Activation Key emailed.
9. Client activates.
10. `.lic` returned.

---

## Online

1. Client submits:

* Client information
* Product
* `.req`

2. Backend processes request.
3. Request stored.
4. Admin approves.
5. Activation email sent.
6. Client activates.
7. License generated.

---

# 7. License Approval Workflow

Admin selects:

* Contract Template
* Expiry
* Contract values

System:

* validates contract
* creates Contract
* creates License
* generates Activation Key
* emails client

License status:

```text
Binding
```

---

# 8. Activation Workflow

Client submits:

* Activation Key
* `.req`

Backend:

* validates key
* validates fingerprint
* generates `.lic`

License becomes:

```text
Running
```

---

# 9. Renewal Workflow

If an existing license has expired:

Request Type:

```text
Renew
```

System:

* creates Request
* updates Contract if needed
* issues replacement License
* records events

---

# 10. Repeated Requests

If:

* same Client
* same Product
* same Machine

already has a running license:

* no new Serial Number
* no new License

Only a new License Request is created.

The existing license is reused.

---

# 11. New Product Workflow

Existing Client requests another Product.

System:

* creates new Client–Product relationship
* creates new Serial Number
* creates new License

Products are licensed independently.

---

# 12. New Machine Workflow

Client changes hardware.

System:

* receives new `.req`
* computes new fingerprint
* creates Rebind/Reissue request
* upon approval issues a replacement license

---

# 13. Validation Rules

Reject requests when:

* Client is deactivated.
* Activation Key is invalid.
* Fingerprint mismatches.
* Business validation fails.

Requests are never deleted.

Rejected requests remain available for auditing.

---

# 14. Permissions

Permission-based authorization protects every module.

Modules include:

* Dashboard
* Clients
* Products
* Serial Numbers
* License Requests
* Licenses
* Contracts
* Contract Templates
* Users
* Roles
* Permissions
* Settings

Only Administrators initially receive all permissions.

The User role starts with no permissions.

---

# 15. Soft Delete Policy

Only Clients support deletion.

Deletion is implemented as:

* IsDeleted
* DeletedAtUtc
* DeletedByUserId

All other entities are immutable.

No physical deletes are permitted.

---

# 16. Audit Logging

Every significant operation creates an event.

Examples:

* Request Created
* Request Approved
* Request Rejected
* Serial Created
* License Created
* Activation Key Generated
* License Activated
* License Revoked
* Contract Updated

Every event records:

* Timestamp
* Actor
* Previous Status
* New Status
* Notes

---

# 17. Frontend

Major pages include:

* Dashboard
* Clients
* Products
* Serial Numbers
* License Requests
* Licenses
* Contract Templates
* Users
* Roles
* Permissions
* Settings

Common UI features:

* Pagination
* Search
* Filtering
* Expandable master-detail tables
* Statistics cards
* Lifecycle event panels
* Right-side drawers
* Permission-aware navigation
* Responsive layouts

---

# 18. Key Business Rules

* A Client may own multiple Products.
* Each Product has independent licensing.
* A Serial Number uniquely identifies a Client–Product–Machine combination.
* One Serial Number corresponds to one License.
* Multiple Requests may reference the same License.
* Licenses are immutable except for Status.
* Contracts are editable.
* Requests are never deleted.
* Licenses are never deleted.
* Events are never deleted.
* Only Clients are soft deleted.
* Deactivated Clients cannot request or renew licenses.

---

# 19. End-to-End Happy Path

```text
Client Generates .req
        │
        ▼
Client/API or Admin Upload
        │
        ▼
License Request Created
        │
        ▼
Machine Fingerprint Generated
        │
        ▼
Serial Number Created (or Reused)
        │
        ▼
Admin Reviews Request
        │
        ▼
Select Contract Template
        │
        ▼
Fill Contract
        │
        ▼
Contract Saved
        │
        ▼
License Created
        │
        ▼
Activation Key Generated
        │
        ▼
Activation Email Sent
        │
        ▼
Client Sends Activation Request
        │
        ▼
Activation Key Validated
        │
        ▼
Machine Fingerprint Validated
        │
        ▼
Encrypted .lic Generated
        │
        ▼
License Status = Running
        │
        ▼
Lifecycle Events Recorded
```
