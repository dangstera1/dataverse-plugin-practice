// Field Request form script (the "shop assistant": it helps the user, it never enforces).
//
// How it gets wired up in the form editor (for your notes, not needed for the tests):
//   - Form OnLoad              -> onLoad
//   - new_status column OnChange -> onStatusChange
//   - Tick "Pass execution context as first parameter" on both.
//
// The rule:
//   Status = Approved  -> show "Approved by", make it required, show the form notification.
//   Anything else      -> hide "Approved by", make it not required, clear the notification.

export const STATUS_COLUMN = "new_status";
export const APPROVED_BY_COLUMN = "new_approvedby"; // lookup to systemuser
export const STATUS_APPROVED = 100000001; // same value the plugin checks

export const NOTIFICATION_ID = "fieldrequest-approved";
export const NOTIFICATION_TEXT = "Approved requests create a follow-up task.";

export function onLoad(executionContext: Xrm.Events.EventContext): void {
    // TODO 1: get the form context from the execution context.
    //         (Not Xrm.Page: it's deprecated and the tests won't set it up.)
    var formContext = executionContext.getFormContext();

    // TODO 2: apply the approval rules.
    applyApprovalRules(formContext);
}

export function onStatusChange(executionContext: Xrm.Events.EventContext): void {
    // TODO 3: same as onLoad. Think about why sharing one function is right here.
    applyApprovalRules(executionContext.getFormContext());
}

function applyApprovalRules(formContext: Xrm.FormContext): void {
    // TODO 4: read new_status.
    //   Hint: getAttribute takes a type parameter, e.g. getAttribute<Xrm.Attributes.OptionSetAttribute>(...),
    //   and returns null if the column isn't on the form. Decide what to do then.
    //   Hint: a column's visibility lives on its *control*; its required level lives on its *attribute*.
    var status = formContext.getAttribute<Xrm.Attributes.OptionSetAttribute>(STATUS_COLUMN)?.getValue();
    if (status && status == STATUS_APPROVED) {
        // TODO 5: Approved -> show the control, set required level "required",
        //         setFormNotification(NOTIFICATION_TEXT, "INFO", NOTIFICATION_ID
        formContext.getControl<Xrm.Controls.LookupControl>(APPROVED_BY_COLUMN)?.setVisible(true);
        formContext.getAttribute<Xrm.Attributes.LookupAttribute>(APPROVED_BY_COLUMN)?.setRequiredLevel("required");
        formContext.ui.setFormNotification(NOTIFICATION_TEXT, "INFO", NOTIFICATION_ID);
    } else {
        // TODO 6: otherwise -> hide the control, required level "none", clearFormNotification(NOTIFICATION_ID).
        //   Decide: should you also clear a value already in "Approved by"? Write down why either way.
        // Answer: I decided not to clear the value in "Approved by" when the status is not approved. The reasoning is that if a user changes the status back to approved, they might expect the previously selected approver to still be there. Clearing it could lead to confusion or loss of data that the user intended to keep. However, this decision should be documented and communicated to users to avoid misunderstandings.
        formContext.getControl<Xrm.Controls.LookupControl>(APPROVED_BY_COLUMN)?.setVisible(false);
        formContext.getAttribute<Xrm.Attributes.LookupAttribute>(APPROVED_BY_COLUMN)?.setRequiredLevel("none");
        formContext.ui.clearFormNotification(NOTIFICATION_ID);
    }
}
