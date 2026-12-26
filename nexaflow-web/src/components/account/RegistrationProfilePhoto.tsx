import ProfilePhotoCropDialog from "./ProfilePhotoCropDialog";
import type { PhotoCrop } from "../../utils/profilePhotoCrop";

import { useEffect, useId, useRef, useState } from "react";
import { Camera, Maximize2, UserRound } from "lucide-react";

import Button from "../ui/Button";
import ProfilePhotoPreviewDialog from "./ProfilePhotoPreviewDialog";

import {
  PROFILE_PHOTO_ACCEPT,
  validateProfilePhoto,
} from "../../utils/accountProfilePhoto";

interface RegistrationProfilePhotoProps {
  photo: File | null;
  onChange: (photo: File | null) => void;
  disabled?: boolean;
}

function SelectedPhoto({
  photo,
  onError,
  disabled,
}: {
  photo: File;
  onError: () => void;
  disabled: boolean;
}) {
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [expanded, setExpanded] = useState(false);

  useEffect(() => {
    let active = true;
    const url = URL.createObjectURL(photo);

    queueMicrotask(() => {
      if (active) {
        setPreviewUrl(url);
      }
    });

    return () => {
      active = false;
      URL.revokeObjectURL(url);
    };
  }, [photo]);

  return (
    <>
      <button
        type="button"
        aria-label="Enlarge profile photo"
        title="Enlarge profile photo"
        disabled={disabled || !previewUrl}
        onClick={() => setExpanded(true)}
        className="nf-focusable group relative h-20 w-20 shrink-0 overflow-hidden rounded-full sm:h-24 sm:w-24"
      >
        {previewUrl && (
          <img
            src={previewUrl}
            alt="Selected profile photo"
            onError={onError}
            className="h-full w-full object-cover"
          />
        )}

        <span className="absolute inset-0 flex items-center justify-center bg-black/40 text-white opacity-0 transition-opacity group-hover:opacity-100 group-focus-visible:opacity-100">
          <Maximize2 size={20} aria-hidden="true" />
        </span>
      </button>

      {expanded && previewUrl && (
        <ProfilePhotoPreviewDialog
          photoUrl={previewUrl}
          onClose={() => setExpanded(false)}
        />
      )}
    </>
  );
}

export default function RegistrationProfilePhoto({
  photo,
  onChange,
  disabled = false,
}: RegistrationProfilePhotoProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const inputId = useId();
  const errorId = useId();

  const [error, setError] = useState("");

  const [original, setOriginal] = useState<{
    photo: File;
    crop: PhotoCrop;
  } | null>(null);

  const [pending, setPending] = useState<{
    photo: File;
    crop?: PhotoCrop;
  } | null>(null);

  function handleSelection(file: File | undefined) {
    if (!file || disabled) return;

    const validationError = validateProfilePhoto(file);

    if (validationError) {
      setError(validationError);
      return;
    }

    setError("");
    setPending({ photo: file });
  }

  function removePhoto() {
    setError("");
    setOriginal(null);
    setPending(null);
    onChange(null);

    if (inputRef.current) {
      inputRef.current.value = "";
    }
  }

  return (
    <div className="nf-registration-photo space-y-3">
      <div className="flex items-center gap-5">
        {photo ? (
          <SelectedPhoto
            key={JSON.stringify([
              photo.name,
              photo.size,
              photo.lastModified,
            ])}
            photo={photo}
            disabled={disabled}
            onError={() => {
              removePhoto();
              setError("The selected image could not be opened.");
            }}
          />
        ) : (
          <button
            type="button"
            disabled={disabled}
            aria-label="Choose a profile photo"
            onClick={() => inputRef.current?.click()}
            className="nf-focusable relative flex shrink-0 items-center justify-center rounded-full border border-dashed"
            style={{
              background: "var(--nf-surface)",
              borderColor: "var(--nf-border)",
              color: "var(--nf-text-muted)",
            }}
          >
            <UserRound size={38} strokeWidth={1.5} aria-hidden="true" />

            <span className="nf-registration-camera absolute bottom-1 right-1 rounded-full p-2 text-white">
              <Camera size={16} aria-hidden="true" />
            </span>
          </button>
        )}

        <div className="min-w-0 flex-1 space-y-3">
          <p className="nf-text-primary text-sm font-semibold">
            Profile photo{" "}
            <span className="nf-text-muted font-normal">
              (optional)
            </span>
          </p>

          <div className="flex flex-wrap items-center gap-2">
            <Button
              type="button"
              size="sm"
              variant="outline"
              disabled={disabled}
              onClick={() => inputRef.current?.click()}
            >
              {photo ? "Change photo" : "Upload photo"}
            </Button>

            {photo && (
              <>
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  disabled={disabled}
                  onClick={() =>
                    setPending(original ?? { photo })
                  }
                >
                  Adjust photo
                </Button>

                <Button
                  type="button"
                  size="sm"
                  variant="ghost"
                  disabled={disabled}
                  onClick={removePhoto}
                >
                  Remove
                </Button>
              </>
            )}
          </div>
        </div>
      </div>

      <label htmlFor={inputId} className="sr-only">
        Select registration profile photo
      </label>

      <input
        ref={inputRef}
        id={inputId}
        type="file"
        accept={PROFILE_PHOTO_ACCEPT}
        disabled={disabled}
        tabIndex={-1}
        aria-describedby={error ? errorId : undefined}
        className="sr-only"
        onChange={(event) => {
          handleSelection(event.target.files?.[0]);
          event.target.value = "";
        }}
      />

      {error && (
        <p
          id={errorId}
          role="alert"
          className="text-sm text-red-600 dark:text-red-400"
        >
          {error}
        </p>
      )}

      {pending && (
        <ProfilePhotoCropDialog
          photo={pending.photo}
          initialCrop={pending.crop}
          onClose={() => setPending(null)}
          onSave={(croppedPhoto, crop) => {
            setOriginal({ photo: pending.photo, crop });
            onChange(croppedPhoto);
            setPending(null);
            setError("");
          }}
        />
      )}
    </div>
  );
}
