import { describe, expect, it } from "vitest";
import { type UiMock, XrmMockGenerator } from "xrm-mock";
import {
  APPROVED_BY_COLUMN,
  NOTIFICATION_ID,
  NOTIFICATION_TEXT,
  STATUS_APPROVED,
  STATUS_COLUMN,
  onLoad,
  onStatusChange,
} from "./fieldRequest";

const STATUS_PENDING = 100000000;

// Builds a fresh fake Field Request form (like FakeXrmEasy's in-memory Dataverse, but for the form).
// Returns the execution context the form would pass to your handler.
function buildForm(status: number | null) {
  XrmMockGenerator.initialise(); // new global Xrm, empty form
  XrmMockGenerator.Attribute.createOptionSet(STATUS_COLUMN, status ?? undefined, [
    { text: "Pending", value: STATUS_PENDING },
    { text: "Approved", value: STATUS_APPROVED },
  ]);
  XrmMockGenerator.Attribute.createLookup(APPROVED_BY_COLUMN);
  return XrmMockGenerator.getEventContext();
}

// Reading results back off the fake form.
const form = () => XrmMockGenerator.getFormContext();
const approvedByControl = () => form().getControl<Xrm.Controls.LookupControl>(APPROVED_BY_COLUMN)!;
const approvedByAttribute = () => form().getAttribute(APPROVED_BY_COLUMN)!;
// The real Xrm.Ui type has no list of notifications; the mock's UiMock keeps one so tests can look.
// At runtime form().ui *is* a UiMock, but it's typed as Xrm.Ui, so TypeScript needs the cast via unknown.
const notifications = () => (form().ui as unknown as UiMock).formNotifications ?? [];

// Mock gotcha: xrm-mock's setFormNotification ignores a second call with the same id (returns false);
// real Dynamics replaces the message. Doesn't matter here because the text never changes.

describe("test harness", () => {
  it("builds a form with status and Approved by", () => {
    buildForm(STATUS_APPROVED);
    expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(STATUS_APPROVED);
    expect(approvedByControl().getVisible()).toBe(true);
    expect(approvedByAttribute().getRequiredLevel()).toBe("none");
    expect(notifications()).toEqual([]);
  });
});

// TODO (you): replace each it.todo with a real test. Pattern:
//   const ctx = buildForm(STATUS_APPROVED);
//   onLoad(ctx);
//   expect(...)
// Then mutation-check each one: break the handler on purpose and confirm that test fails.
describe("onLoad", () => {
    it("Approved: shows Approved by, makes it required, shows the notification", () => {
        const ctx = buildForm(STATUS_APPROVED);
        onLoad(ctx);
        expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(STATUS_APPROVED);
        expect(approvedByControl().getVisible()).toBe(true);
        expect(approvedByAttribute().getRequiredLevel()).toBe("required");
        expect(notifications().length).toBe(1);
        expect(notifications()[0].uniqueId).toBe(NOTIFICATION_ID);
        expect(notifications()[0].message).toBe(NOTIFICATION_TEXT);
        expect(notifications()[0].level).toBe("INFO");
    });

    it("Pending: hides Approved by, not required, no notification", () => {
        const ctx = buildForm(STATUS_PENDING);
        onLoad(ctx);
        expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(STATUS_PENDING);
        expect(approvedByControl().getVisible()).toBe(false);
        expect(approvedByAttribute().getRequiredLevel()).toBe("none");
        expect(notifications()).toEqual([]);
    });

    it("Status empty (new record): hides Approved by, no notification", () => {
        const ctx = buildForm(null);
        onLoad(ctx);
        expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(null);
        expect(approvedByControl().getVisible()).toBe(false);
        expect(approvedByAttribute().getRequiredLevel()).toBe("none");
        expect(notifications()).toEqual([]);
    });
});

describe("onStatusChange", () => {
    it("Pending -> Approved: shows, requires, notifies", () => {
        const ctx = buildForm(STATUS_PENDING);
        onLoad(ctx);
        form().getAttribute(STATUS_COLUMN)!.setValue(STATUS_APPROVED);
        onStatusChange(ctx);
        expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(STATUS_APPROVED);
        expect(approvedByControl().getVisible()).toBe(true);
        expect(approvedByAttribute().getRequiredLevel()).toBe("required");
        expect(notifications().length).toBe(1);
        expect(notifications()[0].uniqueId).toBe(NOTIFICATION_ID);
        expect(notifications()[0].message).toBe(NOTIFICATION_TEXT);
        expect(notifications()[0].level).toBe("INFO");
    });

    it("Approved -> Pending: hides, not required, clears the notification", () => {
        const ctx = buildForm(STATUS_APPROVED);
        onLoad(ctx);
        form().getAttribute(STATUS_COLUMN)!.setValue(STATUS_PENDING);
        onStatusChange(ctx);
        expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(STATUS_PENDING);
        expect(approvedByControl().getVisible()).toBe(false);
        expect(approvedByAttribute().getRequiredLevel()).toBe("none");
        expect(notifications()).toEqual([]);
    });

    it("Approved twice in a row: still exactly one notification", () => {
        const ctx = buildForm(STATUS_APPROVED);
        onLoad(ctx);
        form().getAttribute(STATUS_COLUMN)!.setValue(STATUS_APPROVED);
        onStatusChange(ctx);
        expect(form().getAttribute(STATUS_COLUMN)!.getValue()).toBe(STATUS_APPROVED);
        expect(approvedByControl().getVisible()).toBe(true);
        expect(approvedByAttribute().getRequiredLevel()).toBe("required");
        expect(notifications().length).toBe(1);
        expect(notifications()[0].uniqueId).toBe(NOTIFICATION_ID);
        expect(notifications()[0].message).toBe(NOTIFICATION_TEXT);
        expect(notifications()[0].level).toBe("INFO");
    });
});

// Keep the imports "used" until you write the tests (delete this line then).
void [onLoad, onStatusChange, NOTIFICATION_ID];
