# Phase 6 — Contract & Compensation Agreement Management

## Intent
Introduce contractual records incrementally without making payroll wait for a complete document-signing platform. Confirm with user which legal contract types and jurisdictions are in scope.

## Scope
- Tenant-level employee/person identity; dated contracts and one-to-many compensation agreements attached to relevant employee/position/center assignment after examining existing schema.
- Contract metadata: number, parties, applicable jurisdiction, type, signature/effective/expiry dates, status, amendments, linked files and audit events.
- Compensation agreements capture payment method, rate/quota/override references, effective time range, center allocation or scope, and approval provenance.
- Extensions, amendments, replacements, expiration alerts and historical read-only versions; never retroactively overwrite calculation source for closed periods.
- Documents have tenant/center/employee-sensitive authorization, secure access, retention and deletion rules; do not assume all center managers can read all contracts.
- Treat attachments as records, not confirmation of legally valid signature. Integrate e-signature and labor-law-specific requirements only after separate approval.
- Where phase 4 requires a lightweight effective-dated compensation agreement first, extend that artifact rather than duplicating it here.

## Validate Before Implementation
Local labor-law and privacy obligations, signatory rights, file storage/encryption, permissible changes and historical retention. Flag unverified legal questions for review rather than inventing rules.

## Tests
Amendment mid-month, overlapping-agreement validation, permission to download, cross-tenant isolation, center manager scope, expirations, historical payroll immutability.

## Phase-Specific Review Gates
**Plan gate:** Specify MVP vs later features, data/privacy/legal assumptions and attachment strategy. **STOP for user approval.**
**Implementation gate:** Demonstrate lifecycle, permissions and audit; **STOP for user acceptance.**
