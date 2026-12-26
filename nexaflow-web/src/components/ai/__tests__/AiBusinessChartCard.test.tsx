import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import AiBusinessChartCard from "../AiBusinessChartCard";

describe("Verified business chart", () => {
  it("displays actual supplied values", () => {
    render(
      <AiBusinessChartCard
        chart={{
          key: "inventory",
          title: "Inventory availability",
          unit: "count",
          points: [
            { label: "Low stock", value: 4 },
            { label: "Available", value: 16 },
          ],
        }}
      />,
    );

    expect(
      screen.getByRole("button", { name: "Low stock: 4" }),
    ).toBeTruthy();

    expect(
      screen.getByRole("button", { name: "Available: 16" }),
    ).toBeTruthy();
  });

  it("provides accessible interactive details", async () => {
    const user = userEvent.setup();

    render(
      <AiBusinessChartCard
        chart={{
          key: "tasks",
          title: "Task distribution",
          unit: "count",
          points: [{ label: "Completed", value: 8 }],
        }}
      />,
    );

    const button = screen.getByRole("button", {
      name: "Completed: 8",
    });

    await user.click(button);

    expect(button.getAttribute("aria-pressed")).toBe("true");
    expect(screen.getByRole("status").textContent)
      .toContain("Completed: 8");

    await user.click(button);

    expect(button.getAttribute("aria-pressed")).toBe("false");
  });

  it("handles empty workspace values", () => {
    render(
      <AiBusinessChartCard
        chart={{
          key: "empty",
          title: "Inventory availability",
          unit: "count",
          points: [{ label: "Products", value: 0 }],
        }}
      />,
    );

    expect(
      screen.getByText("No recorded values in this snapshot."),
    ).toBeTruthy();
  });
});
