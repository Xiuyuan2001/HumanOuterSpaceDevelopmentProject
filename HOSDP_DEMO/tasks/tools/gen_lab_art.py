#!/usr/bin/env python3
"""Generate the Lab icons / facility bodies and their Unity .meta files.

Pure-python RGBA rasteriser (no third-party deps). Shapes are drawn at 4x
supersampling and box-filtered down, which gives clean anti-aliased edges.
"""
import hashlib
import math
import os
import struct
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "Resource", "Alchemy", "Lab")

S = 4


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.sw, self.sh = w * S, h * S
        self.buf = bytearray(self.sw * self.sh * 4)

    # ---- primitives -----------------------------------------------------
    def _blend(self, idx, r, g, b, a):
        if a <= 0.0:
            return
        buf = self.buf
        da = buf[idx + 3] / 255.0
        out_a = a + da * (1.0 - a)
        if out_a <= 0.0:
            return
        k = da * (1.0 - a)
        buf[idx] = int((r * a + buf[idx] * k) / out_a)
        buf[idx + 1] = int((g * a + buf[idx + 1] * k) / out_a)
        buf[idx + 2] = int((b * a + buf[idx + 2] * k) / out_a)
        buf[idx + 3] = int(out_a * 255)

    def draw(self, mask, bbox, color):
        """mask(x, y) in final coords; color(x, y) -> (r, g, b, a) 0..255."""
        x0, y0, x1, y1 = bbox
        sx0 = max(0, int(x0 * S))
        sy0 = max(0, int(y0 * S))
        sx1 = min(self.sw, int(x1 * S) + 1)
        sy1 = min(self.sh, int(y1 * S) + 1)
        for py in range(sy0, sy1):
            fy = (py + 0.5) / S
            row = py * self.sw
            for px in range(sx0, sx1):
                fx = (px + 0.5) / S
                if not mask(fx, fy):
                    continue
                r, g, b, a = color(fx, fy)
                if a <= 0:
                    continue
                self._blend((row + px) * 4, r, g, b, a / 255.0)

    def save(self, path):
        out = bytearray(self.w * self.h * 4)
        f = S * S
        for y in range(self.h):
            for x in range(self.w):
                ar = ag = ab = aa = 0
                for sy in range(S):
                    base = ((y * S + sy) * self.sw + x * S) * 4
                    for sx in range(S):
                        i = base + sx * 4
                        a = self.buf[i + 3]
                        ar += self.buf[i] * a
                        ag += self.buf[i + 1] * a
                        ab += self.buf[i + 2] * a
                        aa += a
                o = (y * self.w + x) * 4
                if aa == 0:
                    continue
                out[o] = int(ar / aa)
                out[o + 1] = int(ag / aa)
                out[o + 2] = int(ab / aa)
                out[o + 3] = int(aa / f)
        write_png(path, self.w, self.h, out)


def write_png(path, w, h, rgba):
    raw = bytearray()
    stride = w * 4
    for y in range(h):
        raw.append(0)
        raw += rgba[y * stride:(y + 1) * stride]
    def chunk(tag, data):
        c = struct.pack(">I", len(data)) + tag + data
        return c + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 9))
    png += chunk(b"IEND", b"")
    with open(path, "wb") as fh:
        fh.write(png)


# ---- masks --------------------------------------------------------------
def rrect(x0, y0, x1, y1, r):
    def mask(x, y):
        if x < x0 or x > x1 or y < y0 or y > y1:
            return False
        cx = min(max(x, x0 + r), x1 - r)
        cy = min(max(y, y0 + r), y1 - r)
        return (x - cx) ** 2 + (y - cy) ** 2 <= r * r
    return mask


def ellipse(cx, cy, rx, ry):
    def mask(x, y):
        return ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0
    return mask


def poly(points):
    def mask(x, y):
        inside = False
        j = len(points) - 1
        for i in range(len(points)):
            xi, yi = points[i]
            xj, yj = points[j]
            if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi) + xi:
                inside = not inside
            j = i
        return inside
    return mask


def ring(cx, cy, rx, ry, t):
    outer = ellipse(cx, cy, rx, ry)
    inner = ellipse(cx, cy, max(0.1, rx - t), max(0.1, ry - t))
    return lambda x, y: outer(x, y) and not inner(x, y)


