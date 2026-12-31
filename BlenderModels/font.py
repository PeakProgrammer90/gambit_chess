"""Cuts the game's own display font, "Gambit Woodcut". Plain Python: python3 font.py <output.ttf>

Letters are built from straight and curved cuts with slab feet, slightly uneven like a carved printing block.
Small letters are small capitals.
"""
import math, random, struct, sys

THICK, THIN, SLAB = .20, .115, .085


class Glyph:
    def __init__(self, width):
        self.width, self.parts = width, []

    def bar(self, x1, y1, x2, y2, t=THICK):
        """A cut from one point to another. It gets slightly wider at its ends."""
        dx, dy = x2 - x1, y2 - y1
        n = math.hypot(dx, dy) or 1
        px, py = -dy / n * t / 2, dx / n * t / 2
        self.parts.append([(x1 - px, y1 - py), (x2 - px, y2 - py), (x2 + px, y2 + py), (x1 + px, y1 + py)])
        return self

    def foot(self, x, y, length=.34):
        """A slab at the end of an upright. Its edge towards the letter is cut at an angle."""
        up = 1 if y < .5 else -1
        a, b = x - length / 2, x + length / 2
        quad = [(a, y), (b, y), (b - .02, y + up * SLAB), (a + .02, y + up * SLAB)]
        self.parts.append(quad if up > 0 else quad[::-1])
        return self

    def arc(self, cx, cy, rx, ry, start, end, steps=9, heavy=THICK, light=THIN):
        """Part of an oval in degrees. Its sides are heavy, its top and bottom light."""
        def edge(degrees):
            a = math.radians(degrees)
            t = light + (heavy - light) * abs(math.cos(a)) ** 1.3
            c, s = math.cos(a), math.sin(a)
            return (cx + rx * c, cy + ry * s), (cx + (rx - t) * c, cy + (ry - t * .9) * s)
        step = (end - start) / steps
        for i in range(steps):
            # Every piece reaches a little into the next one, so no gaps show between them.
            o1, i1 = edge(start + step * i - (step * .12 if i else 0))
            o2, i2 = edge(start + step * (i + 1) + (step * .12 if i < steps - 1 else 0))
            self.parts.append([i1, o1, o2, i2])
        return self


