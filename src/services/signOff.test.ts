import { describe, expect, it } from "vitest";
import { confirmationBody, SIGN_OFF_ATTESTATIONS } from "./signOff";

describe("signOff", () => {
  it("builds PIN confirmation when policy requires PIN", () => {
    expect(confirmationBody(3, "123456", true)).toEqual({
      revision: 3,
      pin: "123456",
      confirmationMethod: "PIN",
      deviceId: null,
    });
  });

  it("builds explicit session confirmation when policy allows it", () => {
    expect(confirmationBody(2, null, false)).toEqual({
      revision: 2,
      pin: null,
      confirmationMethod: "EXPLICIT_SESSION_CONFIRMATION",
      deviceId: null,
    });
  });

  it("provides attestations for required sign-off roles", () => {
    expect(SIGN_OFF_ATTESTATIONS.EQUIPMENT_OWNER).toMatch(/prepared/i);
    expect(SIGN_OFF_ATTESTATIONS.CRAFT_RECEIVER).toMatch(/reviewed and accepted/i);
    expect(SIGN_OFF_ATTESTATIONS.PERMIT_AUTHORIZER).toMatch(/authorize and issue/i);
  });
});