def bbox_of(mask_box):
    return mask_box


def mix(c1, c2, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(3))


def vgrad(top, bottom, y0, y1, alpha=255):
    def color(x, y):
        r, g, b = mix(top, bottom, (y - y0) / max(1e-6, y1 - y0))
        return r, g, b, alpha
    return color


def flat(c, alpha=255):
    return lambda x, y: (c[0], c[1], c[2], alpha)


def radial(inner, outer, cx, cy, r, alpha=255):
    def color(x, y):
        d = math.hypot(x - cx, y - cy) / max(1e-6, r)
        r_, g_, b_ = mix(inner, outer, d ** 1.15)
        return r_, g_, b_, alpha
    return color


STEEL_LIGHT = (235, 239, 244)
STEEL = (168, 178, 189)
STEEL_DARK = (96, 107, 120)
NAVY = (61, 75, 92)
DARK = (38, 48, 60)
TEAL = (67, 154, 146)
TEAL_LIGHT = (150, 219, 214)
TEAL_DARK = (41, 105, 112)
BRASS_LIGHT = (230, 200, 130)
BRASS = (190, 150, 80)
BRASS_DARK = (126, 94, 44)


def sphere(c, cx, cy, r):
    c.draw(ellipse(cx, cy + r + 8, r * 0.78, r * 0.12),
           (cx - r, cy + r - 8, cx + r, cy + r + 20),
           lambda x, y: (25, 34, 44, int(70 * max(0.0, 1 - abs(x - cx) / (r * 0.8)))))
    # outline
    c.draw(ellipse(cx, cy, r, r), (cx - r - 1, cy - r - 1, cx + r + 1, cy + r + 1), flat(DARK, 210))
    # body
    c.draw(ellipse(cx, cy, r - 3, r - 3), (cx - r, cy - r, cx + r, cy + r),
           radial((248, 251, 255), (52, 62, 74), cx - r * 0.38, cy - r * 0.42, r * 1.55))
    # lower bounce light
    c.draw(ellipse(cx + r * 0.15, cy + r * 0.55, r * 0.5, r * 0.22),
           (cx - r, cy, cx + r, cy + r), lambda x, y: (84, 176, 174, 40))
    # highlight
    c.draw(ellipse(cx - r * 0.36, cy - r * 0.44, r * 0.26, r * 0.17),
           (cx - r, cy - r, cx, cy), lambda x, y: (255, 255, 255, 150))
    c.draw(ellipse(cx - r * 0.3, cy - r * 0.5, r * 0.1, r * 0.055),
           (cx - r, cy - r, cx, cy), lambda x, y: (255, 255, 255, 225))


def metal_ball(path):
    c = Canvas(256, 256)
    sphere(c, 128, 118, 86)
    c.save(path)


def weight(path):
    c = Canvas(256, 256)
    # shadow
    c.draw(ellipse(128, 226, 84, 12), (40, 210, 216, 242),
           lambda x, y: (25, 34, 44, int(70 * max(0.0, 1 - abs(x - 128) / 84))))
    # base
    c.draw(rrect(72, 194, 184, 226, 10), (66, 188, 190, 232), flat(DARK, 220))
    c.draw(rrect(76, 190, 180, 220, 8), (70, 184, 186, 226), vgrad((112, 122, 134), (54, 64, 76), 190, 222))
    # brass trim
    c.draw(rrect(76, 188, 180, 198, 5), (70, 182, 186, 204), vgrad(BRASS_LIGHT, BRASS, 188, 200))
    # body trapezoid
    body = poly([(88, 194), (168, 194), (158, 104), (98, 104)])
    c.draw(body, (84, 100, 172, 198), vgrad((94, 103, 114), (46, 54, 64), 104, 196))
    # left highlight
    c.draw(poly([(100, 110), (112, 110), (104, 190), (94, 190)]), (90, 106, 116, 194),
           lambda x, y: (255, 255, 255, 34))
    # brass band
    c.draw(rrect(94, 168, 162, 182, 4), (88, 162, 168, 186), vgrad(BRASS_LIGHT, BRASS_DARK, 168, 182))
    # cap
    c.draw(rrect(96, 92, 160, 112, 10), (90, 86, 166, 118), vgrad(BRASS_LIGHT, BRASS_DARK, 92, 112))
    # neck / knob stem
    c.draw(rrect(118, 70, 138, 96, 6), (112, 64, 144, 100), vgrad(BRASS_LIGHT, BRASS_DARK, 70, 96))
    # knob dome
    c.draw(ellipse(128, 64, 25, 15), (100, 46, 156, 82), flat(BRASS_DARK, 255))
    c.draw(ellipse(128, 61, 22, 12), (104, 46, 152, 76), radial(BRASS_LIGHT, BRASS, 120, 57, 26))
    c.draw(ellipse(120, 56, 7, 4), (110, 50, 130, 62), lambda x, y: (255, 248, 224, 170))
    # outline accents
    c.draw(rrect(76, 188, 180, 226, 8), (70, 182, 186, 232), flat(DARK, 0))
    c.save(path)


