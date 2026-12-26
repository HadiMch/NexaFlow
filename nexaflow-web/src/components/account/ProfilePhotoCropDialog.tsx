import {
  useEffect,
  useRef,
  useState,
} from "react";

import type { PointerEvent } from "react";

import {
  X,
  Minus,
  Plus,
  RotateCcw,
  Check,
} from "lucide-react";

import Button from "../ui/Button";

import {
  DEFAULT_PHOTO_CROP,
  getCropGeometry,
} from "../../utils/profilePhotoCrop";

import type {
  PhotoCrop,
} from "../../utils/profilePhotoCrop";

interface Props {
  photo: File;
  initialCrop?: PhotoCrop;
  onSave: (photo: File, crop: PhotoCrop) => void;
  onClose: () => void;
}

export default function ProfilePhotoCropDialog({
  photo,
  initialCrop = DEFAULT_PHOTO_CROP,
  onSave,
  onClose,
}: Props) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const imageRef = useRef<HTMLImageElement>(null);
  const mountedRef = useRef(false);
  const savingRef = useRef(false);

  const dragRef = useRef<{
    id: number;
    startX: number;
    startY: number;
    crop: PhotoCrop;
    size: number;
  } | null>(null);

  const [source, setSource] = useState<{
    url: string;
    width: number;
    height: number;
  } | null>(null);

  const [crop, setCrop] = useState<PhotoCrop>(initialCrop);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    const dialog = dialogRef.current;
    const previousFocus = document.activeElement;

    mountedRef.current = true;

    dialog?.showModal();

    return () => {
      mountedRef.current = false;

      if (dialog?.open) {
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

  useEffect(() => {
    let active = true;

    const url = URL.createObjectURL(photo);
    const image = new Image();

    image.onload = () => {
      if (!active) return;

      const width = image.naturalWidth;
      const height = image.naturalHeight;

      if (
        width < 64 ||
        height < 64 ||
        width > 4096 ||
        height > 4096 ||
        width * height > 16777216
      ) {
        setError("Choose an image between 64 and 4096 pixels per side.");
        return;
      }

      setSource({ url, width, height });
    };

    image.onerror = () => {
      if (active) {
        setError("Unable to open this image.");
      }
    };

    image.src = url;

    return () => {
      active = false;
      image.onload = null;
      image.onerror = null;
      URL.revokeObjectURL(url);
    };
  }, [photo]);

  const geometry = source
    ? getCropGeometry(source.width, source.height, crop)
    : null;

  function updateCrop(next: PhotoCrop) {
    if (!source || savingRef.current) return;

    const result = getCropGeometry(
      source.width,
      source.height,
      next,
    );

    setCrop({
      x: result.x,
      y: result.y,
      zoom: result.zoom,
    });
  }

  function beginDrag(event: PointerEvent<HTMLButtonElement>) {
    if (!geometry || savingRef.current) return;
    if (event.button !== 0) return;
    if (dragRef.current) return;

    event.currentTarget.focus();
    event.currentTarget.setPointerCapture(event.pointerId);

    dragRef.current = {
      id: event.pointerId,
      startX: event.clientX,
      startY: event.clientY,
      size: event.currentTarget.getBoundingClientRect().width,
      crop: {
        x: geometry.x,
        y: geometry.y,
        zoom: geometry.zoom,
      },
    };
  }

  function moveDrag(event: PointerEvent<HTMLButtonElement>) {
    const drag = dragRef.current;

    if (!drag || drag.id !== event.pointerId) return;

    updateCrop({
      zoom: drag.crop.zoom,
      x: drag.crop.x + (event.clientX - drag.startX) / drag.size,
      y: drag.crop.y + (event.clientY - drag.startY) / drag.size,
    });
  }

  function endDrag(event: PointerEvent<HTMLButtonElement>) {
    if (dragRef.current?.id !== event.pointerId) return;

    dragRef.current = null;

    if (event.currentTarget.hasPointerCapture(event.pointerId)) {
      event.currentTarget.releasePointerCapture(event.pointerId);
    }
  }

  async function savePhoto() {
    const image = imageRef.current;

    if (
      !image ||
      !geometry ||
      savingRef.current ||
      !image.complete ||
      !image.naturalWidth
    ) {
      return;
    }

    savingRef.current = true;
    setSaving(true);
    setError("");

    try {
      const size = 512;
      const canvas = document.createElement("canvas");

      canvas.width = size;
      canvas.height = size;

      const context = canvas.getContext("2d");

      if (!context) {
        throw new Error("Canvas unavailable");
      }

      context.fillStyle = "#ffffff";
      context.fillRect(0, 0, size, size);

      context.imageSmoothingEnabled = true;
      context.imageSmoothingQuality = "high";

      context.drawImage(
        image,
        geometry.left * size,
        geometry.top * size,
        geometry.imageWidth * size,
        geometry.imageHeight * size,
      );

      const blob = await new Promise<Blob>((resolve, reject) => {
        canvas.toBlob(
          (result) => {
            if (result) resolve(result);
            else reject(new Error("Image export failed"));
          },
          "image/jpeg",
          0.95,
        );
      });

      if (!mountedRef.current) return;

      onSave(
        new File([blob], "profile-photo.jpg", {
          type: "image/jpeg",
        }),
        {
          x: geometry.x,
          y: geometry.y,
          zoom: geometry.zoom,
        },
      );
    } catch {
      if (mountedRef.current) {
        setError("Unable to save the selected photo. Please try again.");
      }
    } finally {
      savingRef.current = false;

      if (mountedRef.current) {
        setSaving(false);
      }
    }
  }

  return (
    <dialog
      ref={dialogRef}
      aria-label="Adjust profile photo"
      className="nf-photo-crop-dialog"
      onCancel={(event) => {
        event.preventDefault();

        if (!savingRef.current) onClose();
      }}
      onClick={(event) => {
        if (
          event.target === event.currentTarget &&
          !savingRef.current
        ) {
          const bounds = event.currentTarget.getBoundingClientRect();

          if (
            event.clientX < bounds.left ||
            event.clientX > bounds.right ||
            event.clientY < bounds.top ||
            event.clientY > bounds.bottom
          ) {
            onClose();
          }
        }
      }}
    >
      <div className="nf-photo-crop-header">
        <h2>Adjust photo</h2>

        <button
          type="button"
          aria-label="Close photo editor"
          disabled={saving}
          onClick={onClose}
          className="nf-photo-crop-icon nf-focusable"
        >
          <X size={21} aria-hidden="true" />
        </button>
      </div>

      <div className="nf-photo-crop-body">
        {source && geometry ? (
          <button
            type="button"
            className="nf-photo-crop-frame nf-focusable"
            aria-label="Position profile photo using arrow keys or dragging"
            disabled={saving}
            onPointerDown={beginDrag}
            onPointerMove={moveDrag}
            onPointerUp={endDrag}
            onPointerCancel={endDrag}
            onLostPointerCapture={() => {
              dragRef.current = null;
            }}
            onKeyDown={(event) => {
              const step = event.shiftKey ? 0.1 : 0.025;

              const directions: Record<string, [number, number]> = {
                ArrowLeft: [-step, 0],
                ArrowRight: [step, 0],
                ArrowUp: [0, -step],
                ArrowDown: [0, step],
              };

              const direction = directions[event.key];

              if (!direction) return;

              event.preventDefault();

              updateCrop({
                ...crop,
                x: geometry.x + direction[0],
                y: geometry.y + direction[1],
              });
            }}
          >
            <img
              ref={imageRef}
              src={source.url}
              alt="Selected photo crop"
              draggable={false}
              style={{
                width: `${geometry.imageWidth * 100}%`,
                height: `${geometry.imageHeight * 100}%`,
                left: `${geometry.left * 100}%`,
                top: `${geometry.top * 100}%`,
              }}
            />
          </button>
        ) : (
          !error && (
            <p role="status" className="nf-text-muted">
              Loading photo...
            </p>
          )
        )}

        {geometry && (
          <>
            <div className="nf-photo-crop-zoom">
              <button
                type="button"
                aria-label="Zoom out"
                className="nf-photo-crop-icon nf-focusable"
                disabled={saving || geometry.zoom <= 1}
                onClick={() =>
                  updateCrop({
                    ...crop,
                    zoom: geometry.zoom - 0.1,
                  })
                }
              >
                <Minus size={19} aria-hidden="true" />
              </button>

              <input
                type="range"
                aria-label="Photo zoom"
                min={1}
                max={3}
                step={0.01}
                value={geometry.zoom}
                disabled={saving}
                onChange={(event) =>
                  updateCrop({
                    ...crop,
                    zoom: Number(event.target.value),
                  })
                }
              />

              <button
                type="button"
                aria-label="Zoom in"
                className="nf-photo-crop-icon nf-focusable"
                disabled={saving || geometry.zoom >= 3}
                onClick={() =>
                  updateCrop({
                    ...crop,
                    zoom: geometry.zoom + 0.1,
                  })
                }
              >
                <Plus size={19} aria-hidden="true" />
              </button>
            </div>

            <div className="nf-photo-crop-tools">
              <span>{Math.round(geometry.zoom * 100)}%</span>

              <button
                type="button"
                className="nf-focusable"
                disabled={saving}
                onClick={() => updateCrop(DEFAULT_PHOTO_CROP)}
              >
                <RotateCcw size={15} aria-hidden="true" />
                Reset
              </button>
            </div>
          </>
        )}

        {error && (
          <p role="alert" className="text-sm text-red-500">
            {error}
          </p>
        )}
      </div>

      <div className="nf-photo-crop-actions">
        <Button
          variant="outline"
          disabled={saving}
          onClick={onClose}
        >
          Cancel
        </Button>

        <Button
          loading={saving}
          disabled={!geometry || saving}
          onClick={savePhoto}
        >
          <Check size={17} aria-hidden="true" />
          Save photo
        </Button>
      </div>
    </dialog>
  );
}
