/** Confirmed Shift Supervisor roster for unified Permit creation (offline-capable). */
export type ShiftSupervisorGroup = "SHIFT SUPERVISORS" | "STEP-UPS";

export interface ShiftSupervisorEntry {
  code: string;
  displayName: string;
  group: ShiftSupervisorGroup;
  /** Directory UserId when the person already exists; otherwise null. */
  userId: string | null;
  permitUserCode: string | null;
}

export const SHIFT_SUPERVISOR_ROSTER: ShiftSupervisorEntry[] = [
  { code: "MIKE", displayName: "Mike Distefano", group: "SHIFT SUPERVISORS", userId: "b0000003-0000-4000-8000-000000000003", permitUserCode: "PCU-0003" },
  { code: "BRIAN", displayName: "Brian Schroeder", group: "SHIFT SUPERVISORS", userId: null, permitUserCode: null },
  { code: "JOHN", displayName: "John Fugere", group: "SHIFT SUPERVISORS", userId: "b0000005-0000-4000-8000-000000000005", permitUserCode: "PCU-0005" },
  { code: "TOMMY", displayName: "Tommy Pantoja", group: "SHIFT SUPERVISORS", userId: "b0000004-0000-4000-8000-000000000004", permitUserCode: "PCU-0004" },
  { code: "ANGIE", displayName: "Angie Balderaz", group: "STEP-UPS", userId: "b0000008-0000-4000-8000-000000000008", permitUserCode: "PCU-0008" },
  { code: "MYRAL", displayName: "Myral Niemtschk", group: "STEP-UPS", userId: "b0000007-0000-4000-8000-000000000007", permitUserCode: "PCU-0007" },
  { code: "CODY", displayName: "Cody Stanfill", group: "STEP-UPS", userId: "b0000006-0000-4000-8000-000000000006", permitUserCode: "PCU-0006" },
  { code: "MANUEL", displayName: "Manuel Morales", group: "STEP-UPS", userId: null, permitUserCode: null },
];

export const SHIFT_SUPERVISORS_MISSING_DIRECTORY = SHIFT_SUPERVISOR_ROSTER
  .filter((item) => !item.userId)
  .map((item) => item.displayName);

export function shiftSupervisorByCode(code: string | undefined | null): ShiftSupervisorEntry | undefined {
  if (!code) return undefined;
  return SHIFT_SUPERVISOR_ROSTER.find((item) => item.code === code);
}

export function shiftSupervisorPickerOptions(): { id: string; label: string; group: string }[] {
  return SHIFT_SUPERVISOR_ROSTER.map((item) => ({
    id: item.code,
    label: item.displayName,
    group: item.group,
  }));
}