def waterpool_icon(path):
    c = Canvas(256, 256)
    # shadow
    c.draw(ellipse(128, 214, 84, 12), (40, 200, 216, 230),
           lambda x, y: (25, 34, 44, int(66 * max(0.0, 1 - abs(x - 128) / 84))))
    # feet
    c.draw(rrect(58, 190, 94, 210, 6), (52, 184, 100, 216), vgrad(STEEL, STEEL_DARK, 190, 210))
    c.draw(rrect(162, 190, 198, 210, 6), (156, 184, 204, 216), vgrad(STEEL, STEEL_DARK, 190, 210))
    # outer tank
    c.draw(rrect(48, 72, 208, 204, 18), (42, 66, 214, 210), flat(DARK, 230))
    c.draw(rrect(52, 76, 204, 200, 15), (46, 70, 210, 206), flat(STEEL, 255))
    # inner water
    c.draw(rrect(62, 90, 194, 190, 10), (56, 84, 200, 196),
           vgrad(TEAL_LIGHT, TEAL_DARK, 90, 190))
    # water surface
    c.draw(ellipse(128, 96, 66, 13), (56, 78, 200, 114), lambda x, y: (208, 246, 246, 235))
    c.draw(ellipse(128, 99, 60, 9), (62, 86, 194, 112), lambda x, y: (108, 201, 208, 255))
    # highlight bands
    c.draw(rrect(72, 112, 96, 178, 8), (68, 108, 100, 182), lambda x, y: (255, 255, 255, 26))
    c.draw(ellipse(118, 150, 16, 60), (100, 90, 136, 210), lambda x, y: (255, 255, 255, 18))
    # top rim
    c.draw(rrect(42, 62, 214, 96, 16), (36, 56, 220, 102), flat(DARK, 230))
    c.draw(rrect(46, 66, 210, 92, 13), (40, 60, 216, 98), vgrad(STEEL_LIGHT, STEEL_DARK, 66, 92))
    # rim accent
    c.draw(rrect(60, 76, 196, 82, 3), (56, 72, 200, 86), flat(TEAL, 210))
    c.draw(ellipse(84, 74, 9, 4), (74, 68, 94, 80), lambda x, y: (255, 255, 255, 120))
    c.save(path)


def pool_body(path):
    c = Canvas(640, 256)
    # shadow
    c.draw(ellipse(320, 226, 232, 18), (80, 204, 560, 246),
           lambda x, y: (25, 34, 44, int(54 * max(0.0, 1 - abs(x - 320) / 232))))
    # feet
    for fx in (128, 512):
        c.draw(rrect(fx - 26, 202, fx + 26, 224, 8), (fx - 30, 198, fx + 30, 228),
               vgrad(STEEL, STEEL_DARK, 202, 224))
    # basin front
    c.draw(poly([(52, 92), (588, 92), (556, 206), (84, 206)]), (46, 88, 594, 212),
           vgrad((120, 131, 144), (58, 69, 82), 92, 206))
    # teal front band
    c.draw(poly([(76, 100), (564, 100), (548, 196), (92, 196)]), (72, 96, 568, 200),
           vgrad((74, 164, 156), (40, 106, 112), 100, 196))
    # top rim
    c.draw(ellipse(320, 90, 270, 40), (44, 46, 596, 136), flat(DARK, 230))
    c.draw(ellipse(320, 88, 266, 37), (48, 50, 592, 132), vgrad(STEEL_LIGHT, STEEL, 52, 124))
    # inner water
    c.draw(ellipse(320, 90, 244, 29), (72, 58, 568, 124),
           radial((188, 240, 242), (48, 132, 142), 268, 80, 280))
    # water highlights
    c.draw(ellipse(238, 84, 82, 11), (150, 64, 326, 108), lambda x, y: (255, 255, 255, 55))
    c.draw(ellipse(414, 96, 66, 8), (344, 80, 484, 112), lambda x, y: (196, 246, 248, 60))
    # rim accent line
    c.draw(ellipse(320, 90, 270, 40), (44, 46, 596, 136), lambda x, y: (0, 0, 0, 0))
    c.draw(ring(320, 88, 268, 38, 5), (46, 44, 594, 132), flat(TEAL, 190))
    c.save(path)


