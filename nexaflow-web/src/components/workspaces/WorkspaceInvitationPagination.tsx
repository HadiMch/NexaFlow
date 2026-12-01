import Button from "../ui/Button";

interface Props {
  page: number;
  canGoNext: boolean;
  canGoPrevious: boolean;
  disabled: boolean;
  onNext: () => void;
  onPrevious: () => void;
}

export default function WorkspaceInvitationPagination({
  page,
  canGoNext,
  canGoPrevious,
  disabled,
  onNext,
  onPrevious,
}: Props) {
  return (
    <nav
      aria-label="Invitation pagination"
      className="flex flex-wrap items-center justify-between gap-3"
    >
      <Button
        variant="outline"
        size="sm"
        disabled={disabled || !canGoPrevious}
        onClick={onPrevious}
      >
        Previous page
      </Button>

      <span
        aria-live="polite"
        className="nf-text-secondary text-sm"
      >
        Page {page}
      </span>

      <Button
        variant="outline"
        size="sm"
        disabled={disabled || !canGoNext}
        onClick={onNext}
      >
        Next page
      </Button>
    </nav>
  );
}
