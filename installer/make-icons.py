# Writes the Linux and macOS launcher icons from src/ucu.ico, the Windows one, so all three show the same picture:
#   py -3 tools/release-gate/make-icons.py      -> linux/ucu.png (256 px), mac/app/ucu.icns
# With three arguments it converts another icon, as for the game's own (retail's, which PlayerBuild.cs puts in the players):
#   py -3 tools/release-gate/make-icons.py branding/BattleTech.ico branding/BattleTech.png branding/BattleTech.icns
# Run it again when an .ico changes and commit what it writes. Standard library only; it reads 32-bit bitmap icons.
import pathlib
import struct
import sys
import zlib

HERE = pathlib.Path(__file__).resolve().parent


def png(size, ico_image):
    header = struct.unpack_from("<I", ico_image)[0]
    bits = struct.unpack_from("<H", ico_image, 14)[0]
    if bits != 32:
        raise SystemExit(f"the icon's {size} px image is {bits}-bit, not 32")
    stride = size * 4
    rows = b""
    for y in reversed(range(size)):  # a bitmap's rows run bottom-up, in BGRA
        row = bytearray(ico_image[header + y * stride:header + (y + 1) * stride])
        row[0::4], row[2::4] = row[2::4], row[0::4]
        rows += b"\0" + row

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


source, to_png, to_icns = sys.argv[1:] or (HERE / "src" / "ucu.ico", HERE / "linux" / "ucu.png", HERE / "mac" / "app" / "ucu.icns")
ico = pathlib.Path(source).read_bytes()
images = {}
for i in range(struct.unpack_from("<H", ico, 4)[0]):
    width, _, _, _, _, _, length, offset = struct.unpack_from("<BBBBHHII", ico, 6 + 16 * i)
    images[width or 256] = ico[offset:offset + length]

pathlib.Path(to_png).write_bytes(png(256, images[256]))
# icns types by pixel size; the "@2x" ones repeat a size for a Retina display.
entries = b""
for kind, size in ((b"icp4", 16), (b"icp5", 32), (b"ic11", 32), (b"ic12", 64), (b"ic07", 128), (b"ic13", 256), (b"ic08", 256)):
    data = png(size, images[size])
    entries += kind + struct.pack(">I", 8 + len(data)) + data
pathlib.Path(to_icns).write_bytes(b"icns" + struct.pack(">I", 8 + len(entries)) + entries)