def glyphs():
    g = {}
    def new(c, w):
        g[c] = Glyph(w)
        return g[c]
    u = .17  # where the left upright stands
    new('A', .92).bar(.17, .04, .45, 1, THIN).bar(.75, .04, .47, 1).bar(.26, .32, .66, .32, THIN).foot(.17, 0, .3).foot(.75, 0, .32)
    new('B', .82).bar(u + .04, 0, u + .04, 1).bar(.1, .95, .45, .95, THIN).bar(.1, .05, .45, .05, THIN).bar(.2, .53, .45, .53, THIN).arc(.44, .75, .29, .25, -90, 90).arc(.44, .27, .33, .27, -90, 90)
    new('C', .82).arc(.44, .5, .39, .52, 48, 312, 14).bar(.71, .98, .71, .70, THIN).bar(.71, .02, .71, .22, THIN)
    new('D', .88).bar(u + .04, 0, u + .04, 1).bar(.08, .95, .42, .95, THIN).bar(.08, .05, .42, .05, THIN).arc(.40, .5, .42, .5, -90, 90, 11)
    new('E', .76).bar(u + .04, 0, u + .04, 1).bar(.08, .95, .69, .95, THIN).bar(.08, .05, .71, .05, THIN).bar(.2, .52, .55, .52, THIN).bar(.65, 1, .65, .72, THIN).bar(.67, 0, .67, .28, THIN).bar(.52, .64, .52, .40, .09)
    new('F', .73).bar(u + .04, 0, u + .04, 1).bar(.08, .95, .69, .95, THIN).bar(.2, .50, .55, .50, THIN).bar(.65, 1, .65, .72, THIN).bar(.52, .62, .52, .38, .09).foot(.21, 0, .36)
    new('G', .88).arc(.44, .5, .39, .52, 48, 300, 14).bar(.71, .98, .71, .70, THIN).bar(.69, .02, .69, .44).foot(.69, .5, .34)
    new('H', .95).bar(.21, 0, .21, 1).bar(.74, 0, .74, 1).bar(.2, .52, .74, .52, THIN).foot(.21, 0).foot(.74, 0).foot(.21, 1).foot(.74, 1)
    new('I', .44).bar(.22, 0, .22, 1).foot(.22, 0, .37).foot(.22, 1, .37)
    new('J', .66).bar(.46, .28, .46, 1).foot(.46, 1, .36).arc(.29, .27, .27, .29, 180, 360, 9).bar(.09, .24, .09, .36, .14)
    new('K', .92).bar(.21, 0, .21, 1).bar(.28, .42, .70, .97, THIN).bar(.40, .57, .76, .04).foot(.21, 0).foot(.21, 1).foot(.72, 1, .28).foot(.76, 0, .30)
    new('L', .74).bar(.21, 0, .21, 1).bar(.08, .05, .69, .05, THIN).bar(.65, 0, .65, .32, THIN).foot(.21, 1, .36)
    new('M', 1.10).bar(.18, 0, .18, 1, THIN).bar(.90, 0, .90, 1).bar(.20, .98, .54, .16).bar(.88, .98, .54, .16, THIN).foot(.18, 0, .30).foot(.90, 0, .34).foot(.15, 1, .22).foot(.95, 1, .24)
    new('N', .95).bar(.19, 0, .19, 1, THIN).bar(.76, 0, .76, 1, THIN).bar(.19, .98, .76, .03).foot(.19, 0, .30).foot(.76, 1, .30).foot(.15, 1, .22)
    new('O', .90).arc(.45, .5, .41, .52, 0, 360, 20)
    new('P', .80).bar(.21, 0, .21, 1).bar(.08, .95, .45, .95, THIN).bar(.2, .43, .45, .43, THIN).arc(.43, .69, .33, .31, -90, 90).foot(.21, 0, .38)
    new('Q', .90).arc(.45, .5, .41, .52, 0, 360, 20).bar(.46, .22, .80, -.14, .16)
    new('R', .90).bar(.21, 0, .21, 1).bar(.08, .95, .45, .95, THIN).bar(.2, .47, .45, .47, THIN).arc(.43, .71, .32, .29, -90, 90).bar(.46, .47, .72, .04).foot(.21, 0).foot(.75, 0, .27)
    new('S', .76).arc(.38, .73, .30, .29, 25, 270, 11).arc(.37, .28, .33, .30, -155, 90, 11).bar(.62, 1, .62, .72, THIN).bar(.12, 0, .12, .30, THIN)
    new('T', .84).bar(.42, 0, .42, 1).bar(.05, .95, .79, .95, THIN).bar(.10, 1, .10, .70, THIN).bar(.74, 1, .74, .70, THIN).foot(.42, 0, .38)
    new('U', .92).bar(.21, .32, .21, 1).bar(.72, .32, .72, 1, THIN).arc(.445, .33, .335, .35, 180, 360, 11).foot(.21, 1).foot(.72, 1, .30)
    new('V', .90).bar(.17, .97, .45, .03).bar(.74, .97, .47, .03, THIN).foot(.17, 1).foot(.74, 1, .29)
    new('W', 1.24).bar(.16, .97, .38, .03).bar(.62, .97, .40, .03, THIN).bar(.60, .97, .84, .03).bar(1.08, .97, .86, .03, THIN).foot(.16, 1).foot(.61, 1, .30).foot(1.08, 1, .28)
    new('X', .90).bar(.19, .97, .72, .03).bar(.73, .97, .18, .03, THIN).foot(.19, 1, .32).foot(.73, 1, .28).foot(.18, 0, .28).foot(.72, 0, .32)
    new('Y', .88).bar(.17, .97, .44, .44).bar(.73, .97, .46, .44, THIN).bar(.44, 0, .44, .50).foot(.17, 1, .32).foot(.73, 1, .28).foot(.44, 0, .36)
    new('Z', .80).bar(.08, .95, .72, .95, THIN).bar(.08, .05, .74, .05, THIN).bar(.64, .93, .16, .07).bar(.12, 1, .12, .70, THIN).bar(.70, 0, .70, .30, THIN)
    new('0', .76).arc(.38, .5, .33, .52, 0, 360, 20)
    new('1', .52).bar(.28, 0, .28, 1).bar(.30, .97, .08, .78, THIN).foot(.28, 0, .42)
    new('2', .74).arc(.36, .70, .30, .32, 170, -30, 11).bar(.57, .60, .16, .08, .16).bar(.07, .06, .68, .06, .13).bar(.64, 0, .64, .26, THIN)
    new('3', .74).arc(.35, .75, .28, .27, 160, -90, 11).arc(.35, .28, .32, .30, 90, -160, 11).bar(.28, .52, .40, .52, THIN)
    new('4', .80).bar(.54, 0, .54, 1).bar(.50, .98, .08, .32, THIN).bar(.05, .30, .74, .30, .13).foot(.54, 0, .36)
    new('5', .74).bar(.15, .48, .15, 1, THIN).bar(.11, .94, .63, .94, .13).arc(.34, .32, .33, .34, 125, -155, 12)
    new('6', .76).arc(.38, .31, .33, .33, 0, 360, 16).arc(.48, .42, .43, .60, 180, 100, 8, .19, .15)
    new('7', .72).bar(.07, .94, .66, .94, .13).bar(.60, .92, .28, 0).bar(.11, 1, .11, .72, THIN)
    new('8', .76).arc(.38, .75, .28, .27, 0, 360, 16).arc(.38, .28, .33, .30, 0, 360, 16)
    new('9', .76).arc(.38, .69, .33, .33, 0, 360, 16).arc(.28, .58, .43, .60, 0, -80, 8, .19, .15)
    dot = lambda q, x, y, s=.20: q.bar(x, y - s / 2, x, y + s / 2, s)
    dot(new('.', .34), .17, .10)
    dot(new(',', .34), .18, .10).bar(.21, .06, .10, -.17, .11)
    dot(dot(new(':', .36), .18, .12), .18, .60)
    dot(dot(new(';', .36), .19, .60), .19, .12).bar(.22, .08, .11, -.15, .11)
    dot(new('!', .38), .19, .10).parts.append([(.13, .28), (.25, .28), (.30, 1.02), (.08, 1.02)])
    dot(new('?', .68), .32, .10).arc(.33, .74, .28, .28, 165, -60, 11).bar(.44, .52, .32, .26, .16)
    new("'", .26).parts.append([(.09, .66), (.17, .66), (.21, 1.02), (.05, 1.02)])
    q = new('"', .44); q.parts += [[(.09, .66), (.17, .66), (.21, 1.02), (.05, 1.02)], [(.27, .66), (.35, .66), (.39, 1.02), (.23, 1.02)]]
    new('-', .50).bar(.07, .45, .43, .45, .14)
    new('+', .70).bar(.08, .46, .62, .46, .15).bar(.35, .18, .35, .74, .15)
    new('/', .54).bar(.08, -.06, .46, 1.05, .13)
    new('(', .42).arc(.50, .46, .42, .66, 130, 230, 9, .17, .10)
    new(')', .42).arc(-.08, .46, .42, .66, 50, -50, 9, .17, .10)
    new('[', .42).bar(.16, -.12, .16, 1.06, .14).bar(.10, 1.01, .36, 1.01, .11).bar(.10, -.07, .36, -.07, .11)
    new(']', .42).bar(.26, -.12, .26, 1.06, .14).bar(.06, 1.01, .32, 1.01, .11).bar(.06, -.07, .32, -.07, .11)
    dot(dot(new('%', 1.0).bar(.24, 0, .74, 1, .11), .22, .78, .26), .77, .22, .26)
    new('&', .92).arc(.38, .77, .22, .24, 0, 360, 14).arc(.36, .27, .31, .30, 60, 330, 12).bar(.28, .64, .78, .03, .17).bar(.62, .20, .80, .48, THIN)
    dot(dot(dot(new('\u2026', .98), .17, .10), .49, .10), .81, .10)
    new(' ', .34)
    for c in 'ABCDEFGHIJKLMNOPQRSTUVWXYZ':
        g[c.lower()] = small(g[c])
    g['\u2019'], g['\u2013'] = g["'"], g['-']
    return g


