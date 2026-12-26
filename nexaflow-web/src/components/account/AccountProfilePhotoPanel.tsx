import ProfilePhotoCropDialog from "./ProfilePhotoCropDialog";
import type { PhotoCrop } from "../../utils/profilePhotoCrop";
import ProfilePhotoPreviewDialog from "./ProfilePhotoPreviewDialog";
import { getAccountInitials } from "../../utils/accountInitials";
import { useEffect, useRef, useState } from "react";
import type { ChangeEvent, ReactNode } from "react";
import { Camera, Upload, Trash2, X, Crop } from "lucide-react";

import Button from "../ui/Button";
import AccountProfileAvatar from "./AccountProfileAvatar";
import type { AccountProfile } from "../../types/account";

import {
  PROFILE_PHOTO_ACCEPT,
  validateProfilePhoto,
} from "../../utils/accountProfilePhoto";

interface AccountProfilePhotoPanelProps {
  profile: AccountProfile;
  saving: boolean;
  onDirtyChange?: (dirty: boolean) => void;
  children?: ReactNode;
  onSave: (file: File | null) => Promise<boolean>;
}

export default function AccountProfilePhotoPanel({
  profile,
  saving,
  onSave,
  onDirtyChange,
  children,
}: AccountProfilePhotoPanelProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);

  const [original, setOriginal] = useState<{
    photo: File;
    crop: PhotoCrop;
  } | null>(null);

  const [pending, setPending] = useState<{
    photo: File;
    crop?: PhotoCrop;
  } | null>(null);
  const [previewUrl, setPreviewUrl] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [confirmRemoval, setConfirmRemoval] = useState(false);
  const [enlargedPhotoUrl, setEnlargedPhotoUrl] = useState<string | null>(null);

  const hasChanges = Boolean(file || pending);

  useEffect(() => {
    onDirtyChange?.(hasChanges);
  }, [hasChanges, onDirtyChange]);

  useEffect(() => {
    return () => onDirtyChange?.(false);
  }, [onDirtyChange]);

  const initials = getAccountInitials(
    undefined,
    undefined,
    profile.displayName,
    profile.email,
  );

  useEffect(() => {
    return () => {
      if (previewUrl) {
        URL.revokeObjectURL(previewUrl);
      }
    };
  }, [previewUrl]);

  function clearSelection() {
    setFile(null);
    setOriginal(null);
    setPending(null);
    setEnlargedPhotoUrl(null);
    setPreviewUrl(null);
    setError("");

    if (inputRef.current) {
      inputRef.current.value = "";
    }
  }

  function handleSelection(event: ChangeEvent<HTMLInputElement>) {
    const selectedFile = event.target.files?.[0];

    if (!selectedFile || saving) return;

    setConfirmRemoval(false);

    const validationError = validateProfilePhoto(selectedFile);

    if (validationError) {
      clearSelection();
      setError(validationError);
      return;
    }

    setError("");
    setPending({ photo: selectedFile });

    event.target.value = "";
  }

  async function handleSave() {
    if (!file || saving) return;

    if (await onSave(file)) {
      clearSelection();
    }
  }

  async function handleRemove() {
    if (saving) return;

    if (await onSave(null)) {
      clearSelection();
      setConfirmRemoval(false);
    }
  }

  return (
    <section className="nf-surface space-y-6 p-5 sm:p-6">
      <div className="nf-account-cover">
        <p className="nf-account-cover-label">
          NexaFlow / Personal account
        </p>
        <p className="nf-account-cover-title">
          Your profile
        </p>
        <p className="nf-account-cover-description">
          Your identity across NexaFlow.
        </p>
      </div>

      <div className="nf-account-identity">
        <button
          type="button"
          aria-label="Enlarge profile photo"
          disabled={saving || (!previewUrl && !profile.hasProfilePhoto)}
          className="nf-account-avatar nf-focusable shrink-0 rounded-full disabled:cursor-default"
          onClick={(event) => {
            const image = event.currentTarget.querySelector("img");

            if (image?.complete && image.naturalWidth > 0) {
              setEnlargedPhotoUrl(image.src);
            }
          }}
        >
        <AccountProfileAvatar
          key={`${profile.id}:${profile.profilePhotoUpdatedAt ?? "none"}`}
          hasPhoto={profile.hasProfilePhoto === true}
          initials={initials}
          previewUrl={previewUrl}
          onPreviewError={() => {
            clearSelection();
            setError("The selected image could not be opened. Choose another image.");
          }}
        />
        </button>

        <div className="nf-account-identity-details min-w-0 flex-1 space-y-3">
          <h2 className="nf-account-display-name nf-text-primary">
            {profile.displayName?.trim() ||
              [profile.firstName, profile.lastName]
                .filter(Boolean)
                .join(" ") ||
              "Your account"}
          </h2>
          <p className="nf-text-primary font-semibold">
            {file
              ? "Preview your new photo"
              : profile.hasProfilePhoto
                ? "Your current photo"
                : "Add a profile photo"}
          </p>

          <p className="nf-text-muted text-sm">
            JPEG, PNG or WebP. Maximum 5 MB.
            Crop, zoom and position your photo before saving.
          </p>

          <input
            ref={inputRef}
            type="file"
            accept={PROFILE_PHOTO_ACCEPT}
            aria-label="Select profile photo"
            disabled={saving}
            onChange={handleSelection}
            className="sr-only"
            tabIndex={-1}
          />

          <div className="flex flex-wrap justify-center gap-2 sm:justify-start">
            <Button
              variant="outline"
              size="sm"
              icon={<Camera size={16} />}
              disabled={saving}
              onClick={() => inputRef.current?.click()}
            >
              {file || profile.hasProfilePhoto
                ? "Change photo"
                : "Choose photo"}
            </Button>

            {file && (
              <>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  icon={<Crop size={16} />}
                  disabled={saving || !original}
                  onClick={() => {
                    if (original) setPending(original);
                  }}
                >
                  Adjust photo
                </Button>
                <Button
                  size="sm"
                  icon={<Upload size={16} />}
                  loading={saving}
                  onClick={() => void handleSave()}
                >
                  Save photo
                </Button>

                <Button
                  variant="ghost"
                  size="sm"
                  icon={<X size={16} />}
                  disabled={saving}
                  onClick={clearSelection}
                >
                  Cancel
                </Button>
              </>
            )}

            {profile.hasProfilePhoto && !file && !confirmRemoval && (
              <Button
                variant="ghost"
                size="sm"
                icon={<Trash2 size={16} />}
                disabled={saving}
                onClick={() => setConfirmRemoval(true)}
              >
                Remove photo
              </Button>
            )}
          </div>
        </div>
      </div>

      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">
          {error}
        </p>
      )}

      {confirmRemoval && (
        <div className="space-y-3 rounded-xl border border-red-500/20 bg-red-500/5 p-4">
          <p className="nf-text-primary text-sm font-semibold">
            Remove your profile photo?
          </p>

          <p className="nf-text-muted text-sm">
            Your photo will be removed and replaced with your initials.
          </p>

          <div className="flex flex-wrap justify-center gap-2 sm:justify-start">
            <Button
              variant="danger"
              size="sm"
              loading={saving}
              onClick={() => void handleRemove()}
            >
              Confirm removal
            </Button>

            <Button
              variant="outline"
              size="sm"
              disabled={saving}
              onClick={() => setConfirmRemoval(false)}
            >
              Cancel
            </Button>
          </div>
        </div>
      )}
      {pending && (
        <ProfilePhotoCropDialog
          photo={pending.photo}
          initialCrop={pending.crop}
          onClose={() => setPending(null)}
          onSave={(croppedPhoto, crop) => {
            const validationError = validateProfilePhoto(croppedPhoto);

            if (validationError) {
              setError(validationError);
              setPending(null);
              return;
            }

            const url = URL.createObjectURL(croppedPhoto);

            setOriginal({ photo: pending.photo, crop });
            setFile(croppedPhoto);
            setPreviewUrl(url);
            setPending(null);
            setError("");
          }}
        />
      )}

      {enlargedPhotoUrl && (
        <ProfilePhotoPreviewDialog
          photoUrl={enlargedPhotoUrl}
          onClose={() => setEnlargedPhotoUrl(null)}
        />
      )}

      {children}
    </section>
  );
}
