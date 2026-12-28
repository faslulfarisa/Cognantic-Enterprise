# P01 — Business Questions

Project: Cognantic
Phase: P01 — Secure clinic foundation
Discovery checkpoint: ed99daf4ecae34e3363cc130725388dcd5260d3c

## CQ-P01-001 — Clinic and staff provisioning authority

| Field | Record |
|---|---|
| Discovered in phase/work item | P01 / P01-01 |
| Origination requirement | CG-004, CG-005 |
| Evidence/source and status | Administration scope implemented; approved provisioning authority unresolved |
| Exact business question | Who is authorized to provision the initial organization administrators, branch administrators and scoped staff accounts? |
| Accountable business owner | Product Owner / Clinic Operations — unassigned |
| Existing authorized fallback | NONE |
| Affected output / rule / test | P01-01, P01-02, P01-03, P01-04, P01-05, P01-06, P01-08 |
| Classification | MANDATORY_GATE |
| Development disposition | Authorized provisioning and positive runtime tests blocked |
| Customer decision | UNANSWERED |
| Owner, date, evidence | UNRESOLVED |
| Follow-up/retest / release impact | Validate approved synthetic provisioning and scoped administration before acceptance |

## CQ-P01-002 — Legacy identity verification

| Field | Record |
|---|---|
| Discovered in phase/work item | P01 / P01-07 |
| Origination requirement | CG-005; identity replacement and cutover contract |
| Evidence/source and status | Legacy identity reconciliation implemented; verified enrollment authority unresolved |
| Exact business question | What approved verification process and accountable authority should confirm a legacy patient's or clinician's identity before enrollment? |
| Accountable business owner | Product Owner / Identity Governance — unassigned |
| Existing authorized fallback | NONE |
| Affected output / rule / test | P01-06, P01-07; RM-01 |
| Classification | MANDATORY_GATE |
| Development disposition | Verified legacy activation remains blocked |
| Customer decision | UNANSWERED |
| Owner, date, evidence | UNRESOLVED |
| Follow-up/retest / release impact | Run verified enrollment and legacy credential replacement tests |

## CQ-P01-003 — Approved recovery delivery

| Field | Record |
|---|---|
| Discovered in phase/work item | P01 / P01-07 |
| Origination requirement | CG-005 |
| Evidence/source and status | Recovery delivery disabled; forgot-password returned HTTP 503 |
| Exact business question | Which recovery delivery channel and accountable sender are approved for controlled identity enrollment and password recovery? |
| Accountable business owner | Product Owner / Identity Governance — unassigned |
| Existing authorized fallback | NONE |
| Affected output / rule / test | P01-02, P01-06, P01-07; RM-01 |
| Classification | MANDATORY_GATE |
| Development disposition | External delivery remains disabled |
| Customer decision | UNANSWERED |
| Owner, date, evidence | UNRESOLVED |
| Follow-up/retest / release impact | Validate approved recovery delivery, expiry, replay rejection and successful reset |

## CQ-P01-004 — Approved public service catalogue fields

| Field | Record |
|---|---|
| Discovered in phase/work item | P01 / P01-01 |
| Origination requirement | CG-004; public catalogue allowlisting |
| Evidence/source and status | Clinic service administration implemented; approved public field list not established in current evidence |
| Exact business question | Which clinic service fields are approved for public catalogue publication? |
| Accountable business owner | Product Owner / Clinic Operations — unassigned |
| Existing authorized fallback | NONE |
| Affected output / rule / test | P01-01; public catalogue validation |
| Classification | MANDATORY_GATE |
| Development disposition | Public catalogue qualification remains pending |
| Customer decision | UNANSWERED |
| Owner, date, evidence | UNRESOLVED |
| Follow-up/retest / release impact | Verify catalogue publication and approved field allowlisting |

## Phase completion note

New IDs: CQ-P01-001, CQ-P01-002, CQ-P01-003, CQ-P01-004.

Count safe-to-defer: 0.
Affected-path deferred: 0.
Mandatory gates: 4.

No business approval has been assumed.


## Technical qualification update — 2026-12-29

This update supersedes earlier blocked technical testing statuses
for synthetic qualification only. Formal customer decisions remain
unanswered.

| ID | Latest technical status | Approval |
|---|---|---|
| CQ-P01-001 | Synthetic clinic and scoped staff provisioning demonstrated, including grant revocation. | Pending |
| CQ-P01-002 | Synthetic legacy patient activation and enrollment demonstrated. Real identity verification authority remains unresolved. | Pending |
| CQ-P01-003 | Controlled synthetic clipboard recovery tested. External recovery delivery remains disabled. | Pending |
| CQ-P01-004 | Public catalogue tested with id, name, organizationName and branchName only. Formal owner approval reference remains pending. | Pending |

Mandatory gates: 4 outstanding.

No formal business approval or live rollout authorization is claimed.
Final source SHA and evidence links remain subject to closeout review.
