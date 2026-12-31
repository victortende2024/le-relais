const statusClass: Record<string, string> = {
  Draft:              "badge badge-neutral",
  Placed:             "badge badge-warning",
  Confirmed:          "badge badge-info",
  PartiallyFulfilled: "badge badge-info",
  Fulfilled:          "badge badge-success",
  Cancelled:          "badge badge-danger",
};

export default function OrderStatusBadge({ status }: { status: string }) {
  return <span className={statusClass[status] ?? "badge badge-neutral"}>{status}</span>;
}