def small(big, scale=.80):
    """A small capital. It is a little wider than a plain scaled letter, so its strokes stay strong."""
    s = Glyph(big.width * .84)
    s.parts = [[(x * .84, y * scale) for x, y in part] for part in big.parts]
    return s


def table_data(font_name='Gambit Woodcut', em=1000, cap=700, gap=45):
    rnd = random.Random(7)
    chars = glyphs()
    order = [None] + sorted(chars, key=ord)
    glyf, loca, widths, boxes, most = b'', [0], [], [], (0, 0)
    for c in order:
        glyph = chars[c] if c else Glyph(.6).bar(.1, .5, .5, .5, .5)
        contours = []
        for part in glyph.parts:
            cut = [(round(x * cap + gap / 2 + rnd.uniform(-7, 7)), round(y * cap + rnd.uniform(-7, 7))) for x, y in part]
            area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(cut, cut[1:] + cut[:1]))
            contours.append(cut if area < 0 else cut[::-1])  # filled outlines run clockwise
        widths.append(round(glyph.width * cap + gap))
        if contours:
            pts = [p for part in contours for p in part]
            box = (min(p[0] for p in pts), min(p[1] for p in pts), max(p[0] for p in pts), max(p[1] for p in pts))
            data = struct.pack('>5h', len(contours), *box)
            end = -1
            for part in contours:
                end += len(part)
                data += struct.pack('>H', end)
            data += struct.pack('>H', 0) + bytes([0x41] + [0x01] * (len(pts) - 1))
            for axis in (0, 1):
                last = 0
                for p in pts:
                    data += struct.pack('>h', p[axis] - last)
                    last = p[axis]
            data += b'\0' * (-len(data) % 4)
            most = (max(most[0], len(pts)), max(most[1], len(contours)))
        else:
            box, data = (0, 0, 0, 0), b''
        boxes.append(box)
        glyf += data
        loca.append(len(glyf))
    count, codes = len(order), [ord(c) for c in order[1:]]
    x0, y0 = min(b[0] for b in boxes), min(b[1] for b in boxes)
    x1, y1 = max(b[2] for b in boxes), max(b[3] for b in boxes)
    up, down = 880, -220
    segs = [(c, c, i + 1) for i, c in enumerate(codes)] + [(0xFFFF, 0xFFFF, 0)]
    n = len(segs)
    power = 2 ** int(math.log2(n))
    sub = struct.pack('>7H', 4, 16 + n * 8, 0, n * 2, power * 2, int(math.log2(power)), n * 2 - power * 2)
    sub += b''.join(struct.pack('>H', s[1]) for s in segs) + b'\0\0' + b''.join(struct.pack('>H', s[0]) for s in segs)
    sub += b''.join(struct.pack('>H', (s[2] - s[0]) & 0xFFFF if s[2] else 1) for s in segs) + b'\0\0' * n
    names = {1: font_name, 2: 'Regular', 3: font_name + ' 1', 4: font_name, 5: 'Version 1.0', 6: font_name.replace(' ', '')}
    text, records = b'', b''
    for i, value in names.items():
        raw = value.encode('utf-16-be')
        records += struct.pack('>6H', 3, 1, 0x409, i, len(raw), len(text))
        text += raw
    return {
        b'head': struct.pack('>IIIIHHQQ4hHHhhh', 0x10000, 0x10000, 0, 0x5F0F3CF5, 0x000B, em, 0, 0, x0, y0, x1, y1, 0, 8, 2, 1, 0),
        b'hhea': struct.pack('>I3hH11hH', 0x10000, up, down, 0, max(widths), 0, 0, x1, 1, 0, 0, 0, 0, 0, 0, 0, count),
        b'maxp': struct.pack('>I14H', 0x10000, count, most[0], most[1], 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
        b'hmtx': b''.join(struct.pack('>Hh', w, b[0]) for w, b in zip(widths, boxes)),
        b'loca': b''.join(struct.pack('>I', v) for v in loca),
        b'glyf': glyf,
        b'cmap': struct.pack('>HHHHI', 0, 1, 3, 1, 12) + sub,
        b'name': struct.pack('>3H', 0, len(names), 6 + len(records)) + records + text,
        b'post': struct.pack('>IIhhIIIII', 0x30000, 0, -75, 50, 0, 0, 0, 0, 0),
        b'OS/2': struct.pack('>HhHHH10hh10sIIII4sHHHhhhHHIIhhHHH', 4, 550, 700, 5, 0, 650, 600, 0, 75, 650, 600, 0, 350, 50, 250, 0,
                             b'\0' * 10, 1, 0, 0, 0, b'GMBT', 0x40, 32, 0x2026, up, down, 0, up, -down, 1, 0, 560, cap, 0, 32, 1),
    }


def write(path):
    tables = table_data()
    n = len(tables)
    power = 2 ** int(math.log2(n))
    checksum = lambda b: sum(struct.unpack('>%dI' % ((len(b) + 3) // 4), b + b'\0' * (-len(b) % 4))) & 0xFFFFFFFF
    out, body, offset = struct.pack('>IHHHH', 0x10000, n, power * 16, int(math.log2(power)), n * 16 - power * 16), b'', 12 + n * 16
    head = 0
    for tag in sorted(tables):
        data = tables[tag]
        if tag == b'head':
            head = offset + len(body)
        out += struct.pack('>4sIII', tag, checksum(data), offset + len(body), len(data))
        body += data + b'\0' * (-len(data) % 4)
    out += body
    out = out[:head + 8] + struct.pack('>I', (0xB1B0AFBA - checksum(out)) & 0xFFFFFFFF) + out[head + 12:]
    with open(path, 'wb') as file:
        file.write(out)


if __name__ == '__main__':
    write(sys.argv[1])
