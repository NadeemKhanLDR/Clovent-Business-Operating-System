# TASK-73 credit-limit and Delete Item authorization

## Credit-limit approval

| Stage | Before | After |
|---|---|---|
| POS single tender | The form checked the displayed balance, challenged for credentials, and sent an approval flag. It wrote an activity entry before payment persistence. | The attempt journal allocates or restores the attempt key. The handler checks authoritative credit exposure and returns a typed rejection when a challenge is possible. The POS requests approval for that attempt and resubmits it with the manager ID and signed token. A committed retry returns the saved payment before starting a new challenge. |
| POS split tender | One manager check supplied a flag for credit legs. | Each predicted over-limit credit leg is approved for its exact tender and expected exposure before any leg is sent. The handler rechecks exposure under the current customer, order and shift locks. Split legs retain their existing individual commit boundaries. If a later leg is rejected, refresh confirms which prior legs were recorded. |
| MediatR and handler | A credit balance over the limit was permitted if `ExceedCreditLimitApproved` was true. | The legacy field is ignored. The shared identity guard requires authenticated actor and the approving manager's `pos.exceedcreditlimit` policy. The target covers the authenticated session correlation, order, customer, payment method, amount, shift, attempt key, outstanding balance and limit. These values determine the exact excess. The token service checks signature, expiry, feature, identities and single use. |
| Persistence | Payment, ledger and balance were persisted. Single-tender approval activity existed outside the payment transaction. | Successful over-limit payment, ledger, customer balance, any allocation and a verified approval activity entry use the same unit of work. The activity records actor and approver IDs, payment and exposure. A rejected approval causes no writes for that attempt. A committed duplicate key returns its original payment without another audit or ledger entry. The journal stores no approval credentials or token. |

The manager credentials flow is the existing `ManagerAuthorizationForm` → `ManagerAuthorizationService` → Identity feature policy and approval token service. The handler validates independently. Tokens are short-lived and process-local. An uncommitted retry after restart requires a new challenge. Development reporting data now models an in-limit sale followed by a lower credit limit.

## Open-order Delete Item

| Path | Before | After |
|---|---|---|
| POS Delete Item button and Delete key for an offline, unsaved cart | Removes the draft line from the in-memory cart. | Removes only the selected draft line locally. No financial command, manager challenge, or stock movement occurs. |
| POS Delete Item button and Delete key for a persisted line | `RemoveOrderLineCommand` detached the line and voided it with no independent action authorization or trusted audit. | The POS uses direct `pos.void` permission or the existing credential challenge. The command has branch scope and reuses the Void Item guard, kitchen cancellation, and audit path. Its delegated token binds the removal action, order and line. A token issued for Void Item cannot approve Delete Item. |
| Existing Void Item | `VoidOrderLineCommand` enforced the shared guard, excluded the line from totals and cancelled eligible tickets. | The same application rule applies. The POS can request delegated approval if the operator lacks direct permission. Voided lines remain attached. A removed line cannot be restored through Unvoid Item. |
| Financial and inventory effects | Deleting could reduce the order below the amount already paid. Removal made no stock posting. | The existing totals calculator checks the remaining lines, discount, tax, service charges and payments before detachment. A removal that would leave the order overpaid is rejected. Direct or freshly authorized re-delivery returns the already removed line without another event or audit. Stock is issued on completion for retained lines only. |

Table split and merge move lines to another order and are separate order operations. Delete Item has no new stock or reservation mutation.

## Release disposition

Internal RC / HOLD remains in effect. Commercial signing, clean-machine deployment and recovery, live WinForms, accessibility, peripherals and historical CoreCLR investigation retain the TASK-72 pilot acceptance gates.
