import { useEffect, useState } from "react";
import { accountProfilePhotoService } from "../../services/accountProfilePhotoService";

interface AccountProfileAvatarProps {
  hasPhoto: boolean;
  size?: "large" | "small";
  initials: string;
  previewUrl?: string | null;
  onPreviewError?: () => void;
}

export default function AccountProfileAvatar({
  hasPhoto,
  size = "large",
  initials,
  previewUrl,
  onPreviewError,
}: AccountProfileAvatarProps) {
  const [photoUrl, setPhotoUrl] = useState<string | null>(null);

  useEffect(() => {
    if (!hasPhoto) return;

    const controller = new AbortController();
    let objectUrl: string | null = null;

    async function loadPhoto() {
      try {
        const blob = await accountProfilePhotoService.get(
          controller.signal,
        );

        if (controller.signal.aborted) return;

        objectUrl = URL.createObjectURL(blob);
        setPhotoUrl(objectUrl);
      } catch {
        if (!controller.signal.aborted) {
          setPhotoUrl(null);
        }
      }
    }

    void loadPhoto();

    return () => {
      controller.abort();

      if (objectUrl) {
        URL.revokeObjectURL(objectUrl);
      }
    };
  }, [hasPhoto]);

  const imageUrl = previewUrl || (hasPhoto ? photoUrl : null);

  return (
    <div className={`relative flex shrink-0 items-center justify-center overflow-hidden rounded-full bg-indigo-500/10 font-semibold text-indigo-600 dark:text-indigo-300 ${
        size === "small"
          ? "h-10 w-10 text-sm ring-2 ring-indigo-500/10"
          : "h-24 w-24 text-3xl ring-4 ring-indigo-500/10 sm:h-28 sm:w-28"
      }`}>
      {imageUrl ? (
        <img
          src={imageUrl}
          alt={previewUrl ? "New profile photo preview" : "Your profile photo"}
          className="h-full w-full object-cover"
          onError={() => {
            if (previewUrl) {
              onPreviewError?.();
            } else {
              setPhotoUrl(null);
            }
          }}
        />
      ) : (
        <span aria-label="Profile initials">{initials}</span>
      )}
    </div>
  );
}
