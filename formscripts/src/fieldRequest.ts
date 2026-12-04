// Field Request form script. It guides the user; it never enforces. Enforcement is the plugin's job,
// because API calls, imports and flows never load the form.
//
// Form event wiring (bundled as web resource new_/fieldrequest.js, global "FieldRequest"):
//   - Form OnLoad                -> FieldRequest.onLoad
//   - new_status column OnChange -> FieldRequest.onStatusChange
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
    // getFormContext(), not the deprecated Xrm.Page.
    var formContext = executionContext.getFormContext();
    applyApprovalRules(formContext);
}

export function onStatusChange(executionContext: Xrm.Events.EventContext): void {
    // Same rules as on load: the result depends only on the current status, not on how we got here.
    applyApprovalRules(executionContext.getFormContext());
}

function applyApprovalRules(formContext: Xrm.FormContext): void {
    // Empty status (new record) or a missing column counts as "not approved": hide rather than require.
    // Visibility lives on the control; required level lives on the attribute.
    var status = formContext.getAttribute<Xrm.Attributes.OptionSetAttribute>(STATUS_COLUMN)?.getValue();
    if (status && status == STATUS_APPROVED) {
        formContext.getControl<Xrm.Controls.LookupControl>(APPROVED_BY_COLUMN)?.setVisible(true);
        formContext.getAttribute<Xrm.Attributes.LookupAttribute>(APPROVED_BY_COLUMN)?.setRequiredLevel("required");
        formContext.ui.setFormNotification(NOTIFICATION_TEXT, "INFO", NOTIFICATION_ID);
    } else {
        // Keep any existing "Approved by" value so switching back to Approved doesn't lose it.
        // Trade-off: a non-approved record can keep a stale approver; if that matters, enforce it in a plugin.
        formContext.getControl<Xrm.Controls.LookupControl>(APPROVED_BY_COLUMN)?.setVisible(false);
        formContext.getAttribute<Xrm.Attributes.LookupAttribute>(APPROVED_BY_COLUMN)?.setRequiredLevel("none");
        formContext.ui.clearFormNotification(NOTIFICATION_ID);
    }
}
