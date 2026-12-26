import { describe, expect, it } from "vitest";
import { render, screen } from "@testing-library/react";

import PasswordRequirements from "../PasswordRequirements";

describe("PasswordRequirements", () => {
  it("displays every requirement with its current status", () => {
    render(
      <PasswordRequirements
        meetsLengthRequirement={false}
        meetsUniqueCharacterRequirement={true}
        passwordsMatch={false}
      />,
    );

    expect(screen.getByRole("group", {
      name: "Password requirements",
    })).toBeInTheDocument();

    expect(screen.getByRole("listitem", {
      name: /characters: not met/i,
    })).toBeInTheDocument();

    expect(screen.getByRole("listitem", {
      name: /distinct characters: met/i,
    })).toBeInTheDocument();

    expect(screen.getByRole("listitem", {
      name: "Passwords match: not met",
    })).toBeInTheDocument();
  });

  it("shows the current-password difference requirement when provided", () => {
    render(
      <PasswordRequirements
        meetsLengthRequirement={true}
        meetsUniqueCharacterRequirement={true}
        passwordIsDifferent={false}
        passwordsMatch={true}
      />,
    );

    expect(screen.getByRole("listitem", {
      name: "Different from your current password: not met",
    })).toBeInTheDocument();
  });

  it("omits the current-password requirement when not applicable", () => {
    render(
      <PasswordRequirements
        meetsLengthRequirement={true}
        meetsUniqueCharacterRequirement={true}
        passwordsMatch={true}
      />,
    );

    expect(screen.queryByRole("listitem", {
      name: /Different from your current password/i,
    })).not.toBeInTheDocument();
  });

  it("shows all requirements as satisfied when validation succeeds", () => {
    render(
      <PasswordRequirements
        meetsLengthRequirement={true}
        meetsUniqueCharacterRequirement={true}
        passwordsMatch={true}
      />,
    );

    const requirements = screen.getAllByRole("listitem");

    expect(requirements.length).toBe(3);

    requirements.forEach((requirement) => {
      expect(requirement.getAttribute("aria-label"))
        .toMatch(/: met$/);
    });
  });
});