def waterpool_body(path):
    c = Canvas(768, 256)
    # shadow
    c.draw(ellipse(384, 232, 320, 16), (60, 210, 708, 248),
           lambda x, y: (25, 34, 44, int(52 * max(0.0, 1 - abs(x - 384) / 320))))
    # feet
    for fx in (168, 600):
        c.draw(rrect(fx - 34, 200, fx + 34, 226, 8), (fx - 38, 196, fx + 38, 230),
               vgrad(STEEL, STEEL_DARK, 200, 226))
    # tank front
    c.draw(rrect(54, 92, 714, 210, 16), (48, 86, 720, 216), flat(DARK, 230))
    c.draw(rrect(58, 96, 710, 206, 14), (52, 90, 716, 212), vgrad((126, 137, 150), (58, 69, 82), 96, 206))
    # water window
    c.draw(rrect(82, 110, 686, 198, 10), (76, 104, 692, 204), flat(DARK, 220))
    c.draw(rrect(86, 114, 682, 194, 8), (80, 108, 688, 200),
           vgrad((176, 236, 238), TEAL_DARK, 114, 194))
    # water top surface
    c.draw(rrect(86, 114, 682, 136, 8), (80, 108, 688, 142), lambda x, y: (206, 246, 246, 210))
    c.draw(rrect(92, 132, 676, 138, 3), (86, 128, 682, 144), lambda x, y: (196, 244, 246, 120))
    # reflections
    for cx, w in ((200, 54), (420, 84), (600, 40)):
        c.draw(rrect(cx - w // 2, 146, cx + w // 2, 178, 6), (cx - w, 142, cx + w, 182),
               lambda x, y: (255, 255, 255, 24))
    # top rim
    c.draw(rrect(40, 74, 728, 112, 18), (34, 68, 734, 118), flat(DARK, 235))
    c.draw(rrect(44, 78, 724, 108, 15), (38, 72, 730, 114), vgrad(STEEL_LIGHT, STEEL_DARK, 78, 108))
    # accent
    c.draw(rrect(96, 88, 672, 94, 3), (90, 84, 678, 98), flat(TEAL, 200))
    c.draw(rrect(96, 98, 672, 100, 1), (90, 94, 678, 104), lambda x, y: (31, 80, 86, 120))
    # rim bolts
    for bx in (84, 684):
        c.draw(ellipse(bx, 93, 7, 7), (bx - 8, 85, bx + 8, 101), flat(STEEL_DARK, 255))
        c.draw(ellipse(bx - 2, 91, 2.5, 2.5), (bx - 5, 88, bx + 1, 94), lambda x, y: (255, 255, 255, 130))
    c.save(path)


# ---- Unity meta ---------------------------------------------------------
META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def guid_for(name):
    return hashlib.md5(("HOSDP-Lab-" + name).encode()).hexdigest()


def write_meta(png_name):
    guid = guid_for(png_name)
    with open(os.path.join(OUT, png_name + ".meta"), "w") as fh:
        fh.write(META_TEMPLATE.format(guid=guid))
    return guid


def main():
    os.makedirs(OUT, exist_ok=True)
    jobs = [
        ("MetalBall_Icon.png", metal_ball),
        ("Weight_Icon.png", weight),
        ("Waterpool_Icon.png", waterpool_icon),
        ("Pool_Body.png", pool_body),
        ("Waterpool_Body.png", waterpool_body),
    ]
    for name, fn in jobs:
        path = os.path.join(OUT, name)
        fn(path)
        guid = write_meta(name)
        print(f"{name}: guid={guid} size={os.path.getsize(path)}")


if __name__ == "__main__":
    main()
