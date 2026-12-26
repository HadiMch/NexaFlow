import {
  cleanup,
  render,
  screen,
  within,
} from "@testing-library/react";

import { afterEach, describe, expect, it, vi } from "vitest";

import CustomerDesktopTable from "../CustomerDesktopTable";
import CustomerMobileList from "../CustomerMobileList";
import type { Customer } from "../../../types/customer";

vi.mock("../CustomerRowActions", () => ({
  default: () => <button type="button">Activities</button>,
}));

const customers: Customer[] = [
  {
    id: 1,
    name: "First Customer",
    email: "first@example.com",
    phone: "70123456",
    createdAt: "2026-11-01T10:00:00Z",
    activityCount: 7,
  },
  {
    id: 2,
    name: "Second Customer",
    email: "second@example.com",
    phone: "70987654",
    createdAt: "2026-11-01T10:00:00Z",
    activityCount: 0,
  },
];

const props = {
  customers,
  deletingId: null,
  onEdit: vi.fn(),
  onDelete: vi.fn(),
  onViewActivities: vi.fn(),
};

afterEach(cleanup);

describe("Customer activity count presentation", () => {
  it("places the activity count between Phone and Actions", () => {
    render(<CustomerDesktopTable {...props} />);

    const headers = screen.getAllByRole("columnheader");

    expect(headers.map((header) => header.textContent?.trim()))
      .toEqual([
        "Customer",
        "Email",
        "Phone",
        "Activities",
        "Actions",
      ]);
  });

  it("displays each customer's own activity count", () => {
    render(<CustomerDesktopTable {...props} />);

    const rows = screen.getAllByRole("row");

    expect(within(rows[1]!).getAllByRole("cell")[3])
      .toHaveTextContent("7");

    expect(within(rows[2]!).getAllByRole("cell")[3])
      .toHaveTextContent("0");
  });

  it("displays updated activity counts", () => {
    const view = render(<CustomerDesktopTable {...props} />);

    view.rerender(
      <CustomerDesktopTable
        {...props}
        customers={[
          { ...customers[0]!, activityCount: 8 },
          customers[1]!,
        ]}
      />,
    );

    const rows = screen.getAllByRole("row");

    expect(within(rows[1]!).getAllByRole("cell")[3])
      .toHaveTextContent("8");
  });

  it("displays counts in mobile customer cards", () => {
    render(<CustomerMobileList {...props} />);

    expect(screen.getByText("7 activities")).toBeInTheDocument();
    expect(screen.getByText("0 activities")).toBeInTheDocument();
  });

  it("uses singular wording for one activity", () => {
    render(
      <CustomerMobileList
        {...props}
        customers={[
          { ...customers[0]!, activityCount: 1 },
        ]}
      />,
    );

    expect(screen.getByText("1 activity")).toBeInTheDocument();
  });
});
