import { useEffect, useRef } from "react";

interface ProfilePhotoPreviewDialogProps {
  photoUrl: string;
  onClose: () => void;
}

export default function ProfilePhotoPreviewDialog({
  photoUrl,
  onClose,
}: ProfilePhotoPreviewDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = dialogRef.current;

    if (!dialog) return;

    const previousFocus = document.activeElement;

    dialog.showModal();

    return () => {
      if (dialog.open) {
        dialog.close();
      }

      if (
        previousFocus instanceof HTMLElement &&
        previousFocus.isConnected
      ) {
        previousFocus.focus();
      }
    };
  }, []);

  return (
    <dialog
      ref={dialogRef}
      aria-label="Profile photo"
      className="nf-photo-lightbox"
      onCancel={(event) => {
        event.preventDefault();
        onClose();
      }}
      onClick={(event) => {
        if (event.target === event.currentTarget) {
          onClose();
        }
      }}
    >
      <button
        type="button"
        aria-label="Close profile photo"
        className="nf-photo-lightbox-image nf-focusable"
        onClick={onClose}
      >
        <img
          src={photoUrl}
          alt="Profile photo"
          draggable={false}
        />
      </button>
    </dialog>
  );
}
