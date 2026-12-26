import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import SecurityOverview from "../SecurityOverview";
import { initialSecurityOverview } from "../../../types/securityOverview";

describe("SecurityOverview", () => {
  it("does not fabricate security information", () => {
    render(
      <SecurityOverview overview={initialSecurityOverview} />,
    );

    expect(screen.getAllByText("Unavailable")).toHaveLength(4);
  });

  it("displays actual account security information", () => {
    render(
      <SecurityOverview
        overview={{
          mfaEnabled: true,
          passkeyCount: 3,
          connectedAccountCount: 2,
          sessionCount: 4,
        }}
      />,
    );

    expect(screen.getByText("Enabled")).toBeInTheDocument();
    expect(screen.getByText("3")).toBeInTheDocument();
    expect(screen.getByText("2")).toBeInTheDocument();
    expect(screen.getByText("4")).toBeInTheDocument();
  });

  it("distinguishes zero credentials from unavailable data", () => {
    render(
      <SecurityOverview
        overview={{
          mfaEnabled: false,
          passkeyCount: 0,
          connectedAccountCount: 0,
          sessionCount: 1,
        }}
      />,
    );

    expect(screen.getByText("Not enabled")).toBeInTheDocument();
    expect(screen.getAllByText("0")).toHaveLength(2);
    expect(screen.queryByText("Unavailable")).not.toBeInTheDocument();
  });
});
