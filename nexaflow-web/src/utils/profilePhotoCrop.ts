export interface PhotoCrop {
  x: number;
  y: number;
  zoom: number;
}

export const DEFAULT_PHOTO_CROP: PhotoCrop = {
  x: 0,
  y: 0,
  zoom: 1,
};

export function getCropGeometry(
  width: number,
  height: number,
  crop: PhotoCrop,
) {
  const shortestSide = Math.min(width, height);

  const zoom = Math.min(3, Math.max(1, crop.zoom));

  const imageWidth = (width / shortestSide) * zoom;
  const imageHeight = (height / shortestSide) * zoom;

  const limitX = (imageWidth - 1) / 2;
  const limitY = (imageHeight - 1) / 2;

  const x = Math.max(-limitX, Math.min(limitX, crop.x));
  const y = Math.max(-limitY, Math.min(limitY, crop.y));

  return {
    x,
    y,
    zoom,
    imageWidth,
    imageHeight,
    left: 0.5 + x - imageWidth / 2,
    top: 0.5 + y - imageHeight / 2,
  };
}
