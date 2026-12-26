import { describe, expect, it } from "vitest";

import {
  DEFAULT_PHOTO_CROP,
  getCropGeometry,
} from "../profilePhotoCrop";

describe("Profile photo crop geometry", () => {
  it("centers landscape images", () => {
    const result = getCropGeometry(
      1200,
      600,
      DEFAULT_PHOTO_CROP,
    );

    expect(result.imageWidth).toBe(2);
    expect(result.imageHeight).toBe(1);
    expect(result.left).toBe(-0.5);
    expect(result.top).toBe(0);
  });

  it("centers portrait images", () => {
    const result = getCropGeometry(
      600,
      1200,
      DEFAULT_PHOTO_CROP,
    );

    expect(result.imageWidth).toBe(1);
    expect(result.imageHeight).toBe(2);
    expect(result.left).toBe(0);
    expect(result.top).toBe(-0.5);
  });

  it("allows horizontal positioning", () => {
    const result = getCropGeometry(1200, 600, {
      x: 0.4,
      y: 0,
      zoom: 1,
    });

    expect(result.x).toBe(0.4);
  });

  it("allows vertical positioning", () => {
    const result = getCropGeometry(600, 1200, {
      x: 0,
      y: -0.4,
      zoom: 1,
    });

    expect(result.y).toBe(-0.4);
  });

  it("clamps horizontal movement", () => {
    const result = getCropGeometry(1200, 600, {
      x: 100,
      y: 0,
      zoom: 1,
    });

    expect(result.x).toBe(0.5);
    expect(result.left).toBe(0);
  });

  it("clamps vertical movement", () => {
    const result = getCropGeometry(600, 1200, {
      x: 0,
      y: -100,
      zoom: 1,
    });

    expect(result.y).toBe(-0.5);
    expect(result.top).toBe(-1);
  });

  it("allows movement in both directions when zoomed", () => {
    const result = getCropGeometry(512, 512, {
      x: 0.4,
      y: -0.4,
      zoom: 2,
    });

    expect(result.x).toBe(0.4);
    expect(result.y).toBe(-0.4);
    expect(result.imageWidth).toBe(2);
    expect(result.imageHeight).toBe(2);
  });

  it.each([0, -1, 0.5])(
    "enforces minimum zoom for %s",
    (zoom) => {
      expect(
        getCropGeometry(512, 512, { x: 0, y: 0, zoom }).zoom,
      ).toBe(1);
    },
  );

  it("enforces maximum zoom", () => {
    expect(
      getCropGeometry(512, 512, {
        x: 0,
        y: 0,
        zoom: 10,
      }).zoom,
    ).toBe(3);
  });
});
